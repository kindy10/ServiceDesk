using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using ServiceDesk.Core.Constants;
using ServiceDesk.Core.Entities;
using ServiceDesk.Core.Enums;
using ServiceDesk.Core.Interfaces;
using ServiceDesk.Infrastructure.Data;
using ServiceDesk.Web.ViewModels.Tickets;
using Microsoft.AspNetCore.Identity;
using ServiceDesk.Infrastructure.Identity;
using ServiceDesk.Core.Domain;
namespace ServiceDesk.Web.Controllers
{

    /// <summary>
    /// Handles employee ticket submission, personal ticket tracking (My Tickets),
    /// and authorized attachment downloads.
    [Authorize(Policy = AppPolicies.AuthenticatedUser)]
    public class TicketsController(
        AppDbContext context,
        ITicketService ticketService,
        IFileStorageService fileStorageService,
        UserManager<ApplicationUser> userManager) : Controller
    {
        private const int MaxAttachmentsPerSubmission = 3;
        private const int DefaultPageSize = 8;

        // Renders the IT Agent & Admin Ticket Queue page (data table loads via AJAX from GetQueueData)
        [HttpGet]
        [Authorize(Policy = AppPolicies.AgentOrAdmin)]
        public async Task<IActionResult> Index(string? search = null)
        {
            var model = new TicketQueueViewModel
            {
                InitialSearch = search?.Trim(),
                Categories = await GetActiveCategorySelectListAsync(),
                Agents = await GetSupportStaffSelectListAsync()
            };

            return View(model);
        }

        // jQuery DataTables server-side endpoint: performs SQL filtering, sorting, and Skip/Take pagination
        [HttpPost]
        [Authorize(Policy = AppPolicies.AgentOrAdmin)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GetQueueData(
            int draw,
            int start,
            int length,
            TicketStatus? statusFilter = null,
            TicketPriority? priorityFilter = null,
            int? categoryId = null,
            string? assigneeFilter = null)
        {
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            // Read DataTables standard nested form keys reliably
            var searchValue = Request.Form["search[value]"].FirstOrDefault()?.Trim();
            var sortColumnIndexStr = Request.Form["order[0][column]"].FirstOrDefault();
            var sortDirection = Request.Form["order[0][dir]"].FirstOrDefault();
            var isDescending = !string.Equals(sortDirection, "asc", StringComparison.OrdinalIgnoreCase);

            // Clamp page size to a safe range
            var pageSize = length is > 0 and <= 100 ? length : 10;
            var skip = Math.Max(0, start);

            var baseQuery = context.Tickets.AsNoTracking();
            var recordsTotal = await baseQuery.CountAsync();

            var filteredQuery = baseQuery;

            // Apply dropdown filters
            if (statusFilter.HasValue)
            {
                filteredQuery = filteredQuery.Where(t => t.Status == statusFilter.Value);
            }

            if (priorityFilter.HasValue)
            {
                filteredQuery = filteredQuery.Where(t => t.Priority == priorityFilter.Value);
            }

            if (categoryId.HasValue && categoryId.Value > 0)
            {
                filteredQuery = filteredQuery.Where(t => t.CategoryId == categoryId.Value);
            }

            if (!string.IsNullOrWhiteSpace(assigneeFilter))
            {
                filteredQuery = assigneeFilter switch
                {
                    "unassigned" => filteredQuery.Where(t => t.AssignedToId == null),
                    "mine" when !string.IsNullOrWhiteSpace(currentUserId) =>
                        filteredQuery.Where(t => t.AssignedToId == currentUserId),
                    _ => filteredQuery.Where(t => t.AssignedToId == assigneeFilter)
                };
            }

            // Apply DataTables search box (matches TicketNumber, Title, or Category Name)
            if (!string.IsNullOrWhiteSpace(searchValue))
            {
                filteredQuery = filteredQuery.Where(t =>
                    t.TicketNumber.Contains(searchValue) ||
                    t.Title.Contains(searchValue) ||
                    t.Category.Name.Contains(searchValue));
            }

            var recordsFiltered = await filteredQuery.CountAsync();

            // Map DataTables column index to an explicit SQL ORDER BY clause
            filteredQuery = sortColumnIndexStr switch
            {
                "0" => isDescending
                    ? filteredQuery.OrderByDescending(t => t.TicketNumber)
                    : filteredQuery.OrderBy(t => t.TicketNumber),
                "1" => isDescending
                    ? filteredQuery.OrderByDescending(t => t.Category.Name)
                    : filteredQuery.OrderBy(t => t.Category.Name),
                "2" => isDescending
                    ? filteredQuery.OrderByDescending(t => t.Priority)
                    : filteredQuery.OrderBy(t => t.Priority),
                "3" => isDescending
                    ? filteredQuery.OrderByDescending(t => t.Status)
                    : filteredQuery.OrderBy(t => t.Status),
                "5" => isDescending
                    ? filteredQuery.OrderByDescending(t => t.SlaDueAt)
                    : filteredQuery.OrderBy(t => t.SlaDueAt),
                "6" => isDescending
                    ? filteredQuery.OrderByDescending(t => t.CreatedAt)
                    : filteredQuery.OrderBy(t => t.CreatedAt),
                _ => filteredQuery.OrderByDescending(t => t.CreatedAt)
            };

            // Fetch only the requested page directly from SQL Server
            var pageItems = await filteredQuery
                .Skip(skip)
                .Take(pageSize)
                .Select(t => new
                {
                    t.Id,
                    t.TicketNumber,
                    t.Title,
                    CategoryName = t.Category.Name,
                    t.Priority,
                    t.Status,
                    t.CreatedById,
                    t.AssignedToId,
                    t.CreatedAt,
                    t.SlaDueAt,
                    t.IsSlaBreached,
                    t.RowVersion
                })
                .ToListAsync();

            // Resolve creator and assignee full names for the current page in one query
            var userIds = pageItems
                .SelectMany(t => new[] { t.CreatedById, t.AssignedToId })
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Select(id => id!)
                .Distinct()
                .ToList();

            var userNames = userIds.Count > 0
                ? await context.Users
                    .AsNoTracking()
                    .Where(u => userIds.Contains(u.Id))
                    .ToDictionaryAsync(u => u.Id, u => u.FullName)
                : new Dictionary<string, string>();

            var utcNow = DateTime.UtcNow;

            var rows = pageItems.Select(t =>
            {
                var (slaText, slaState) = BuildSlaSummary(t.SlaDueAt, t.IsSlaBreached, t.Status, utcNow);
                var isOpen = t.Status is not (TicketStatus.Resolved or TicketStatus.Closed);

                return new TicketQueueRowDto
                {
                    Id = t.Id,
                    TicketNumber = t.TicketNumber,
                    Title = t.Title,
                    CategoryName = t.CategoryName,
                    PriorityValue = (int)t.Priority,
                    PriorityLabel = t.Priority.ToString(),
                    StatusValue = (int)t.Status,
                    StatusLabel = t.Status switch
                    {
                        TicketStatus.InProgress => "In Progress",
                        TicketStatus.PendingUser => "Pending User",
                        _ => t.Status.ToString()
                    },
                    CreatedByName = userNames.TryGetValue(t.CreatedById, out var creator) ? creator : "Unknown",
                    AssignedToId = t.AssignedToId,
                    AssignedToName = t.AssignedToId is not null && userNames.TryGetValue(t.AssignedToId, out var agent)
                        ? agent
                        : null,
                    CreatedAtDisplay = t.CreatedAt.ToString("yyyy-MM-dd HH:mm"),
                    SlaText = slaText,
                    SlaState = slaState,
                    RowVersionBase64 = Convert.ToBase64String(t.RowVersion),
                    CanAssignToMe = isOpen && t.AssignedToId != currentUserId
                };
            }).ToList();

            return Json(new
            {
                draw,
                recordsTotal,
                recordsFiltered,
                data = rows
            });
        }

        // AJAX endpoint allowing an IT Agent or Admin to claim a ticket with optimistic concurrency verification
        [HttpPost]
        [Authorize(Policy = AppPolicies.AgentOrAdmin)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignToMe(int id, string? rowVersion)
        {
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(currentUserId))
            {
                return Unauthorized();
            }

            byte[]? rowVersionBytes = null;
            if (!string.IsNullOrWhiteSpace(rowVersion))
            {
                try
                {
                    rowVersionBytes = Convert.FromBase64String(rowVersion);
                }
                catch (FormatException)
                {
                    return BadRequest(new { succeeded = false, message = "Invalid concurrency token." });
                }
            }

            var result = await ticketService.AssignToAgentAsync(id, currentUserId, rowVersionBytes);

            if (!result.Succeeded)
            {
                return Json(new
                {
                    succeeded = false,
                    isConcurrencyConflict = result.IsConcurrencyConflict,
                    message = result.ErrorMessage ?? "Could not assign ticket."
                });
            }

            return Json(new
            {
                succeeded = true,
                message = "Ticket assigned to you."
            });
        }

        // Loads active Agents and Admins to populate the Assignee filter dropdown
        private async Task<List<SelectListItem>> GetSupportStaffSelectListAsync()
        {
            var agents = await userManager.GetUsersInRoleAsync(AppRoles.Agent);
            var admins = await userManager.GetUsersInRoleAsync(AppRoles.Admin);

            return agents
                .Concat(admins)
                .GroupBy(u => u.Id)
                .Select(g => g.First())
                .Where(u => u.IsActive)
                .OrderBy(u => u.FullName)
                .Select(u => new SelectListItem
                {
                    Value = u.Id,
                    Text = u.FullName
                })
                .ToList();
        }

        // Mirrors the SLA countdown wording used by @Html.SlaCountdown for JSON table rows
        private static (string Text, string State) BuildSlaSummary(
            DateTime? slaDueAt,
            bool isSlaBreached,
            TicketStatus status,
            DateTime utcNow)
        {
            if (!slaDueAt.HasValue)
            {
                return ("No SLA", "none");
            }

            if (status is TicketStatus.Resolved or TicketStatus.Closed)
            {
                return isSlaBreached
                    ? ("Resolved (Breached)", "breached-soft")
                    : ("SLA Met", "met");
            }

            var remaining = slaDueAt.Value - utcNow;

            if (isSlaBreached || remaining <= TimeSpan.Zero)
            {
                var overdue = remaining.Duration();
                var overdueText = overdue.TotalHours >= 1
                    ? $"{(int)overdue.TotalHours}h {overdue.Minutes}m overdue"
                    : $"{Math.Max(1, overdue.Minutes)}m overdue";
                return ($"Breached ({overdueText})", "breached");
            }

            if (remaining.TotalHours < 2)
            {
                var leftText = remaining.TotalHours >= 1
                    ? $"{(int)remaining.TotalHours}h {remaining.Minutes}m left"
                    : $"{Math.Max(1, remaining.Minutes)}m left";
                return ($"At Risk ({leftText})", "at-risk");
            }

            var onTrackText = remaining.TotalDays >= 1
                ? $"{(int)remaining.TotalDays}d {remaining.Hours}h left"
                : $"{(int)remaining.TotalHours}h {remaining.Minutes}m left";

            return (onTrackText, "on-track");
        }

        // Shows the Submit New Ticket form
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var model = new CreateTicketViewModel
            {
                Categories = await GetActiveCategorySelectListAsync()
            };

            return View(model);
        }

        // Validates and creates a new support ticket along with any optional attachments
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateTicketViewModel model)
        {
            var uploadedFiles = model.Attachments?
                .Where(f => f is not null && f.Length > 0)
                .ToList() ?? [];

            // Validate optional attachments before saving anything to SQL Server
            ValidateUploadedFiles(uploadedFiles);

            if (!ModelState.IsValid)
            {
                model.Categories = await GetActiveCategorySelectListAsync();
                return View(model);
            }

            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(currentUserId))
            {
                return Challenge();
            }

            var createResult = await ticketService.CreateTicketAsync(new CreateTicketRequest(
                model.Title,
                model.Description,
                model.CategoryId,
                model.Priority,
                currentUserId));

            if (!createResult.Succeeded || createResult.Data is null)
            {
                ModelState.AddModelError(string.Empty, createResult.ErrorMessage ?? "Could not submit ticket.");
                model.Categories = await GetActiveCategorySelectListAsync();
                return View(model);
            }

            var createdTicket = createResult.Data;

            // Save any uploaded attachments to private disk storage (App_Data/Uploads) and record metadata in SQL Server
            if (uploadedFiles.Count > 0)
            {
                var attachmentEntities = new List<TicketAttachment>();

                foreach (var file in uploadedFiles)
                {
                    await using var stream = file.OpenReadStream();
                    var storageResult = await fileStorageService.SaveFileAsync(
                        stream,
                        file.FileName,
                        file.ContentType,
                        file.Length);

                    if (storageResult.Succeeded && storageResult.Data is not null)
                    {
                        attachmentEntities.Add(new TicketAttachment
                        {
                            TicketId = createdTicket.Id,
                            UploadedById = currentUserId,
                            OriginalFileName = storageResult.Data.OriginalFileName,
                            StoredFileName = storageResult.Data.StoredFileName,
                            ContentType = storageResult.Data.ContentType,
                            FileSizeBytes = storageResult.Data.FileSizeBytes,
                            UploadedAt = DateTime.UtcNow
                        });
                    }
                }

                if (attachmentEntities.Count > 0)
                {
                    context.TicketAttachments.AddRange(attachmentEntities);
                    await context.SaveChangesAsync();
                }
            }

            TempData["Success"] = $"Ticket {createdTicket.TicketNumber} submitted successfully!";
            return RedirectToAction(nameof(MyTickets));
        }

        // Displays a filterable, server-side paginated list of tickets created by the current user
        [HttpGet]
        public async Task<IActionResult> MyTickets(
            string? search = null,
            TicketStatus? statusFilter = null,
            int page = 1)
        {
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(currentUserId))
            {
                return Challenge();
            }

            page = Math.Max(1, page);

            var query = context.Tickets
                .AsNoTracking()
                .Where(t => t.CreatedById == currentUserId);

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(t =>
                    t.TicketNumber.Contains(term) ||
                    t.Title.Contains(term));
            }

            if (statusFilter.HasValue)
            {
                query = query.Where(t => t.Status == statusFilter.Value);
            }

            var totalCount = await query.CountAsync();
            var totalPages = totalCount == 0 ? 1 : (int)Math.Ceiling((double)totalCount / DefaultPageSize);
            if (page > totalPages)
            {
                page = totalPages;
            }

            // Server-side pagination directly in SQL Server via Skip/Take
            var pageTickets = await query
                .OrderByDescending(t => t.CreatedAt)
                .Skip((page - 1) * DefaultPageSize)
                .Take(DefaultPageSize)
                .Select(t => new
                {
                    t.Id,
                    t.TicketNumber,
                    t.Title,
                    CategoryName = t.Category.Name,
                    t.Priority,
                    t.Status,
                    t.AssignedToId,
                    t.CreatedAt,
                    t.SlaDueAt,
                    t.IsSlaBreached,
                    Attachments = t.Attachments
                        .OrderBy(a => a.UploadedAt)
                        .Select(a => new AttachmentLinkViewModel
                        {
                            Id = a.Id,
                            OriginalFileName = a.OriginalFileName
                        })
                        .ToList()
                })
                .ToListAsync();

            // Resolve assigned agent full names for just the current page in one small query
            var assigneeIds = pageTickets
                .Where(t => !string.IsNullOrWhiteSpace(t.AssignedToId))
                .Select(t => t.AssignedToId!)
                .Distinct()
                .ToList();

            var assigneeNames = assigneeIds.Count > 0
                ? await context.Users
                    .AsNoTracking()
                    .Where(u => assigneeIds.Contains(u.Id))
                    .ToDictionaryAsync(u => u.Id, u => u.FullName)
                : new Dictionary<string, string>();

            var model = new MyTicketsViewModel
            {
                Search = search,
                StatusFilter = statusFilter,
                CurrentPage = page,
                PageSize = DefaultPageSize,
                TotalCount = totalCount,
                Tickets = pageTickets.Select(t => new MyTicketRowViewModel
                {
                    Id = t.Id,
                    TicketNumber = t.TicketNumber,
                    Title = t.Title,
                    CategoryName = t.CategoryName,
                    Priority = t.Priority,
                    Status = t.Status,
                    AssignedToName = t.AssignedToId is not null && assigneeNames.TryGetValue(t.AssignedToId, out var name)
                        ? name
                        : null,
                    CreatedAt = t.CreatedAt,
                    SlaDueAt = t.SlaDueAt,
                    IsSlaBreached = t.IsSlaBreached,
                    Attachments = t.Attachments
                }).ToList()
            };

            return View(model);
        }

        // Streams an attachment from private disk storage only if the user is authorized to view the ticket
        [HttpGet]
        public async Task<IActionResult> DownloadAttachment(int id)
        {
            var attachment = await context.TicketAttachments
                .AsNoTracking()
                .Include(a => a.Ticket)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (attachment is null)
            {
                return NotFound();
            }

            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var isOwner = attachment.Ticket.CreatedById == currentUserId;
            var isSupportStaff = User.IsInRole(AppRoles.Agent) || User.IsInRole(AppRoles.Admin);

            if (!isOwner && !isSupportStaff)
            {
                return Forbid();
            }

            var fileStream = await fileStorageService.OpenReadAsync(attachment.StoredFileName);
            if (fileStream is null)
            {
                TempData["Error"] = "Attachment file could not be found on the server.";
                return RedirectToAction(nameof(MyTickets));
            }

            // Send the private GUID file back to the browser using its friendly original filename
            return File(fileStream, attachment.ContentType, attachment.OriginalFileName);
        }

        private async Task<List<SelectListItem>> GetActiveCategorySelectListAsync()
        {
            return await context.Categories
                .AsNoTracking()
                .Where(c => c.IsActive)
                .OrderBy(c => c.Name)
                .Select(c => new SelectListItem
                {
                    Value = c.Id.ToString(),
                    Text = c.Name
                })
                .ToListAsync();
        }

        private void ValidateUploadedFiles(List<IFormFile> files)
        {
            if (files.Count > MaxAttachmentsPerSubmission)
            {
                ModelState.AddModelError(
                    nameof(CreateTicketViewModel.Attachments),
                    $"You can upload up to {MaxAttachmentsPerSubmission} files per ticket.");
                return;
            }

            foreach (var file in files)
            {
                if (file.Length > fileStorageService.MaxFileSizeBytes)
                {
                    ModelState.AddModelError(
                        nameof(CreateTicketViewModel.Attachments),
                        $"'{Path.GetFileName(file.FileName)}' exceeds the 5 MB file size limit.");
                }

                var extension = Path.GetExtension(file.FileName);
                if (string.IsNullOrWhiteSpace(extension) || !fileStorageService.AllowedExtensions.Contains(extension))
                {
                    ModelState.AddModelError(
                        nameof(CreateTicketViewModel.Attachments),
                        $"'{Path.GetFileName(file.FileName)}' has an unsupported file type.");
                }
            }
        }

        // Displays ticket details, attachments, role-filtered comments, management panel, and audit timeline
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(currentUserId))
            {
                return Challenge();
            }

            var isSupportStaff = User.IsInRole(AppRoles.Agent) || User.IsInRole(AppRoles.Admin);

            var ticket = await context.Tickets
                .AsNoTracking()
                .Include(t => t.Category)
                .Include(t => t.Attachments)
                .Include(t => t.Comments)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (ticket is null)
            {
                return NotFound();
            }

            // Employees can only view tickets they created; Agents and Admins can view any ticket
            if (!isSupportStaff && ticket.CreatedById != currentUserId)
            {
                return Forbid();
            }

            // Security rule: strip agent-only internal notes before building the Employee view model
            var visibleComments = ticket.Comments
                .Where(c => isSupportStaff || !c.IsInternalNote)
                .OrderBy(c => c.CreatedAt)
                .ToList();

            // Resolve all relevant user profiles (creator, assignee, and comment authors) in one query
            var userIds = new HashSet<string> { ticket.CreatedById };
            if (!string.IsNullOrWhiteSpace(ticket.AssignedToId))
            {
                userIds.Add(ticket.AssignedToId);
            }
            foreach (var comment in visibleComments)
            {
                userIds.Add(comment.AuthorId);
            }

            var usersById = await context.Users
                .AsNoTracking()
                .Where(u => userIds.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id);

            // Identify which comment authors are IT Support vs. Employees for clear thread badges
            var supportRoleUserIds = (await userManager.GetUsersInRoleAsync(AppRoles.Admin))
                .Concat(await userManager.GetUsersInRoleAsync(AppRoles.Agent))
                .Select(u => u.Id)
                .ToHashSet();

            usersById.TryGetValue(ticket.CreatedById, out var creator);
            ApplicationUser? assignee = null;
            if (!string.IsNullOrWhiteSpace(ticket.AssignedToId))
            {
                usersById.TryGetValue(ticket.AssignedToId, out assignee);
            }

            // Build category dropdown (active categories + current category in case it was deactivated later)
            var categories = isSupportStaff
                ? await context.Categories
                    .AsNoTracking()
                    .Where(c => c.IsActive || c.Id == ticket.CategoryId)
                    .OrderBy(c => c.Name)
                    .Select(c => new SelectListItem
                    {
                        Value = c.Id.ToString(),
                        Text = c.IsActive ? c.Name : $"{c.Name} (Inactive)"
                    })
                    .ToListAsync()
                : [];

            // Populate status dropdown strictly from TicketStateMachine's legal next states
            var selectableStatuses = isSupportStaff
                ? TicketStateMachine.GetSelectableStatuses(ticket.Status)
                    .Select(s => new SelectListItem
                    {
                        Value = ((int)s).ToString(),
                        Text = FormatStatusLabel(s)
                    })
                    .ToList()
                : [];

            var model = new TicketDetailsViewModel
            {
                Id = ticket.Id,
                TicketNumber = ticket.TicketNumber,
                Title = ticket.Title,
                Description = ticket.Description,
                Status = ticket.Status,
                Priority = ticket.Priority,
                CategoryId = ticket.CategoryId,
                CategoryName = ticket.Category.Name,
                CreatedByName = creator?.FullName ?? "Unknown User",
                CreatedByDepartment = creator?.Department ?? string.Empty,
                AssignedToId = ticket.AssignedToId,
                AssignedToName = assignee?.FullName,
                CreatedAt = ticket.CreatedAt,
                UpdatedAt = ticket.UpdatedAt,
                ResolvedAt = ticket.ResolvedAt,
                ClosedAt = ticket.ClosedAt,
                SlaDueAt = ticket.SlaDueAt,
                IsSlaBreached = ticket.IsSlaBreached,
                CanManageTicket = isSupportStaff,
                Attachments = ticket.Attachments
                    .OrderBy(a => a.UploadedAt)
                    .Select(a => new TicketAttachmentItemViewModel
                    {
                        Id = a.Id,
                        OriginalFileName = a.OriginalFileName,
                        FileSizeBytes = a.FileSizeBytes,
                        UploadedAt = a.UploadedAt
                    })
                    .ToList(),
                Comments = visibleComments.Select(c =>
                {
                    usersById.TryGetValue(c.AuthorId, out var author);
                    return new TicketCommentItemViewModel
                    {
                        Id = c.Id,
                        AuthorName = author?.FullName ?? "Unknown User",
                        AuthorRoleLabel = supportRoleUserIds.Contains(c.AuthorId) ? "IT Support" : "Requester",
                        Body = c.Body,
                        IsInternalNote = c.IsInternalNote,
                        CreatedAt = c.CreatedAt
                    };
                }).ToList(),
                NewComment = new AddCommentInputModel { TicketId = ticket.Id },
                ManagementForm = new UpdateTicketInputModel
                {
                    TicketId = ticket.Id,
                    Status = ticket.Status,
                    Priority = ticket.Priority,
                    CategoryId = ticket.CategoryId,
                    AssignedToId = ticket.AssignedToId,
                    RowVersionBase64 = Convert.ToBase64String(ticket.RowVersion)
                },
                SelectableStatuses = selectableStatuses,
                Categories = categories,
                Agents = isSupportStaff ? await GetSupportStaffSelectListAsync() : []
            };

            return View(model);
        }

        // Posts a public reply (or agent-only internal note) on a ticket
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddComment([Bind(Prefix = "NewComment")] AddCommentInputModel input)
        {
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(currentUserId))
            {
                return Challenge();
            }

            var isSupportStaff = User.IsInRole(AppRoles.Agent) || User.IsInRole(AppRoles.Admin);

            var ticketInfo = await context.Tickets
                .AsNoTracking()
                .Where(t => t.Id == input.TicketId)
                .Select(t => new { t.Id, t.CreatedById, t.Status })
                .FirstOrDefaultAsync();

            if (ticketInfo is null)
            {
                return NotFound();
            }

            // Prevent employees from posting comments to someone else's ticket
            if (!isSupportStaff && ticketInfo.CreatedById != currentUserId)
            {
                return Forbid();
            }

            if (ticketInfo.Status == TicketStatus.Closed)
            {
                TempData["Warning"] = "This ticket is closed and can no longer receive new comments.";
                return RedirectToAction(nameof(Details), new { id = input.TicketId });
            }

            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Please enter a valid comment (at least 2 characters).";
                return RedirectToAction(nameof(Details), new { id = input.TicketId });
            }

            // TicketService enforces canPostInternalNote server-side so Employees can never forge internal notes
            var result = await ticketService.AddCommentAsync(
                input.TicketId,
                currentUserId,
                input.Body,
                input.IsInternalNote,
                canPostInternalNote: isSupportStaff);

            if (!result.Succeeded)
            {
                TempData["Error"] = result.ErrorMessage ?? "Could not post comment.";
            }
            else
            {
                var isSavedInternal = result.Data?.IsInternalNote == true;
                TempData["Success"] = isSavedInternal
                    ? "Internal note added (visible to IT staff only)."
                    : "Comment posted.";
            }

            return RedirectToAction(nameof(Details), new { id = input.TicketId });
        }

        // Updates ticket Status, Priority, Category, and Assignee with state-machine & RowVersion checks
        [HttpPost]
        [Authorize(Policy = AppPolicies.AgentOrAdmin)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateTicket([Bind(Prefix = "ManagementForm")] UpdateTicketInputModel input)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Please check the selected ticket details and try again.";
                return RedirectToAction(nameof(Details), new { id = input.TicketId });
            }

            byte[] rowVersionBytes;
            try
            {
                rowVersionBytes = Convert.FromBase64String(input.RowVersionBase64);
            }
            catch (FormatException)
            {
                TempData["Error"] = "Invalid concurrency token. Please reload the ticket and try again.";
                return RedirectToAction(nameof(Details), new { id = input.TicketId });
            }

            var result = await ticketService.UpdateTicketAsync(new UpdateTicketRequest(
                input.TicketId,
                input.Status,
                input.Priority,
                input.CategoryId,
                input.AssignedToId,
                rowVersionBytes));

            if (!result.Succeeded)
            {
                TempData[result.IsConcurrencyConflict ? "Warning" : "Error"] =
                    result.ErrorMessage ?? "Could not update ticket.";
            }
            else
            {
                TempData["Success"] = "Ticket updated successfully.";
            }

            return RedirectToAction(nameof(Details), new { id = input.TicketId });
        }

        private static string FormatStatusLabel(TicketStatus status) => status switch
        {
            TicketStatus.InProgress => "In Progress",
            TicketStatus.PendingUser => "Pending User",
            _ => status.ToString()
        };
    }
}
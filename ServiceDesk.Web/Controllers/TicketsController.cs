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

namespace ServiceDesk.Web.Controllers
{

    /// <summary>
    /// Handles employee ticket submission, personal ticket tracking (My Tickets),
    /// and authorized attachment downloads.
    /// </summary>
    [Authorize(Policy = AppPolicies.AuthenticatedUser)]
    public class TicketsController(
        AppDbContext context,
        ITicketService ticketService,
        IFileStorageService fileStorageService) : Controller
    {
        private const int MaxAttachmentsPerSubmission = 3;
        private const int DefaultPageSize = 8;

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
    }
}
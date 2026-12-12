using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using ServiceDesk.Core.Enums;

namespace ServiceDesk.Web.ViewModels.Tickets
{

    /// <summary>
    /// Full data package for the Ticket Details page: issue summary, downloadable attachments,
    /// role-filtered comment thread, and the Agent/Admin management form.
    /// </summary>
    public class TicketDetailsViewModel
    {
        public int Id { get; set; }
        public string TicketNumber { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;

        public TicketStatus Status { get; set; }
        public TicketPriority Priority { get; set; }
        public int CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;

        public string CreatedByName { get; set; } = string.Empty;
        public string CreatedByDepartment { get; set; } = string.Empty;
        public string? AssignedToId { get; set; }
        public string? AssignedToName { get; set; }

        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public DateTime? ResolvedAt { get; set; }
        public DateTime? ClosedAt { get; set; }

        public DateTime? SlaDueAt { get; set; }
        public bool IsSlaBreached { get; set; }

        // Determines whether editable management controls and internal notes are shown
        public bool CanManageTicket { get; set; }
        public bool IsClosed => Status == TicketStatus.Closed;

        public List<TicketAttachmentItemViewModel> Attachments { get; set; } = [];
        public List<TicketCommentItemViewModel> Comments { get; set; } = [];

        // Form models bound to the Add Comment and Save Changes POST actions
        public AddCommentInputModel NewComment { get; set; } = new();
        public UpdateTicketInputModel ManagementForm { get; set; } = new();

        // Dropdown lists for the Agent/Admin management card
        public List<SelectListItem> SelectableStatuses { get; set; } = [];
        public List<SelectListItem> Categories { get; set; } = [];
        public List<SelectListItem> Agents { get; set; } = [];
    }

    public class TicketAttachmentItemViewModel
    {
        public int Id { get; set; }
        public string OriginalFileName { get; set; } = string.Empty;
        public long FileSizeBytes { get; set; }
        public DateTime UploadedAt { get; set; }

        public string ReadableFileSize => FileSizeBytes switch
        {
            >= 1024 * 1024 => $"{FileSizeBytes / (1024.0 * 1024.0):F1} MB",
            >= 1024 => $"{FileSizeBytes / 1024.0:F1} KB",
            _ => $"{FileSizeBytes} B"
        };
    }

    public class TicketCommentItemViewModel
    {
        public int Id { get; set; }
        public string AuthorName { get; set; } = string.Empty;
        public string AuthorRoleLabel { get; set; } = string.Empty;
        public string Body { get; set; } = string.Empty;
        public bool IsInternalNote { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    /// <summary>
    /// Input model for posting a public reply or agent-only internal note.
    /// </summary>
    public class AddCommentInputModel
    {
        public int TicketId { get; set; }

        [Required(ErrorMessage = "Please enter a comment before posting.")]
        [StringLength(3000, MinimumLength = 2, ErrorMessage = "Comment must be between 2 and 3,000 characters.")]
        [Display(Name = "Comment")]
        public string Body { get; set; } = string.Empty;

        [Display(Name = "Internal Note (IT Agents & Admins only)")]
        public bool IsInternalNote { get; set; }
    }

    /// <summary>
    /// Input model for the Agent/Admin Ticket Details management card.
    /// Carries the Base64-encoded SQL Server RowVersion for optimistic concurrency checks.
    /// </summary>
    public class UpdateTicketInputModel
    {
        public int TicketId { get; set; }

        [Required]
        [Display(Name = "Status")]
        public TicketStatus Status { get; set; }

        [Required]
        [Display(Name = "Priority")]
        public TicketPriority Priority { get; set; }

        [Required]
        [Range(1, int.MaxValue, ErrorMessage = "Please choose a valid category.")]
        [Display(Name = "Category")]
        public int CategoryId { get; set; }

        [Display(Name = "Assigned Agent")]
        public string? AssignedToId { get; set; }

        [Required]
        public string RowVersionBase64 { get; set; } = string.Empty;
    }

    /// <summary>
    /// Single formatted audit entry displayed by TicketTimelineViewComponent.
    /// </summary>
    public class TicketTimelineItemViewModel
    {
        public string FieldDisplayName { get; set; } = string.Empty;
        public string OldValueDisplay { get; set; } = string.Empty;
        public string NewValueDisplay { get; set; } = string.Empty;
        public string ChangedByName { get; set; } = string.Empty;
        public DateTime ChangedAt { get; set; }
    }
}
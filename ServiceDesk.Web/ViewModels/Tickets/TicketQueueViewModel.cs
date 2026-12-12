using Microsoft.AspNetCore.Mvc.Rendering;

namespace ServiceDesk.Web.ViewModels.Tickets
{

    /// <summary>
    /// Provides filter dropdown options and any initial topbar search term
    /// for the Agent/Admin Ticket Queue page.
    /// </summary>
    public class TicketQueueViewModel
    {
        public string? InitialSearch { get; set; }
        public List<SelectListItem> Categories { get; set; } = [];
        public List<SelectListItem> Agents { get; set; } = [];
    }

    /// <summary>
    /// Single ticket row serialized to JSON for jQuery DataTables server-side rendering.
    /// </summary>
    public class TicketQueueRowDto
    {
        public int Id { get; set; }
        public string TicketNumber { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;

        public int PriorityValue { get; set; }
        public string PriorityLabel { get; set; } = string.Empty;

        public int StatusValue { get; set; }
        public string StatusLabel { get; set; } = string.Empty;

        public string CreatedByName { get; set; } = string.Empty;
        public string? AssignedToId { get; set; }
        public string? AssignedToName { get; set; }

        public string CreatedAtDisplay { get; set; } = string.Empty;

        // Pre-computed SLA display label and visual state ("met", "breached", "at-risk", "on-track", "none")
        public string SlaText { get; set; } = string.Empty;
        public string SlaState { get; set; } = string.Empty;

        // Base64-encoded SQL Server rowversion passed back during "Assign to Me" for concurrency safety
        public string RowVersionBase64 { get; set; } = string.Empty;

        public bool CanAssignToMe { get; set; }
    }
}
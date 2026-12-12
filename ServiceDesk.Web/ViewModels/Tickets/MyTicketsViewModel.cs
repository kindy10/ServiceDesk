using ServiceDesk.Core.Enums;

namespace ServiceDesk.Web.ViewModels.Tickets
{

    /// <summary>
    /// Holds the filtered, server-side paginated list of tickets submitted by the signed-in user.
    /// </summary>
    public class MyTicketsViewModel
    {
        public string? Search { get; set; }
        public TicketStatus? StatusFilter { get; set; }

        public int CurrentPage { get; set; } = 1;
        public int PageSize { get; set; } = 8;
        public int TotalCount { get; set; }
        public int TotalPages => TotalCount == 0 ? 1 : (int)Math.Ceiling((double)TotalCount / PageSize);

        public bool HasPreviousPage => CurrentPage > 1;
        public bool HasNextPage => CurrentPage < TotalPages;

        public List<MyTicketRowViewModel> Tickets { get; set; } = [];
    }

    public class MyTicketRowViewModel
    {
        public int Id { get; set; }
        public string TicketNumber { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;
        public TicketPriority Priority { get; set; }
        public TicketStatus Status { get; set; }
        public string? AssignedToName { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? SlaDueAt { get; set; }
        public bool IsSlaBreached { get; set; }
        public List<AttachmentLinkViewModel> Attachments { get; set; } = [];
    }

    public class AttachmentLinkViewModel
    {
        public int Id { get; set; }
        public string OriginalFileName { get; set; } = string.Empty;
    }
}
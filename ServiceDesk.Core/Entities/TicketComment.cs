namespace ServiceDesk.Core.Entities
{
    /// <summary>
    /// Represents a public reply or a private agent-only note on a ticket.
    /// </summary>
    public class TicketComment
    {
        public int Id { get; set; }
        public int TicketId { get; set; }
        public Ticket? Ticket { get; set;} = null!;

        public string AuthorId { get; set; } = string.Empty;
        public string Body { get; set; } = string.Empty;

        //When true, the comment is visible only to IT Agents and Admins (hidden from Employees)
        public bool IsInternalNote { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
    }
}

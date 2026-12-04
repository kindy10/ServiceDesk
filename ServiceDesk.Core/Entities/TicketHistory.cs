namespace ServiceDesk.Core.Entities
{
    /// <summary>
    /// Immutable audit log entry recording field-level changes to a ticket
    /// (e.g.. status transitions, priority changes, or reassignments)
    /// Automatically populated by an EF Core SaveChangesInterceptor.
    /// </summary>
    public class TicketHistory
    {
        public int Id { get; set; }
        public int  TicketId{ get; set; }
        public Ticket Ticket { get; set; } = null!;

        public string ChangedById { get; set; } = string.Empty;
        public string FieldName { get; set; } = string.Empty;
        public string? OldValue { get; set; }
        public string? NewValue { get; set; }
        public DateTime ChangedAt { get; set; } = DateTime.UtcNow;
    }

    }
}

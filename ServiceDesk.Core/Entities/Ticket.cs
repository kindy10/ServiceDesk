using ServiceDesk.Core.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace ServiceDesk.Core.Entities
{
    /// <summary>
    /// Core aggregate representing an employee-reported IT incident or service request.
    /// </summary>
    public  class Ticket
    {
        public int Id { get; set; }

        //readable identifier displayed in the UI and emails (e.g., INC-2026-0001)
        public string TicketNumber { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;

        public TicketStatus Status { get; set; } = TicketStatus.New;
        public TicketPriority Priority { get; set; } = TicketPriority.Medium;

        //Category relationship
        public int CategoryId { get; set; }
        public Category? Category { get; set; }

        // Stored as plain string FKs to keep ServiceDesk.Core decoupled from ASP.NET Identity.
        // Foreign key constraints to AspNetUsers are configured via Fluent API in Infrastructure.
        public string CreatedById { get; set; } = string.Empty;
        public string? AssignedToId { get; set; }

        //Always store timestamps in UTC; convert to local time only in the UI layer
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }
        public DateTime? ResolvedAt { get; set; }
        public DateTime? ClosedAt { get; set; }

        //SLA tracking fields updated on creation and monitored by the background workder

        public DateTime? SlaDueAt { get; set; }
        public bool IsSlaBreached { get; set; } = false;

        //Mapped too SQL Server 'rowversion' for for optimistic concurrency control,
        // preventing two agents from silently overwriting each other's updates
        public byte[] RowVersion { get; set; } = [];

        //Navigation collections
        public ICollection<TicketComment> Comments { get; set; } = [];
        public ICollection<TicketAttachment> Attachments { get; set; } = [];
        public ICollection<TicketHistory> History { get; set; } = [];
    }

    }
}

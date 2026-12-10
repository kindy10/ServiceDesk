using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using ServiceDesk.Core.Entities;
using ServiceDesk.Core.Interfaces;

namespace ServiceDesk.Infrastructure.Data.Interceptors
{
    /// <summary>
    /// Runs just before changes are saved to the database.
    /// When a ticket is updated, it sets UpdatedAt and writes a TicketHistory row
    /// for each important field that changed, so controllers and services do not have to.
    /// </summary>
    public class AuditSaveChangesInterceptor : SaveChangesInterceptor
    {
        // Ticket fields we keep a history for. nameof makes the compiler catch renames.
        private static readonly string[] AuditedFields =
        [
            nameof(Ticket.Status),
            nameof(Ticket.Priority),
            nameof(Ticket.AssignedToId),
            nameof(Ticket.CategoryId)
        ];

        // Tells us who is making the current request.
        private readonly ICurrentUserService _currentUserService;

        /// <summary>
        /// Creates the interceptor with the service that knows the current user.
        /// </summary>
        public AuditSaveChangesInterceptor(ICurrentUserService currentUserService)
        {
            _currentUserService = currentUserService;
        }

        /// <summary>
        /// Called before a normal (synchronous) save.
        /// </summary>
        public override InterceptionResult<int> SavingChanges(
            DbContextEventData eventData,
            InterceptionResult<int> result)
        {
            RecordTicketAuditEntries(eventData.Context);
            return base.SavingChanges(eventData, result);
        }

        /// <summary>
        /// Called before an async save. Uses the same logic as the synchronous version.
        /// </summary>
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            RecordTicketAuditEntries(eventData.Context);
            return base.SavingChangesAsync(eventData, result, cancellationToken);
        }

        /// <summary>
        /// Finds modified tickets, updates their UpdatedAt, and adds a TicketHistory row
        /// for every audited field whose value really changed.
        /// </summary>
        private void RecordTicketAuditEntries(DbContext? context)
        {
            if (context is null)
            {
                return;
            }

            // Take the time once so every row from this save shares the same timestamp.
            var utcNow = DateTime.UtcNow;
            var userId = _currentUserService.UserId;

            // Collect new rows here first; adding them inside the loop would break it.
            var historyEntries = new List<TicketHistory>();

            foreach (var entry in context.ChangeTracker.Entries<Ticket>())
            {
                if (entry.State != EntityState.Modified)
                {
                    continue;
                }

                entry.Entity.UpdatedAt = utcNow;

                // No signed-in user (seeding, background jobs): skip history to avoid
                // a foreign key error on the AspNetUsers table.
                if (string.IsNullOrWhiteSpace(userId))
                {
                    continue;
                }

                foreach (var fieldName in AuditedFields)
                {
                    var property = entry.Property(fieldName);
                    var oldValue = property.OriginalValue?.ToString();
                    var newValue = property.CurrentValue?.ToString();

                    // Only log real changes, not values that were set to the same thing.
                    if (!property.IsModified || oldValue == newValue)
                    {
                        continue;
                    }

                    historyEntries.Add(new TicketHistory
                    {
                        TicketId = entry.Entity.Id,
                        ChangedById = userId,
                        FieldName = fieldName,
                        OldValue = oldValue,
                        NewValue = newValue,
                        ChangedAt = utcNow
                    });
                }
            }

            if (historyEntries.Count > 0)
            {
                context.Set<TicketHistory>().AddRange(historyEntries);
            }
        }
    }
}

using Microsoft.EntityFrameworkCore;
using ServiceDesk.Core.Common;
using ServiceDesk.Core.Domain;
using ServiceDesk.Core.Entities;
using ServiceDesk.Core.Enums;
using ServiceDesk.Core.Interfaces;
using ServiceDesk.Infrastructure.Data;

namespace ServiceDesk.Infrastructure.Services
{

    /// <summary>
    /// EF Core implementation of ITicketService handling sequential ticket numbering,
    /// SLA deadline calculation, state-machine validation, and optimistic concurrency.
    /// </summary>
    public class TicketService(AppDbContext context) : ITicketService
    {
        public async Task<ServiceResult<Ticket>> CreateTicketAsync(
            CreateTicketRequest request,
            CancellationToken cancellationToken = default)
        {
            var categoryExists = await context.Categories
                .AsNoTracking()
                .AnyAsync(c => c.Id == request.CategoryId && c.IsActive, cancellationToken);

            if (!categoryExists)
            {
                return ServiceResult<Ticket>.Fail("Please select an active support category.");
            }

            var utcNow = DateTime.UtcNow;
            var ticketNumber = await GenerateNextTicketNumberAsync(utcNow.Year, cancellationToken);
            var slaDueAt = await CalculateSlaDueDateAsync(request.Priority, utcNow, cancellationToken);

            var ticket = new Ticket
            {
                TicketNumber = ticketNumber,
                Title = request.Title.Trim(),
                Description = request.Description.Trim(),
                CategoryId = request.CategoryId,
                Priority = request.Priority,
                Status = TicketStatus.New,
                CreatedById = request.CreatedById,
                CreatedAt = utcNow,
                SlaDueAt = slaDueAt,
                IsSlaBreached = false
            };

            context.Tickets.Add(ticket);
            await context.SaveChangesAsync(cancellationToken);

            return ServiceResult<Ticket>.Ok(ticket);
        }

        public async Task<ServiceResult> AssignToAgentAsync(
            int ticketId,
            string agentId,
            byte[]? rowVersion = null,
            CancellationToken cancellationToken = default)
        {
            var ticket = await context.Tickets
                .FirstOrDefaultAsync(t => t.Id == ticketId, cancellationToken);

            if (ticket is null)
            {
                return ServiceResult.Fail("Ticket not found.");
            }

            if (ticket.Status == TicketStatus.Closed)
            {
                return ServiceResult.Fail("Closed tickets cannot be reassigned.");
            }

            // Apply the caller's RowVersion token when provided to catch simultaneous claims
            if (rowVersion is { Length: > 0 })
            {
                context.Entry(ticket).Property(t => t.RowVersion).OriginalValue = rowVersion;
            }

            ticket.AssignedToId = agentId;
            ticket.UpdatedAt = DateTime.UtcNow;

            // Automatically move freshly opened tickets from New -> Assigned
            if (ticket.Status == TicketStatus.New)
            {
                ticket.Status = TicketStatus.Assigned;
            }

            try
            {
                await context.SaveChangesAsync(cancellationToken);
                return ServiceResult.Ok();
            }
            catch (DbUpdateConcurrencyException)
            {
                return ServiceResult.ConcurrencyConflict(
                    "Another agent just updated or claimed this ticket. Please refresh the queue.");
            }
        }

        public async Task<ServiceResult> UpdateTicketAsync(
            UpdateTicketRequest request,
            CancellationToken cancellationToken = default)
        {
            var ticket = await context.Tickets
                .FirstOrDefaultAsync(t => t.Id == request.TicketId, cancellationToken);

            if (ticket is null)
            {
                return ServiceResult.Fail("Ticket not found.");
            }

            // Enforce the allowed lifecycle transitions
            if (!TicketStateMachine.CanTransition(ticket.Status, request.Status))
            {
                return ServiceResult.Fail(
                    $"Cannot change ticket status from {ticket.Status} directly to {request.Status}.");
            }

            var categoryExists = await context.Categories
                .AsNoTracking()
                .AnyAsync(c => c.Id == request.CategoryId, cancellationToken);

            if (!categoryExists)
            {
                return ServiceResult.Fail("Selected category does not exist.");
            }

            // Attach the original RowVersion submitted with the form for optimistic concurrency
            if (request.RowVersion is { Length: > 0 })
            {
                context.Entry(ticket).Property(t => t.RowVersion).OriginalValue = request.RowVersion;
            }

            var utcNow = DateTime.UtcNow;
            var priorityChanged = ticket.Priority != request.Priority;
            var previousStatus = ticket.Status;

            ticket.Status = request.Status;
            ticket.Priority = request.Priority;
            ticket.CategoryId = request.CategoryId;
            ticket.AssignedToId = string.IsNullOrWhiteSpace(request.AssignedToId)
                ? null
                : request.AssignedToId;
            ticket.UpdatedAt = utcNow;

            // Recalculate SLA deadline from original creation time if priority changed
            if (priorityChanged)
            {
                ticket.SlaDueAt = await CalculateSlaDueDateAsync(request.Priority, ticket.CreatedAt, cancellationToken);
            }

            // Maintain ResolvedAt and ClosedAt lifecycle timestamps
            if (request.Status == TicketStatus.Resolved && previousStatus != TicketStatus.Resolved)
            {
                ticket.ResolvedAt = utcNow;
            }
            else if (request.Status == TicketStatus.InProgress && previousStatus == TicketStatus.Resolved)
            {
                // Ticket was reopened — clear ResolvedAt
                ticket.ResolvedAt = null;
            }
            else if (request.Status == TicketStatus.Closed && previousStatus != TicketStatus.Closed)
            {
                ticket.ResolvedAt ??= utcNow;
                ticket.ClosedAt = utcNow;
            }

            // Update SLA breach flag against the relevant comparison timestamp
            if (ticket.SlaDueAt.HasValue)
            {
                var checkTime = ticket.ResolvedAt ?? utcNow;
                ticket.IsSlaBreached = checkTime > ticket.SlaDueAt.Value;
            }

            try
            {
                await context.SaveChangesAsync(cancellationToken);
                return ServiceResult.Ok();
            }
            catch (DbUpdateConcurrencyException)
            {
                return ServiceResult.ConcurrencyConflict();
            }
        }

        public async Task<ServiceResult<TicketComment>> AddCommentAsync(
            int ticketId,
            string authorId,
            string body,
            bool isInternalNote,
            bool canPostInternalNote,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(body))
            {
                return ServiceResult<TicketComment>.Fail("Comment text cannot be empty.");
            }

            var ticketExists = await context.Tickets
                .AsNoTracking()
                .AnyAsync(t => t.Id == ticketId, cancellationToken);

            if (!ticketExists)
            {
                return ServiceResult<TicketComment>.Fail("Ticket not found.");
            }

            // Never trust a forged Internal Note flag from an Employee
            var safeInternalFlag = isInternalNote && canPostInternalNote;

            var comment = new TicketComment
            {
                TicketId = ticketId,
                AuthorId = authorId,
                Body = body.Trim(),
                IsInternalNote = safeInternalFlag,
                CreatedAt = DateTime.UtcNow
            };

            context.TicketComments.Add(comment);
            await context.SaveChangesAsync(cancellationToken);

            return ServiceResult<TicketComment>.Ok(comment);
        }

        /// <summary>
        /// Generates sequential human-readable ticket numbers in the format INC-YYYY-0001.
        /// </summary>
        private async Task<string> GenerateNextTicketNumberAsync(int year, CancellationToken cancellationToken)
        {
            var prefix = $"INC-{year}-";

            var lastTicketNumber = await context.Tickets
                .AsNoTracking()
                .Where(t => t.TicketNumber.StartsWith(prefix))
                .OrderByDescending(t => t.TicketNumber)
                .Select(t => t.TicketNumber)
                .FirstOrDefaultAsync(cancellationToken);

            var nextSequence = 1;

            if (!string.IsNullOrEmpty(lastTicketNumber))
            {
                var suffix = lastTicketNumber[prefix.Length..];
                if (int.TryParse(suffix, out var lastSequence))
                {
                    nextSequence = lastSequence + 1;
                }
            }

            return $"{prefix}{nextSequence:D4}";
        }

        /// <summary>
        /// Looks up the matching SlaPolicy in SQL Server and computes the resolution due timestamp.
        /// </summary>
        private async Task<DateTime?> CalculateSlaDueDateAsync(
            TicketPriority priority,
            DateTime createdAtUtc,
            CancellationToken cancellationToken)
        {
            var resolutionHours = await context.SlaPolicies
                .AsNoTracking()
                .Where(s => s.Priority == priority)
                .Select(s => (int?)s.ResolutionHours)
                .FirstOrDefaultAsync(cancellationToken);

            return resolutionHours.HasValue
                ? createdAtUtc.AddHours(resolutionHours.Value)
                : null;
        }
    }
}
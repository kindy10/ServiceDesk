using ServiceDesk.Core.Common;
using ServiceDesk.Core.Entities;
using ServiceDesk.Core.Enums;

namespace ServiceDesk.Core.Interfaces
{

    /// <summary>
    /// Input payload for creating a new support ticket.
    /// </summary>
    public record CreateTicketRequest(
        string Title,
        string Description,
        int CategoryId,
        TicketPriority Priority,
        string CreatedById);

    /// <summary>
    /// Input payload for updating an existing ticket's management fields.
    /// Includes RowVersion for EF Core optimistic concurrency verification.
    /// </summary>
    public record UpdateTicketRequest(
        int TicketId,
        TicketStatus Status,
        TicketPriority Priority,
        int CategoryId,
        string? AssignedToId,
        byte[] RowVersion);

    /// <summary>
    /// Core business service handling ticket creation, assignment, status transitions, and comments.
    /// </summary>
    public interface ITicketService
    {
        Task<ServiceResult<Ticket>> CreateTicketAsync(
            CreateTicketRequest request,
            CancellationToken cancellationToken = default);

        Task<ServiceResult> AssignToAgentAsync(
            int ticketId,
            string agentId,
            byte[]? rowVersion = null,
            CancellationToken cancellationToken = default);

        Task<ServiceResult> UpdateTicketAsync(
            UpdateTicketRequest request,
            CancellationToken cancellationToken = default);

        Task<ServiceResult<TicketComment>> AddCommentAsync(
            int ticketId,
            string authorId,
            string body,
            bool isInternalNote,
            bool canPostInternalNote,
            CancellationToken cancellationToken = default);
    }
}
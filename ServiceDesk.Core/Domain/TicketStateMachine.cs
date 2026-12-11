using ServiceDesk.Core.Enums;

namespace ServiceDesk.Core.Domain
{

    /// <summary>
    /// Enforces valid lifecycle transitions for IT support tickets so tickets
    /// cannot jump directly to invalid states (e.g., New -> Closed).
    /// </summary>
    public static class TicketStateMachine
    {
        private static readonly Dictionary<TicketStatus, TicketStatus[]> AllowedTransitions = new()
        {
            [TicketStatus.New] = [TicketStatus.Assigned, TicketStatus.InProgress],
            [TicketStatus.Assigned] = [TicketStatus.InProgress, TicketStatus.PendingUser, TicketStatus.Resolved],
            [TicketStatus.InProgress] = [TicketStatus.Assigned, TicketStatus.PendingUser, TicketStatus.Resolved],
            [TicketStatus.PendingUser] = [TicketStatus.InProgress, TicketStatus.Resolved],
            [TicketStatus.Resolved] = [TicketStatus.Closed, TicketStatus.InProgress], // Allows reopening if issue persists
            [TicketStatus.Closed] = [] // Terminal archived state
        };

        /// <summary>
        /// Returns true if moving from the current status to the target status is permitted.
        /// Staying in the same status is always allowed (e.g., when only changing Priority or Assignee).
        /// </summary>
        public static bool CanTransition(TicketStatus currentStatus, TicketStatus targetStatus)
        {
            if (currentStatus == targetStatus)
            {
                return true;
            }

            return AllowedTransitions.TryGetValue(currentStatus, out var allowedTargets)
                   && allowedTargets.Contains(targetStatus);
        }

        /// <summary>
        /// Returns the list of statuses a ticket can legally move to from its current status
        /// (including the current status itself, useful for populating UI dropdowns).
        /// </summary>
        public static IReadOnlyList<TicketStatus> GetSelectableStatuses(TicketStatus currentStatus)
        {
            var list = new List<TicketStatus> { currentStatus };

            if (AllowedTransitions.TryGetValue(currentStatus, out var allowedTargets))
            {
                list.AddRange(allowedTargets);
            }

            return list;
        }
    }
}
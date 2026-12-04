using ServiceDesk.Core.Enums;

namespace ServiceDesk.Core.Entities;

/// <summary>
/// Defines Service Level Agreement (SLA) response and resolution targets
/// for a specific ticket priority level.
/// </summary>
public class SlaPolicy
{
    public int Id { get; set; }

    // Each priority level maps to exactly one SLA policy (enforced via unique index)
    public TicketPriority Priority { get; set; }

    /// <summary>Target hours within which an agent must first respond.</summary>
    public int FirstResponseHours { get; set; }

    /// <summary>Target hours within which the ticket must be resolved.</summary>
    public int ResolutionHours { get; set; }
}
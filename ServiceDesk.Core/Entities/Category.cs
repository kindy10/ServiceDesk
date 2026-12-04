namespace ServiceDesk.Core.Entities;

/// <summary>
/// Groups tickets by IT domain (e.g., Hardware, Network, Software Access)
/// for routing and analytics reporting.
/// </summary>
public class Category
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }

    // Soft-disable flag so admins can retire categories without breaking historical tickets
    public bool IsActive { get; set; } = true;

    public ICollection<Ticket> Tickets { get; set; } = [];
}
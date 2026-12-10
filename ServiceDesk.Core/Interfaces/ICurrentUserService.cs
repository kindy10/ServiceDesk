namespace ServiceDesk.Core.Interfaces
{
    /// <summary>
    /// Gives lower layers the ID of the user making the current request,
    /// without ServiceDesk.Core depending on ASP.NET Core or Identity.
    /// The Web layer provides the implementation.
    /// </summary>
    public interface ICurrentUserService
    {
        /// <summary>
        /// The signed-in user's Identity ID, or null when there is no signed-in user
        /// (for example, background jobs or seeding).
        /// </summary>
        string? UserId { get; }
    }
}

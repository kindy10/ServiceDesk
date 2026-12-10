using System.Security.Claims;
using ServiceDesk.Core.Interfaces;

namespace ServiceDesk.Web.Services
{
    /// <summary>
    /// Reads the signed-in user's ID from the current web request,
    /// so lower layers (like the audit interceptor) know who made a change.
    /// </summary>
    public class CurrentUserService : ICurrentUserService
    {
        // Gives access to the current HTTP request, if there is one.
        private readonly IHttpContextAccessor _httpContextAccessor;

        /// <summary>
        /// Creates the service with access to the current HTTP request.
        /// </summary>
        public CurrentUserService(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        /// <summary>
        /// The signed-in user's Identity ID, or null when there is no request
        /// or no signed-in user (for example, during seeding or background jobs).
        /// </summary>
        public string? UserId =>
            _httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier);
    }
}

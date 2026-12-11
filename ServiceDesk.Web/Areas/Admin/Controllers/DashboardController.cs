using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ServiceDesk.Core.Constants;
using ServiceDesk.Infrastructure.Data;
using ServiceDesk.Web.Areas.Admin.Models;
namespace ServiceDesk.Web.Areas.Admin.Controllers
{
    /// <summary>
    /// Entry point for the Admin Area (/Admin/Dashboard).
    /// Strictly locked down to users in the Admin role via AppPolicies.AdminOnly.
    /// </summary>
    [Area("Admin")]
    [Authorize(Policy = AppPolicies.AdminOnly)]
    public class DashboardController(AppDbContext context) : Controller
    {
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            // Query live configuration counts from SQL Server without change tracking
            var model = new AdminDashboardViewModel
            {
                TotalUsers = await context.Users.AsNoTracking().CountAsync(),
                ActiveUsers = await context.Users.AsNoTracking().CountAsync(u => u.IsActive),
                TotalCategories = await context.Categories.AsNoTracking().CountAsync(),
                ActiveCategories = await context.Categories.AsNoTracking().CountAsync(c => c.IsActive),
                SlaPolicyCount = await context.SlaPolicies.AsNoTracking().CountAsync(),
                TotalTickets = await context.Tickets.AsNoTracking().CountAsync()
            };

            return View(model);
        }
    }
}

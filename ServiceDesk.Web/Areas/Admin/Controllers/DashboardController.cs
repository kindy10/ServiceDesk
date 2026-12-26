using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ServiceDesk.Core.Constants;
using ServiceDesk.Core.Interfaces;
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
    public class DashboardController(
        AppDbContext context,
        IAnalyticsService analyticsService) : Controller
    {
        [HttpGet]
        public async Task<IActionResult> Index()
        {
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

        // Returns live SQL Server aggregation datasets as JSON for Chart.js on /Admin/Dashboard
        [HttpGet]
        public async Task<IActionResult> GetChartData(CancellationToken cancellationToken)
        {
            var analytics = await analyticsService.GetDashboardAnalyticsAsync(cancellationToken);
            return Json(analytics);
        }
    }
}
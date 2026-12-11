using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ServiceDesk.Infrastructure.Data;
using ServiceDesk.Web.Models;
using ServiceDesk.Web.ViewModels.Home;

namespace ServiceDesk.Web.Controllers
{

    /// <summary>
    /// Serves the public IT Help Center landing page powered by live Categories and SLA Policies.
    /// </summary>
    public class HomeController(AppDbContext context) : Controller
    {
        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> Index()
        {
            // Load active categories and SLA rules from SQL Server without tracking overhead
            var activeCategories = await context.Categories
                .AsNoTracking()
                .Where(c => c.IsActive)
                .OrderBy(c => c.Name)
                .Select(c => new CategoryItemViewModel
                {
                    Name = c.Name,
                    Description = c.Description ?? "General IT support requests."
                })
                .ToListAsync();

            var slaPolicies = await context.SlaPolicies
                .AsNoTracking()
                .OrderByDescending(s => s.Priority) // Critical first down to Low
                .Select(s => new SlaPolicyItemViewModel
                {
                    Priority = s.Priority,
                    PriorityName = s.Priority.ToString(),
                    FirstResponseHours = s.FirstResponseHours,
                    ResolutionHours = s.ResolutionHours
                })
                .ToListAsync();

            var model = new HelpCenterViewModel
            {
                ActiveCategories = activeCategories,
                SlaPolicies = slaPolicies
            };

            return View(model);
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
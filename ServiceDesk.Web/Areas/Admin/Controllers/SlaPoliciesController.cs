using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ServiceDesk.Core.Constants;
using ServiceDesk.Infrastructure.Data;
using ServiceDesk.Web.Areas.Admin.Models;

namespace ServiceDesk.Web.Areas.Admin.Controllers
{

    /// <summary>
    /// Admin Area controller for inspecting and tuning the four priority-based SLA policies.
    /// Updates immediately reflect on the public Help Center SLA table and newly created tickets.
    /// </summary>
    [Area("Admin")]
    [Authorize(Policy = AppPolicies.AdminOnly)]
    public class SlaPoliciesController(AppDbContext context) : Controller
    {
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var policies = await context.SlaPolicies
                .AsNoTracking()
                .OrderByDescending(s => s.Priority) // Critical first down to Low
                .Select(s => new SlaPolicyListItemViewModel
                {
                    Id = s.Id,
                    Priority = s.Priority,
                    FirstResponseHours = s.FirstResponseHours,
                    ResolutionHours = s.ResolutionHours
                })
                .ToListAsync();

            return View(policies);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var policy = await context.SlaPolicies
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == id);

            if (policy is null)
            {
                return NotFound();
            }

            var model = new SlaPolicyEditViewModel
            {
                Id = policy.Id,
                Priority = policy.Priority,
                FirstResponseHours = policy.FirstResponseHours,
                ResolutionHours = policy.ResolutionHours
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(SlaPolicyEditViewModel model)
        {
            var policy = await context.SlaPolicies.FirstOrDefaultAsync(s => s.Id == model.Id);
            if (policy is null)
            {
                return NotFound();
            }

            // Enforce business rule: resolution window cannot be shorter than first response window
            if (model.ResolutionHours < model.FirstResponseHours)
            {
                ModelState.AddModelError(
                    nameof(model.ResolutionHours),
                    "Resolution target hours must be greater than or equal to first response hours.");
            }

            if (!ModelState.IsValid)
            {
                // Keep Priority authoritative from the database record
                model.Priority = policy.Priority;
                return View(model);
            }

            policy.FirstResponseHours = model.FirstResponseHours;
            policy.ResolutionHours = model.ResolutionHours;

            await context.SaveChangesAsync();

            TempData["Success"] = $"{policy.Priority} SLA targets updated ({policy.FirstResponseHours}h response / {policy.ResolutionHours}h resolution).";
            return RedirectToAction(nameof(Index));
        }
    }
}
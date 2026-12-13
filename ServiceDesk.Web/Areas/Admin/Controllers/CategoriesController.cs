using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ServiceDesk.Core.Constants;
using ServiceDesk.Core.Entities;
using ServiceDesk.Infrastructure.Data;
using ServiceDesk.Web.Areas.Admin.Models;

namespace ServiceDesk.Web.Areas.Admin.Controllers
{

    /// <summary>
    /// Admin Area controller for managing IT support categories.
    /// Uses soft-toggle (IsActive) instead of hard deletion so historical tickets stay intact.
    /// </summary>
    [Area("Admin")]
    [Authorize(Policy = AppPolicies.AdminOnly)]
    public class CategoriesController(AppDbContext context) : Controller
    {
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var categories = await context.Categories
                .AsNoTracking()
                .OrderBy(c => c.Name)
                .Select(c => new CategoryListItemViewModel
                {
                    Id = c.Id,
                    Name = c.Name,
                    Description = c.Description,
                    IsActive = c.IsActive,
                    TicketCount = c.Tickets.Count
                })
                .ToListAsync();

            return View(categories);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new CategoryFormViewModel { IsActive = true });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CategoryFormViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var cleanName = model.Name.Trim();
            var cleanDescription = string.IsNullOrWhiteSpace(model.Description)
                ? null
                : model.Description.Trim();

            // Check for duplicate names before hitting the unique index in SQL Server
            var duplicateExists = await context.Categories
                .AsNoTracking()
                .AnyAsync(c => c.Name.ToLower() == cleanName.ToLower());

            if (duplicateExists)
            {
                ModelState.AddModelError(nameof(model.Name), "A category with this name already exists.");
                return View(model);
            }

            var category = new Category
            {
                Name = cleanName,
                Description = cleanDescription,
                IsActive = model.IsActive
            };

            context.Categories.Add(category);
            await context.SaveChangesAsync();

            TempData["Success"] = $"Category '{category.Name}' created successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var category = await context.Categories
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == id);

            if (category is null)
            {
                return NotFound();
            }

            var model = new CategoryFormViewModel
            {
                Id = category.Id,
                Name = category.Name,
                Description = category.Description,
                IsActive = category.IsActive
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(CategoryFormViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var category = await context.Categories.FirstOrDefaultAsync(c => c.Id == model.Id);
            if (category is null)
            {
                return NotFound();
            }

            var cleanName = model.Name.Trim();
            var cleanDescription = string.IsNullOrWhiteSpace(model.Description)
                ? null
                : model.Description.Trim();

            var duplicateExists = await context.Categories
                .AsNoTracking()
                .AnyAsync(c => c.Id != model.Id && c.Name.ToLower() == cleanName.ToLower());

            if (duplicateExists)
            {
                ModelState.AddModelError(nameof(model.Name), "Another category already uses this name.");
                return View(model);
            }

            category.Name = cleanName;
            category.Description = cleanDescription;
            category.IsActive = model.IsActive;

            await context.SaveChangesAsync();

            TempData["Success"] = $"Category '{category.Name}' updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        // Soft-toggle active status instead of deleting records referenced by tickets
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleActive(int id)
        {
            var category = await context.Categories.FirstOrDefaultAsync(c => c.Id == id);
            if (category is null)
            {
                return NotFound();
            }

            category.IsActive = !category.IsActive;
            await context.SaveChangesAsync();

            var stateLabel = category.IsActive ? "activated" : "deactivated";
            TempData["Success"] = $"Category '{category.Name}' was {stateLabel}.";

            return RedirectToAction(nameof(Index));
        }
    }
}
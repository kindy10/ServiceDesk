using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using ServiceDesk.Core.Constants;
using ServiceDesk.Infrastructure.Identity;
using ServiceDesk.Web.Areas.Admin.Models;

namespace ServiceDesk.Web.Areas.Admin.Controllers
{

    /// <summary>
    /// Admin Area controller for managing user accounts, departments, role assignments,
    /// and soft-deactivation with built-in self-lockout protection.
    /// </summary>
    [Area("Admin")]
    [Authorize(Policy = AppPolicies.AdminOnly)]
    public class UsersController(UserManager<ApplicationUser> userManager) : Controller
    {
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var currentAdminId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var users = await userManager.Users
                .AsNoTracking()
                .OrderBy(u => u.FullName)
                .ToListAsync();

            var model = new List<UserListItemViewModel>(users.Count);

            foreach (var user in users)
            {
                var roles = await userManager.GetRolesAsync(user);

                model.Add(new UserListItemViewModel
                {
                    Id = user.Id,
                    FullName = user.FullName,
                    Email = user.Email ?? user.UserName ?? string.Empty,
                    Department = user.Department,
                    Role = roles.FirstOrDefault() ?? "Unassigned",
                    IsActive = user.IsActive,
                    IsCurrentUser = user.Id == currentAdminId
                });
            }

            return View(model);
        }

        // Displays the Create New User form inside Areas/Admin
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var model = new CreateUserViewModel
            {
                SelectedRole = AppRoles.Employee,
                IsActive = true,
                AvailableRoles = BuildRoleSelectList(),
                AvailableDepartments = await BuildDepartmentSelectListAsync()
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateUserViewModel model)
        {
            var availableDepartments = await BuildDepartmentSelectListAsync();

            // Guard against forged role or department values
            if (!AppRoles.All.Contains(model.SelectedRole))
            {
                ModelState.AddModelError(nameof(model.SelectedRole), "Please select a valid role.");
            }

            var cleanDepartment = model.Department.Trim();
            if (!availableDepartments.Any(d => d.Value == cleanDepartment))
            {
                ModelState.AddModelError(nameof(model.Department), "Please select a valid department from the list.");
            }

            var cleanEmail = model.Email.Trim();

            if (!string.IsNullOrWhiteSpace(cleanEmail))
            {
                var existingUser = await userManager.FindByEmailAsync(cleanEmail);
                if (existingUser is not null)
                {
                    ModelState.AddModelError(nameof(model.Email), "An account with this email address already exists.");
                }
            }

            if (!ModelState.IsValid)
            {
                model.AvailableRoles = BuildRoleSelectList();
                model.AvailableDepartments = availableDepartments;
                return View(model);
            }

            var newUser = new ApplicationUser
            {
                UserName = cleanEmail,
                Email = cleanEmail,
                EmailConfirmed = true,
                FullName = model.FullName.Trim(),
                Department = cleanDepartment,
                IsActive = model.IsActive
            };

            var createResult = await userManager.CreateAsync(newUser, model.Password);
            if (!createResult.Succeeded)
            {
                foreach (var error in createResult.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }

                model.AvailableRoles = BuildRoleSelectList();
                model.AvailableDepartments = availableDepartments;
                return View(model);
            }

            var roleResult = await userManager.AddToRoleAsync(newUser, model.SelectedRole);
            if (!roleResult.Succeeded)
            {
                await userManager.DeleteAsync(newUser);
                foreach (var error in roleResult.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }

                model.AvailableRoles = BuildRoleSelectList();
                model.AvailableDepartments = availableDepartments;
                return View(model);
            }

            TempData["Success"] = $"User '{newUser.FullName}' created with role {model.SelectedRole}.";
            return RedirectToAction(nameof(Index));
        }


        // Displays the Edit User form with current profile, role, and SQL-backed department list
        [HttpGet]
        public async Task<IActionResult> Edit(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return NotFound();
            }

            var user = await userManager.FindByIdAsync(id);
            if (user is null)
            {
                return NotFound();
            }

            var currentAdminId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var roles = await userManager.GetRolesAsync(user);

            var model = new EditUserViewModel
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email ?? user.UserName ?? string.Empty,
                Department = user.Department,
                SelectedRole = roles.FirstOrDefault() ?? AppRoles.Employee,
                IsActive = user.IsActive,
                IsCurrentUser = user.Id == currentAdminId,
                AvailableRoles = BuildRoleSelectList(),
                AvailableDepartments = await BuildDepartmentSelectListAsync()
            };

            return View(model);
        }

        // Validates and updates user profile, department, role assignment, and active status
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(EditUserViewModel model)
        {
            var user = await userManager.FindByIdAsync(model.Id);
            if (user is null)
            {
                return NotFound();
            }

            var currentAdminId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var isCurrentUser = user.Id == currentAdminId;
            var availableDepartments = await BuildDepartmentSelectListAsync();

            // Validate that the submitted role is one of our defined application roles
            if (!AppRoles.All.Contains(model.SelectedRole))
            {
                ModelState.AddModelError(nameof(model.SelectedRole), "Please select a valid role.");
            }

            // Validate that the submitted department exists in the database dropdown list
            var cleanDepartment = model.Department.Trim();
            if (!availableDepartments.Any(d => d.Value == cleanDepartment))
            {
                ModelState.AddModelError(nameof(model.Department), "Please select a valid department from the list.");
            }

            // Self-lockout guard: prevent an admin from deactivating or demoting their own account
            if (isCurrentUser && (!model.IsActive || model.SelectedRole != AppRoles.Admin))
            {
                ModelState.AddModelError(
                    string.Empty,
                    "You cannot deactivate your own admin account or remove your own Admin role.");
            }

            if (!ModelState.IsValid)
            {
                model.Email = user.Email ?? user.UserName ?? string.Empty;
                model.IsCurrentUser = isCurrentUser;
                model.AvailableRoles = BuildRoleSelectList();
                model.AvailableDepartments = availableDepartments;
                return View(model);
            }

            user.FullName = model.FullName.Trim();
            user.Department = cleanDepartment;
            user.IsActive = model.IsActive;

            var updateResult = await userManager.UpdateAsync(user);
            if (!updateResult.Succeeded)
            {
                foreach (var error in updateResult.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }

                model.Email = user.Email ?? user.UserName ?? string.Empty;
                model.IsCurrentUser = isCurrentUser;
                model.AvailableRoles = BuildRoleSelectList();
                model.AvailableDepartments = availableDepartments;
                return View(model);
            }

            // Sync role assignment if the user's role changed
            var existingRoles = await userManager.GetRolesAsync(user);
            var roleChanged = existingRoles.Count != 1 || existingRoles[0] != model.SelectedRole;

            if (roleChanged)
            {
                if (existingRoles.Count > 0)
                {
                    await userManager.RemoveFromRolesAsync(user, existingRoles);
                }

                await userManager.AddToRoleAsync(user, model.SelectedRole);
            }

            TempData["Success"] = $"User '{user.FullName}' updated ({model.SelectedRole}).";
            return RedirectToAction(nameof(Index));
        }


        // Soft-toggle user active status while protecting the signed-in admin from locking themselves out
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleActive(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return NotFound();
            }

            var currentAdminId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (id == currentAdminId)
            {
                TempData["Error"] = "You cannot deactivate your own admin account.";
                return RedirectToAction(nameof(Index));
            }

            var user = await userManager.FindByIdAsync(id);
            if (user is null)
            {
                return NotFound();
            }

            user.IsActive = !user.IsActive;
            await userManager.UpdateAsync(user);

            var stateLabel = user.IsActive ? "activated" : "deactivated";
            TempData["Success"] = $"User '{user.FullName}' was {stateLabel}.";

            return RedirectToAction(nameof(Index));
        }

        private static List<SelectListItem> BuildRoleSelectList() =>
            AppRoles.All
                .Select(role => new SelectListItem { Value = role, Text = role })
                .ToList();

        // Queries distinct department names directly from AspNetUsers in SQL Server
        private async Task<List<SelectListItem>> BuildDepartmentSelectListAsync()
        {
            var departments = await userManager.Users
                .AsNoTracking()
                .Where(u => !string.IsNullOrWhiteSpace(u.Department))
                .Select(u => u.Department.Trim())
                .Distinct()
                .OrderBy(d => d)
                .ToListAsync();

            return departments
                .Select(d => new SelectListItem { Value = d, Text = d })
                .ToList();
        }


    }
}
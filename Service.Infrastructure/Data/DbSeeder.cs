using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ServiceDesk.Core.Constants;
using ServiceDesk.Core.Entities;
using ServiceDesk.Core.Enums;
using ServiceDesk.Infrastructure.Identity;

namespace ServiceDesk.Infrastructure.Data { 

/// <summary>
/// Populates the database with starter roles, demo users, categories, SLA rules,
/// and sample tickets when the app starts in development mode.
/// </summary>
    public static class DbSeeder
    {
        // Shared password for local demo accounts (meets Identity rules: upper, lower, digit, symbol)
        public const string DemoPassword = "Demo123!";

        /// <summary>
        /// Runs all seeding steps in order. Safe to call on every startup because each step
        /// checks if data already exists before adding anything.
        /// </summary>
        public static async Task SeedAsync(IServiceProvider serviceProvider)
        {
            using var scope = serviceProvider.CreateScope();

            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

            // Make sure any pending migrations are applied before inserting starter data
            await context.Database.MigrateAsync();

            await SeedRolesAsync(roleManager);
            var users = await SeedUsersAsync(userManager);
            var categories = await SeedCategoriesAsync(context);
            var slaPolicies = await SeedSlaPoliciesAsync(context);
            await SeedSampleTicketsAsync(context, users, categories, slaPolicies);
        }

        private static async Task SeedRolesAsync(RoleManager<IdentityRole> roleManager)
        {
            foreach (var roleName in AppRoles.All)
            {
                if (!await roleManager.RoleExistsAsync(roleName))
                {
                    await roleManager.CreateAsync(new IdentityRole(roleName));
                }
            }
        }

        private static async Task<Dictionary<string, ApplicationUser>> SeedUsersAsync(
            UserManager<ApplicationUser> userManager)
        {
            // Primary 3 demo accounts (used by one-click Demo Login in Phase 3) plus 2 extra teammates
            var demoAccounts = new (string Key, string Email, string FullName, string Department, string Role)[]
            {
                ("admin", "admin@servicedesk.local", "Mamadou Kindy", "IT Administration", AppRoles.Admin),
                ("agent1", "agent@servicedesk.local", "Oguzhan Demircan", "IT Support", AppRoles.Agent),
                ("agent2", "agent2@servicedesk.local", "Nasser  Nasser", "Network Operations", AppRoles.Agent),
                ("emp1", "employee@servicedesk.local", "Marc Aurel", "Finance", AppRoles.Employee),
                ("emp2", "employee2@servicedesk.local", "Habib Yussuf", "Human Resources", AppRoles.Employee)
            };

            var seededUsers = new Dictionary<string, ApplicationUser>();

            foreach (var account in demoAccounts)
            {
                var existingUser = await userManager.FindByEmailAsync(account.Email);

                if (existingUser is null)
                {
                    existingUser = new ApplicationUser
                    {
                        UserName = account.Email,
                        Email = account.Email,
                        EmailConfirmed = true,
                        FullName = account.FullName,
                        Department = account.Department,
                        IsActive = true
                    };

                    var createResult = await userManager.CreateAsync(existingUser, DemoPassword);

                    if (!createResult.Succeeded)
                    {
                        var errors = string.Join(", ", createResult.Errors.Select(e => e.Description));
                        throw new InvalidOperationException($"Could not seed user {account.Email}: {errors}");
                    }
                }

                if (!await userManager.IsInRoleAsync(existingUser, account.Role))
                {
                    await userManager.AddToRoleAsync(existingUser, account.Role);
                }

                seededUsers[account.Key] = existingUser;
            }

            return seededUsers;
        }

        private static async Task<Dictionary<string, Category>> SeedCategoriesAsync(AppDbContext context)
        {
            if (!await context.Categories.AnyAsync())
            {
                var starterCategories = new List<Category>
                {
                    new() { Name = "Network", Description = "VPN, Wi-Fi, firewall, and office internet issues.", IsActive = true },
                    new() { Name = "Hardware", Description = "Laptops, monitors, keyboards, printers, and docking stations.", IsActive = true },
                    new() { Name = "Software & Access", Description = "App installs, license requests, password resets, and permissions.", IsActive = true },
                    new() { Name = "Infrastructure", Description = "Servers, databases, backups, and cloud performance issues.", IsActive = true },
                    new() { Name = "IT Operations", Description = "New hire onboarding, account setup, and general IT requests.", IsActive = true }
                };

                context.Categories.AddRange(starterCategories);
                await context.SaveChangesAsync();
            }

            return await context.Categories.ToDictionaryAsync(c => c.Name);
        }

        private static async Task<Dictionary<TicketPriority, SlaPolicy>> SeedSlaPoliciesAsync(AppDbContext context)
        {
            if (!await context.SlaPolicies.AnyAsync())
            {
                // Target response and resolution times (in hours) for each priority level
                var starterPolicies = new List<SlaPolicy>
                {
                    new() { Priority = TicketPriority.Critical, FirstResponseHours = 1, ResolutionHours = 4 },
                    new() { Priority = TicketPriority.High, FirstResponseHours = 2, ResolutionHours = 8 },
                    new() { Priority = TicketPriority.Medium, FirstResponseHours = 4, ResolutionHours = 24 },
                    new() { Priority = TicketPriority.Low, FirstResponseHours = 8, ResolutionHours = 72 }
                };

                context.SlaPolicies.AddRange(starterPolicies);
                await context.SaveChangesAsync();
            }

            return await context.SlaPolicies.ToDictionaryAsync(s => s.Priority);
        }

        private static async Task SeedSampleTicketsAsync(
            AppDbContext context,
            Dictionary<string, ApplicationUser> users,
            Dictionary<string, Category> categories,
            Dictionary<TicketPriority, SlaPolicy> slaPolicies)
        {
            // Only seed tickets if the table is completely empty
            if (await context.Tickets.AnyAsync())
            {
                return;
            }

            var now = DateTime.UtcNow;
            var adminId = users["admin"].Id;
            var agent1Id = users["agent1"].Id;
            var agent2Id = users["agent2"].Id;
            var emp1Id = users["emp1"].Id;
            var emp2Id = users["emp2"].Id;

            // Small local helper to build consistent tickets with automatic SLA due dates
            Ticket BuildTicket(
                int number,
                string title,
                string description,
                string categoryName,
                TicketPriority priority,
                TicketStatus status,
                string createdById,
                string? assignedToId,
                double createdHoursAgo,
                double? resolvedHoursAgo = null,
                double? closedHoursAgo = null)
            {
                var createdAt = now.AddHours(-createdHoursAgo);
                var slaDueAt = createdAt.AddHours(slaPolicies[priority].ResolutionHours);
                var resolvedAt = resolvedHoursAgo.HasValue ? now.AddHours(-resolvedHoursAgo.Value) : (DateTime?)null;
                var closedAt = closedHoursAgo.HasValue ? now.AddHours(-closedHoursAgo.Value) : (DateTime?)null;

                // A ticket is breached if it finished after SLA due time, or is still open past SLA due time
                var checkTime = resolvedAt ?? now;
                var isBreached = checkTime > slaDueAt;

                return new Ticket
                {
                    TicketNumber = $"INC-2026-{number:D4}",
                    Title = title,
                    Description = description,
                    CategoryId = categories[categoryName].Id,
                    Priority = priority,
                    Status = status,
                    CreatedById = createdById,
                    AssignedToId = assignedToId,
                    CreatedAt = createdAt,
                    UpdatedAt = resolvedAt ?? (assignedToId is not null ? createdAt.AddMinutes(30) : null),
                    ResolvedAt = resolvedAt,
                    ClosedAt = closedAt,
                    SlaDueAt = slaDueAt,
                    IsSlaBreached = isBreached
                };
            }

            var tickets = new List<Ticket>
            {
                // 1. Critical & SLA At Risk (matches our UI mockup)
                BuildTicket(1, "VPN Access Issue",
                    "Unable to connect to the corporate VPN from home network. Receiving a 'Connection Timeout' error after entering MFA credentials.",
                    "Network", TicketPriority.Critical, TicketStatus.InProgress, emp1Id, agent1Id, createdHoursAgo: 3.7),

                // 2. Critical & Already Breached SLA
                BuildTicket(2, "Payroll Database Connection Failure",
                    "Finance team cannot generate monthly payroll reports because the internal reporting portal throws a SQL timeout error.",
                    "Infrastructure", TicketPriority.Critical, TicketStatus.InProgress, emp1Id, agent2Id, createdHoursAgo: 5.5),

                // 3. Critical & Unassigned (New)
                BuildTicket(3, "Main Office Wi-Fi Outage on Floor 3",
                    "All laptops on the 3rd floor lost Wi-Fi connectivity 20 minutes ago. Wired ethernet ports are still working.",
                    "Network", TicketPriority.Critical, TicketStatus.New, emp2Id, null, createdHoursAgo: 0.4),

                // 4. High & In Progress
                BuildTicket(4, "Server Slowdown on ERP Portal",
                    "Page loads on the ERP dashboard are taking over 25 seconds since this morning's backup job.",
                    "Infrastructure", TicketPriority.High, TicketStatus.InProgress, emp1Id, agent1Id, createdHoursAgo: 5.8),

                // 5. High & Unassigned
                BuildTicket(5, "Shared Accounting Drive Access Denied",
                    "Getting 'Access Denied' when trying to open Q4 budget spreadsheets on the shared Finance folder.",
                    "Software & Access", TicketPriority.High, TicketStatus.New, emp1Id, null, createdHoursAgo: 1.5),

                // 6. High & Assigned
                BuildTicket(6, "Laptop Battery Swelling & Overheating",
                    "Work laptop gets unusually hot during video calls and the trackpad is slightly raised.",
                    "Hardware", TicketPriority.High, TicketStatus.Assigned, emp2Id, agent2Id, createdHoursAgo: 3.0),

                // 7. Medium & Pending User
                BuildTicket(7, "New Hire Onboarding Equipment & Accounts",
                    "Need email account, Slack access, and a standard developer laptop ready for our new HR coordinator starting Monday.",
                    "IT Operations", TicketPriority.Medium, TicketStatus.PendingUser, emp2Id, agent1Id, createdHoursAgo: 14.0),

                // 8. Medium & Unassigned
                BuildTicket(8, "Request Microsoft Visio License",
                    "Need a Visio license installed on my workstation to update department workflow diagrams.",
                    "Software & Access", TicketPriority.Medium, TicketStatus.New, emp1Id, null, createdHoursAgo: 4.0),

                // 9. Medium & Assigned
                BuildTicket(9, "Conference Room B Projector No Signal",
                    "HDMI cable in Conference Room B shows 'No Signal' when plugged into both Windows and Mac laptops.",
                    "Hardware", TicketPriority.Medium, TicketStatus.Assigned, emp2Id, agent1Id, createdHoursAgo: 6.5),

                // 10. Low & Unassigned
                BuildTicket(10, "Ergonomic Wireless Mouse Replacement",
                    "Scroll wheel on my current office mouse skips lines. Requesting a standard replacement.",
                    "Hardware", TicketPriority.Low, TicketStatus.New, emp1Id, null, createdHoursAgo: 10.0),

                // 11. Medium & Resolved (today)
                BuildTicket(11, "Outlook Calendar Sync Stopped Updating",
                    "New meeting invites appear on webmail but do not sync to the desktop Outlook client.",
                    "Software & Access", TicketPriority.Medium, TicketStatus.Resolved, emp1Id, agent1Id, createdHoursAgo: 20.0, resolvedHoursAgo: 2.0),

                // 12. High & Resolved (yesterday)
                BuildTicket(12, "SSL Certificate Warning on Intranet Portal",
                    "Browsers show an expired certificate warning when visiting the internal HR portal.",
                    "Infrastructure", TicketPriority.High, TicketStatus.Resolved, emp2Id, agent2Id, createdHoursAgo: 30.0, resolvedHoursAgo: 24.0),

                // 13. Low & Resolved (2 days ago)
                BuildTicket(13, "Add Floor 2 Printer to Workstation",
                    "Need drivers and network access configured for the color laser printer on Floor 2.",
                    "Hardware", TicketPriority.Low, TicketStatus.Resolved, emp2Id, agent1Id, createdHoursAgo: 60.0, resolvedHoursAgo: 48.0),

                // 14. Medium & Closed (3 days ago)
                BuildTicket(14, "MFA App Reset After New Phone",
                    "Switched to a new phone and need my authenticator app reset so I can sign into Microsoft 365.",
                    "Software & Access", TicketPriority.Medium, TicketStatus.Closed, emp1Id, agent2Id, createdHoursAgo: 80.0, resolvedHoursAgo: 74.0, closedHoursAgo: 72.0),

                // 15. Low & Closed (5 days ago)
                BuildTicket(15, "Update Email Signature Template",
                    "Requesting the updated company logo and footer formatting for my corporate email signature.",
                    "IT Operations", TicketPriority.Low, TicketStatus.Closed, emp2Id, agent1Id, createdHoursAgo: 130.0, resolvedHoursAgo: 122.0, closedHoursAgo: 120.0)
            };

            // Add public comments, an agent-only internal note, and sample audit history to Ticket #1
            var vpnTicket = tickets[0];
            vpnTicket.Comments.Add(new TicketComment
            {
                AuthorId = emp1Id,
                Body = "I tried restarting my router and reinstalling the VPN client, but I still get the same timeout error. Need this fixed before my afternoon call.",
                IsInternalNote = false,
                CreatedAt = now.AddHours(-2.0)
            });
            vpnTicket.Comments.Add(new TicketComment
            {
                AuthorId = agent1Id,
                Body = "Checked the VPN gateway logs. Looks like an IP address conflict on the remote subnet for this user's range—inspecting routing tables now.",
                IsInternalNote = true, // Hidden from Employee role
                CreatedAt = now.AddHours(-1.0)
            });
            vpnTicket.History.Add(new TicketHistory
            {
                ChangedById = adminId,
                FieldName = nameof(Ticket.AssignedToId),
                OldValue = null,
                NewValue = agent1Id,
                ChangedAt = now.AddHours(-3.2)
            });
            vpnTicket.History.Add(new TicketHistory
            {
                ChangedById = agent1Id,
                FieldName = nameof(Ticket.Status),
                OldValue = TicketStatus.Assigned.ToString(),
                NewValue = TicketStatus.InProgress.ToString(),
                ChangedAt = now.AddHours(-2.5)
            });

            // Add a clarifying comment on Ticket #7 (PendingUser)
            tickets[6].Comments.Add(new TicketComment
            {
                AuthorId = agent1Id,
                Body = "Hi Habib, could you confirm whether the new hire needs a Windows laptop or a MacBook before we finish provisioning?",
                IsInternalNote = false,
                CreatedAt = now.AddHours(-6.0)
            });

            // Add a resolution comment on Ticket #11 (Resolved)
            tickets[10].Comments.Add(new TicketComment
            {
                AuthorId = agent1Id,
                Body = "Cleared the corrupted local OST cache and re-synced your Outlook profile. Please let us know if all meetings look up to date.",
                IsInternalNote = false,
                CreatedAt = now.AddHours(-2.0)
            });

            context.Tickets.AddRange(tickets);
            await context.SaveChangesAsync();
        }
    }
}
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ServiceDesk.Core.Entities;
using ServiceDesk.Infrastructure.Data;
using ServiceDesk.Web.ViewModels.Tickets;

namespace ServiceDesk.Web.ViewComponents
{

    /// <summary>
    /// Reusable ViewComponent that renders a ticket's immutable TicketHistory audit log
    /// in reverse chronological order with readable user and category names.
    /// </summary>
    public class TicketTimelineViewComponent(AppDbContext context) : ViewComponent
    {
        public async Task<IViewComponentResult> InvokeAsync(int ticketId)
        {
            var entries = await context.TicketHistories
                .AsNoTracking()
                .Where(h => h.TicketId == ticketId)
                .OrderByDescending(h => h.ChangedAt)
                .ToListAsync();

            if (entries.Count == 0)
            {
                return View(new List<TicketTimelineItemViewModel>());
            }

            // Gather all user IDs referenced as either the actor (ChangedById) or an AssignedToId change
            var userIds = entries
                .SelectMany(h =>
                {
                    var ids = new List<string?> { h.ChangedById };
                    if (h.FieldName == nameof(Ticket.AssignedToId))
                    {
                        ids.Add(h.OldValue);
                        ids.Add(h.NewValue);
                    }
                    return ids;
                })
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Select(id => id!)
                .Distinct()
                .ToList();

            var userNames = userIds.Count > 0
                ? await context.Users
                    .AsNoTracking()
                    .Where(u => userIds.Contains(u.Id))
                    .ToDictionaryAsync(u => u.Id, u => u.FullName)
                : new Dictionary<string, string>();

            // Gather any category IDs referenced in CategoryId history entries
            var categoryIds = entries
                .Where(h => h.FieldName == nameof(Ticket.CategoryId))
                .SelectMany(h => new[] { h.OldValue, h.NewValue })
                .Select(v => int.TryParse(v, out var id) ? (int?)id : null)
                .Where(id => id.HasValue)
                .Select(id => id!.Value)
                .Distinct()
                .ToList();

            var categoryNames = categoryIds.Count > 0
                ? await context.Categories
                    .AsNoTracking()
                    .Where(c => categoryIds.Contains(c.Id))
                    .ToDictionaryAsync(c => c.Id, c => c.Name)
                : new Dictionary<int, string>();

            var model = entries.Select(h => new TicketTimelineItemViewModel
            {
                FieldDisplayName = FormatFieldName(h.FieldName),
                OldValueDisplay = FormatFieldValue(h.FieldName, h.OldValue, userNames, categoryNames),
                NewValueDisplay = FormatFieldValue(h.FieldName, h.NewValue, userNames, categoryNames),
                ChangedByName = userNames.TryGetValue(h.ChangedById, out var actor) ? actor : "System",
                ChangedAt = h.ChangedAt
            }).ToList();

            return View(model);
        }

        private static string FormatFieldName(string fieldName) => fieldName switch
        {
            nameof(Ticket.AssignedToId) => "Assignee",
            nameof(Ticket.CategoryId) => "Category",
            nameof(Ticket.Status) => "Status",
            nameof(Ticket.Priority) => "Priority",
            _ => fieldName
        };

        private static string FormatFieldValue(
            string fieldName,
            string? rawValue,
            Dictionary<string, string> userNames,
            Dictionary<int, string> categoryNames)
        {
            if (string.IsNullOrWhiteSpace(rawValue))
            {
                return fieldName == nameof(Ticket.AssignedToId) ? "Unassigned" : "None";
            }

            if (fieldName == nameof(Ticket.AssignedToId))
            {
                return userNames.TryGetValue(rawValue, out var name) ? name : rawValue;
            }

            if (fieldName == nameof(Ticket.CategoryId) && int.TryParse(rawValue, out var catId))
            {
                return categoryNames.TryGetValue(catId, out var catName) ? catName : rawValue;
            }

            return rawValue switch
            {
                "InProgress" => "In Progress",
                "PendingUser" => "Pending User",
                _ => rawValue
            };
        }
    }
}
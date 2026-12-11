using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;
using ServiceDesk.Core.Enums;

namespace ServiceDesk.Web.Helpers
{

    /// <summary>
    /// Custom IHtmlHelper extension methods for rendering consistent priority pills
    /// and live SLA countdown indicators across Razor views.
    /// </summary>
    public static class TicketHtmlHelpers
    {
        /// <summary>
        /// Renders a color-coded Bootstrap badge with an icon for a TicketPriority value.
        /// Usage: @Html.PriorityBadge(ticket.Priority)
        /// </summary>
        public static IHtmlContent PriorityBadge(this IHtmlHelper _, TicketPriority priority)
        {
            var (cssClass, iconClass, label) = priority switch
            {
                TicketPriority.Critical => ("bg-danger-subtle text-danger border border-danger-subtle", "bi-fire", "Critical"),
                TicketPriority.High => ("bg-warning-subtle text-warning-emphasis border border-warning-subtle", "bi-arrow-up-circle", "High"),
                TicketPriority.Medium => ("bg-primary-subtle text-primary border border-primary-subtle", "bi-dash-circle", "Medium"),
                _ => ("bg-secondary-subtle text-secondary border border-secondary-subtle", "bi-arrow-down-circle", "Low")
            };

            var span = new TagBuilder("span");
            span.AddCssClass($"badge {cssClass} d-inline-flex align-items-center gap-1 px-2 py-1");

            var icon = new TagBuilder("i");
            icon.AddCssClass($"bi {iconClass}");

            span.InnerHtml.AppendHtml(icon);
            span.InnerHtml.Append(label);

            return span;
        }

        /// <summary>
        /// Renders a human-readable SLA status badge showing remaining time, at-risk warning,
        /// breach alert, or completion status.
        /// Usage: @Html.SlaCountdown(ticket.SlaDueAt, ticket.IsSlaBreached, ticket.Status)
        /// </summary>
        public static IHtmlContent SlaCountdown(
            this IHtmlHelper _,
            DateTime? slaDueAt,
            bool isSlaBreached,
            TicketStatus status)
        {
            var span = new TagBuilder("span");

            if (!slaDueAt.HasValue)
            {
                span.AddCssClass("badge bg-light text-muted border");
                span.InnerHtml.Append("No SLA");
                return span;
            }

            // Completed tickets show whether SLA was met or breached at resolution
            if (status is TicketStatus.Resolved or TicketStatus.Closed)
            {
                span.AddCssClass(isSlaBreached
                    ? "badge bg-danger-subtle text-danger"
                    : "badge bg-success-subtle text-success");
                span.InnerHtml.Append(isSlaBreached ? "Resolved (Breached)" : "SLA Met");
                return span;
            }

            var remaining = slaDueAt.Value - DateTime.UtcNow;

            if (isSlaBreached || remaining <= TimeSpan.Zero)
            {
                var overdue = remaining.Duration();
                var overdueText = overdue.TotalHours >= 1
                    ? $"{(int)overdue.TotalHours}h {overdue.Minutes}m overdue"
                    : $"{Math.Max(1, overdue.Minutes)}m overdue";

                span.AddCssClass("badge bg-danger text-white");
                span.InnerHtml.Append($"Breached ({overdueText})");
                return span;
            }

            // Highlight open tickets with under 2 hours remaining as At Risk
            if (remaining.TotalHours < 2)
            {
                var leftText = remaining.TotalHours >= 1
                    ? $"{(int)remaining.TotalHours}h {remaining.Minutes}m left"
                    : $"{Math.Max(1, remaining.Minutes)}m left";

                span.AddCssClass("badge bg-warning text-dark");
                span.InnerHtml.Append($"At Risk ({leftText})");
                return span;
            }

            var onTrackText = remaining.TotalDays >= 1
                ? $"{(int)remaining.TotalDays}d {remaining.Hours}h left"
                : $"{(int)remaining.TotalHours}h {remaining.Minutes}m left";

            span.AddCssClass("badge bg-success-subtle text-success border border-success-subtle");
            span.InnerHtml.Append(onTrackText);
            return span;
        }
    }
}
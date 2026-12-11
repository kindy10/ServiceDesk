using Microsoft.AspNetCore.Razor.TagHelpers;
using ServiceDesk.Core.Enums;

namespace ServiceDesk.Web.TagHelpers
{

    /// <summary>
    /// Custom Tag Helper that renders a styled Bootstrap status pill for any TicketStatus.
    /// Usage in Razor views: <ticket-status-badge status="@ticket.Status" />
    /// </summary>
    [HtmlTargetElement("ticket-status-badge")]
    public class TicketStatusBadgeTagHelper : TagHelper
    {
        public TicketStatus Status { get; set; }

        public override void Process(TagHelperContext context, TagHelperOutput output)
        {
            var (cssClass, label) = Status switch
            {
                TicketStatus.New => ("bg-info-subtle text-info-emphasis border border-info-subtle", "New"),
                TicketStatus.Assigned => ("bg-primary-subtle text-primary border border-primary-subtle", "Assigned"),
                TicketStatus.InProgress => ("bg-primary text-white", "In Progress"),
                TicketStatus.PendingUser => ("bg-warning-subtle text-warning-emphasis border border-warning-subtle", "Pending User"),
                TicketStatus.Resolved => ("bg-success-subtle text-success border border-success-subtle", "Resolved"),
                TicketStatus.Closed => ("bg-secondary-subtle text-secondary border border-secondary-subtle", "Closed"),
                _ => ("bg-light text-dark border", Status.ToString())
            };

            output.TagName = "span";
            output.TagMode = TagMode.StartTagAndEndTag;
            output.Attributes.SetAttribute("class", $"badge rounded-pill px-2 py-1 {cssClass}");
            output.Content.SetContent(label);
        }
    }
}
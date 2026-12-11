using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ServiceDesk.Core.Enums;
using ServiceDesk.Infrastructure.Data;
using ServiceDesk.Web.ViewModels.Dashboard;

namespace ServiceDesk.Web.ViewComponents;

/// <summary>
/// Reusable ViewComponent that queries SQL Server for live ticket KPI counts
/// (Open, Unassigned, SLA Breached, and Resolved Today).
/// </summary>
public class KpiSummaryViewComponent(AppDbContext context) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        var todayUtc = DateTime.UtcNow.Date;
        var tickets = context.Tickets.AsNoTracking();

        var model = new KpiSummaryViewModel
        {
            OpenTickets = await tickets.CountAsync(t =>
                t.Status != TicketStatus.Resolved && t.Status != TicketStatus.Closed),

            UnassignedTickets = await tickets.CountAsync(t =>
                t.AssignedToId == null &&
                t.Status != TicketStatus.Resolved &&
                t.Status != TicketStatus.Closed),

            SlaBreachedTickets = await tickets.CountAsync(t =>
                t.IsSlaBreached &&
                t.Status != TicketStatus.Resolved &&
                t.Status != TicketStatus.Closed),

            ResolvedToday = await tickets.CountAsync(t =>
                t.ResolvedAt != null && t.ResolvedAt >= todayUtc)
        };

        return View(model);
    }
}
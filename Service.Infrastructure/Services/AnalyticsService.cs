using Microsoft.EntityFrameworkCore;
using ServiceDesk.Core.Enums;
using ServiceDesk.Core.Interfaces;
using ServiceDesk.Infrastructure.Data;

namespace ServiceDesk.Infrastructure.Services { 

    /// <summary>
    /// Runs read-only LINQ aggregation queries against SQL Server to power Chart.js analytics.
    /// </summary>
    public class AnalyticsService(AppDbContext context) : IAnalyticsService
    {
        public async Task<DashboardAnalyticsDto> GetDashboardAnalyticsAsync(
            CancellationToken cancellationToken = default)
        {
            var utcNow = DateTime.UtcNow;
            var atRiskCutoff = utcNow.AddHours(2);
            var trendStartDate = utcNow.Date.AddDays(-6); // Inclusive 7-day window (today + 6 prior days)

            // 1. Open tickets grouped by Priority (Critical -> Low)
            var openPriorityCounts = await context.Tickets
                .AsNoTracking()
                .Where(t => t.Status != TicketStatus.Resolved && t.Status != TicketStatus.Closed)
                .GroupBy(t => t.Priority)
                .Select(g => new { Priority = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Priority, x => x.Count, cancellationToken);

            var openByPriority = new List<ChartMetricItem>
            {
                new("Critical", openPriorityCounts.GetValueOrDefault(TicketPriority.Critical)),
                new("High", openPriorityCounts.GetValueOrDefault(TicketPriority.High)),
                new("Medium", openPriorityCounts.GetValueOrDefault(TicketPriority.Medium)),
                new("Low", openPriorityCounts.GetValueOrDefault(TicketPriority.Low))
            };

            // 2. All tickets grouped by Category (highest volume first)
            var categoryCounts = await context.Tickets
                .AsNoTracking()
                .GroupBy(t => t.Category.Name)
                .Select(g => new { Name = g.Key, Count = g.Count() })
                .OrderByDescending(x => x.Count)
                .ThenBy(x => x.Name)
                .ToListAsync(cancellationToken);

            var ticketsByCategory = categoryCounts
                .Select(c => new ChartMetricItem(c.Name, c.Count))
                .ToList();

            // 3. 7-Day Created vs. Resolved volume trend
            var recentCreatedDates = await context.Tickets
                .AsNoTracking()
                .Where(t => t.CreatedAt >= trendStartDate)
                .Select(t => t.CreatedAt)
                .ToListAsync(cancellationToken);

            var recentResolvedDates = await context.Tickets
                .AsNoTracking()
                .Where(t => t.ResolvedAt != null && t.ResolvedAt >= trendStartDate)
                .Select(t => t.ResolvedAt!.Value)
                .ToListAsync(cancellationToken);

            var createdByDay = recentCreatedDates
                .GroupBy(d => d.Date)
                .ToDictionary(g => g.Key, g => g.Count());

            var resolvedByDay = recentResolvedDates
                .GroupBy(d => d.Date)
                .ToDictionary(g => g.Key, g => g.Count());

            var weeklyTrend = new List<DailyTicketTrendPoint>(7);
            for (var i = 0; i < 7; i++)
            {
                var day = trendStartDate.AddDays(i);
                weeklyTrend.Add(new DailyTicketTrendPoint(
                    day.ToString("MMM dd"),
                    createdByDay.GetValueOrDefault(day),
                    resolvedByDay.GetValueOrDefault(day)));
            }

            // 4. SLA health breakdown across all tickets that have an SLA due date
            var slaRows = await context.Tickets
                .AsNoTracking()
                .Where(t => t.SlaDueAt != null)
                .Select(t => new { t.Status, t.SlaDueAt, t.IsSlaBreached })
                .ToListAsync(cancellationToken);

            var metSlaCount = 0;
            var breachedSlaCount = 0;
            var atRiskOpenCount = 0;
            var onTrackOpenCount = 0;

            foreach (var row in slaRows)
            {
                var isCompleted = row.Status is TicketStatus.Resolved or TicketStatus.Closed;

                if (isCompleted)
                {
                    if (row.IsSlaBreached)
                        breachedSlaCount++;
                    else
                        metSlaCount++;
                }
                else
                {
                    // Treat open tickets past their due time as breached even before a background scan runs
                    if (row.IsSlaBreached || row.SlaDueAt!.Value <= utcNow)
                        breachedSlaCount++;
                    else if (row.SlaDueAt!.Value <= atRiskCutoff)
                        atRiskOpenCount++;
                    else
                        onTrackOpenCount++;
                }
            }

            // Compliance rate = tickets within or meeting SLA divided by total SLA-tracked tickets
            var totalTracked = slaRows.Count;
            var slaComplianceRate = totalTracked == 0
                ? 100.0
                : Math.Round((double)(totalTracked - breachedSlaCount) / totalTracked * 100.0, 1);

            return new DashboardAnalyticsDto(
                SlaComplianceRate: slaComplianceRate,
                MetSlaCount: metSlaCount,
                BreachedSlaCount: breachedSlaCount,
                AtRiskOpenCount: atRiskOpenCount,
                OnTrackOpenCount: onTrackOpenCount,
                OpenByPriority: openByPriority,
                TicketsByCategory: ticketsByCategory,
                WeeklyTrend: weeklyTrend,
                GeneratedAtUtc: utcNow.ToString("HH:mm:ss 'UTC'"));
        }
    }
}
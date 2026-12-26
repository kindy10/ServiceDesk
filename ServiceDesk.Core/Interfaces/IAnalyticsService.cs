namespace ServiceDesk.Core.Interfaces
{

    /// <summary>
    /// Label/count pair used to populate categorical Chart.js datasets (Priority, Category).
    /// </summary>
    public record ChartMetricItem(string Label, int Count);

    /// <summary>
    /// Single UTC day data point for the 7-day Created vs. Resolved line chart.
    /// </summary>
    public record DailyTicketTrendPoint(string DateLabel, int CreatedCount, int ResolvedCount);

    /// <summary>
    /// Complete analytics snapshot returned by IAnalyticsService for the Admin Dashboard.
    /// </summary>
    public record DashboardAnalyticsDto(
        double SlaComplianceRate,
        int MetSlaCount,
        int BreachedSlaCount,
        int AtRiskOpenCount,
        int OnTrackOpenCount,
        List<ChartMetricItem> OpenByPriority,
        List<ChartMetricItem> TicketsByCategory,
        List<DailyTicketTrendPoint> WeeklyTrend,
        string GeneratedAtUtc);

    /// <summary>
    /// Computes aggregated ticket and SLA metrics from the database for dashboard charts.
    /// </summary>
    public interface IAnalyticsService
    {
        Task<DashboardAnalyticsDto> GetDashboardAnalyticsAsync(CancellationToken cancellationToken = default);
    }
}
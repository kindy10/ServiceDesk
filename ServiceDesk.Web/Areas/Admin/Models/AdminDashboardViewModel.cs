namespace ServiceDesk.Web.Areas.Admin.Models{

/// <summary>
/// Holds system configuration summary counts displayed on the Admin Dashboard.
/// Live ticket KPI cards will be rendered alongside this via KpiSummaryViewComponent.
/// </summary>
    public class AdminDashboardViewModel
    {
        public int TotalUsers { get; set; }
        public int ActiveUsers { get; set; }
        public int ActiveCategories { get; set; }
        public int TotalCategories { get; set; }
        public int SlaPolicyCount { get; set; }
        public int TotalTickets { get; set; }
    }
}
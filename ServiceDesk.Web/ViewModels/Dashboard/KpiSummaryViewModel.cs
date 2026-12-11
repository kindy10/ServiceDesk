namespace ServiceDesk.Web.ViewModels.Dashboard
{
    /// <summary>
    /// Holds live ticket summary counts rendered by KpiSummaryViewComponent.
    /// </summary>
    public class KpiSummaryViewModel
    {
        public int OpenTickets { get; set; }
        public int UnassignedTickets { get; set; }
        public int SlaBreachedTickets { get; set; }
        public int ResolvedToday { get; set; }

    }
}

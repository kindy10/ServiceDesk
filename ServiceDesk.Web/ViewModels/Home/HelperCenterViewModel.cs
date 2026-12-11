using System.ComponentModel.DataAnnotations;
using ServiceDesk.Core.Enums;

namespace ServiceDesk.Web.ViewModels.Home
{

    /// <summary>
    /// Data displayed on the public IT Help Center landing page.
    /// Populated live from SQL Server so Admin updates appear immediately.
    /// </summary>
    public class HelpCenterViewModel
    {
        public List<CategoryItemViewModel> ActiveCategories { get; set; } = [];
        public List<SlaPolicyItemViewModel> SlaPolicies { get; set; } = [];
    }

    public class CategoryItemViewModel
    {
        [Display(Name = "Category")]
        public string Name { get; set; } = string.Empty;

        [Display(Name = "Description")]
        public string Description { get; set; } = string.Empty;
    }

    public class SlaPolicyItemViewModel
    {
        public TicketPriority Priority { get; set; }

        [Display(Name = "Priority Level")]
        public string PriorityName { get; set; } = string.Empty;

        [Display(Name = "First Response (Hours)")]
        public int FirstResponseHours { get; set; }

        [Display(Name = "Resolution Target (Hours)")]
        public int ResolutionHours { get; set; }
    }
}
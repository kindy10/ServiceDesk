using System.ComponentModel.DataAnnotations;
using ServiceDesk.Core.Enums;

namespace ServiceDesk.Web.Areas.Admin.Models
{

    /// <summary>
    /// Read-only display item for the Admin SLA Policies table.
    /// </summary>
    public class SlaPolicyListItemViewModel
    {
        public int Id { get; set; }
        public TicketPriority Priority { get; set; }
        public int FirstResponseHours { get; set; }
        public int ResolutionHours { get; set; }
    }

    /// <summary>
    /// Form model for editing response and resolution target hours on an existing SLA policy.
    /// </summary>
    public class SlaPolicyEditViewModel
    {
        public int Id { get; set; }

        // Display-only priority tier; never overwritten from user form input
        public TicketPriority Priority { get; set; }

        [Required(ErrorMessage = "Please enter a first response target.")]
        [Range(1, 168, ErrorMessage = "First response target must be between 1 and 168 hours.")]
        [Display(Name = "First Response Target (Hours)")]
        public int FirstResponseHours { get; set; }

        [Required(ErrorMessage = "Please enter a resolution target.")]
        [Range(1, 720, ErrorMessage = "Resolution target must be between 1 and 720 hours.")]
        [Display(Name = "Resolution Target (Hours)")]
        public int ResolutionHours { get; set; }
    }
}
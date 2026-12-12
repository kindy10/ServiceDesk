using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using ServiceDesk.Core.Enums;

namespace ServiceDesk.Web.ViewModels.Tickets
{

    /// <summary>
    /// Holds the fields submitted by an employee when creating a new support ticket.
    /// Includes both server-side and client-side validation attributes.
    /// </summary>
    public class CreateTicketViewModel
    {
        [Required(ErrorMessage = "Please enter a short summary of the issue.")]
        [StringLength(200, MinimumLength = 5, ErrorMessage = "Title must be between 5 and 200 characters.")]
        [Display(Name = "Issue Title")]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please describe the problem in detail.")]
        [StringLength(4000, MinimumLength = 10, ErrorMessage = "Description must be at least 10 characters.")]
        [Display(Name = "Detailed Description")]
        public string Description { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please select a support category.")]
        [Range(1, int.MaxValue, ErrorMessage = "Please select a valid support category.")]
        [Display(Name = "Support Category")]
        public int CategoryId { get; set; }

        [Required]
        [Display(Name = "Priority Level")]
        public TicketPriority Priority { get; set; } = TicketPriority.Medium;

        // Optional file attachments (validated for count, extension, and 5 MB limit)
        [Display(Name = "Attachments (Optional)")]
        public List<IFormFile>? Attachments { get; set; }

        // Populated by the controller to fill the Category dropdown
        public List<SelectListItem> Categories { get; set; } = [];
    }
}
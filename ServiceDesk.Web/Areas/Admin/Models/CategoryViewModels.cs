using System.ComponentModel.DataAnnotations;

namespace ServiceDesk.Web.Areas.Admin.Models
{

    /// <summary>
    /// Represents a single support category row in the Admin Categories DataTable.
    /// </summary>
    public class CategoryListItemViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public bool IsActive { get; set; }
        public int TicketCount { get; set; }
    }

    /// <summary>
    /// Shared form model used by both Create and Edit Category views.
    /// </summary>
    public class CategoryFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Please enter a category name.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Category name must be between 2 and 100 characters.")]
        [Display(Name = "Category Name")]
        public string Name { get; set; } = string.Empty;

        [StringLength(300, ErrorMessage = "Description cannot exceed 300 characters.")]
        [Display(Name = "Description")]
        public string? Description { get; set; }

        [Display(Name = "Active (Visible on Public Site & Ticket Form)")]
        public bool IsActive { get; set; } = true;
    }
}
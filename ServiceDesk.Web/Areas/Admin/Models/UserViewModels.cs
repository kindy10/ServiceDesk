using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace ServiceDesk.Web.Areas.Admin.Models
{

    /// <summary>
    /// Represents a single user row in the Admin User Management DataTable.
    /// </summary>
    public class UserListItemViewModel
    {
        public string Id { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Department { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public bool IsCurrentUser { get; set; }
    }

    /// <summary>
    /// Form model for editing a user's profile fields, role assignment, and active login status.
    /// </summary>
    public class EditUserViewModel
    {
        [Required]
        public string Id { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter the user's full name.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Full name must be between 2 and 100 characters.")]
        [Display(Name = "Full Name")]
        public string FullName { get; set; } = string.Empty;

        // Display-only email address
        [Display(Name = "Email Address")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter the user's department.")]
        [StringLength(100, ErrorMessage = "Department cannot exceed 100 characters.")]
        [Display(Name = "Department")]
        public string Department { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please choose a role.")]
        [Display(Name = "Assigned Role")]
        public string SelectedRole { get; set; } = string.Empty;

        [Display(Name = "Account Active (Allowed to Sign In)")]
        public bool IsActive { get; set; } = true;

        public bool IsCurrentUser { get; set; }

        public List<SelectListItem> AvailableRoles { get; set; } = [];
    }
}
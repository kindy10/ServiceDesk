using System.ComponentModel.DataAnnotations;

namespace ServiceDesk.Web.ViewModels.Account
{

    /// <summary>
    /// Holds the form fields submitted on the Login page.
    /// </summary>
    public class LoginViewModel
    {
        [Required(ErrorMessage = "Please enter your email address.")]
        [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter your password.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Display(Name = "Remember me?")]
        public bool RememberMe { get; set; }

        //Stores the page the user tried to visit before being sent to Login
        public string? ReturnUrl { get; set; }

    }
}

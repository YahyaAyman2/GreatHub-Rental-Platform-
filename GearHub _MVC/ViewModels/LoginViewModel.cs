using System.ComponentModel.DataAnnotations;

namespace GearHub.ViewModels
{
    // The data the Login form sends.
    public class LoginViewModel
    {
        [Required(ErrorMessage = "Please enter your email.")]
        [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter your password.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Display(Name = "Remember me")]
        public bool RememberMe { get; set; }

        // The page the user tried to open before being sent to Login (e.g. /Equipment).
        public string? ReturnUrl { get; set; }
    }
}

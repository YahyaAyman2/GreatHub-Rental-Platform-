using System.ComponentModel.DataAnnotations;

namespace GearHub.ViewModels
{
    // The data the Register form sends. Note: there is NO "Role" field,
    // so nobody can choose to become an Admin from this form.
    public class RegisterViewModel
    {
        [Required(ErrorMessage = "Please enter your full name.")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "Full name must be 3 to 100 characters.")]
        [Display(Name = "Full name")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter your email.")]
        [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
        public string Email { get; set; } = string.Empty;

        // Saved in Identity's ready-made PhoneNumber column (no new column needed).
        // Egyptian mobile format: 11 digits starting with 010, 011, 012 or 015.
        [Required(ErrorMessage = "Please enter your phone number.")]
        [RegularExpression(@"^01[0125][0-9]{8}$", ErrorMessage = "Enter a valid mobile number, e.g. 01012345678.")]
        [Display(Name = "Phone number")]
        public string PhoneNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter your address.")]
        [StringLength(200, MinimumLength = 5, ErrorMessage = "Address must be 5 to 200 characters.")]
        public string Address { get; set; } = string.Empty;

        // Only these two values are accepted, even if someone edits the HTML.
        [Required(ErrorMessage = "Please choose your gender.")]
        [RegularExpression("^(Male|Female)$", ErrorMessage = "Please choose Male or Female.")]
        public string Gender { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter your date of birth.")]
        [DataType(DataType.Date)]
        [MinimumAge(16)]
        [Display(Name = "Date of birth")]
        public DateTime? DateOfBirth { get; set; }

        // Optional photo from the user's device.
        [Display(Name = "Profile photo (optional)")]
        public IFormFile? ProfileImage { get; set; }

        [StringLength(500, ErrorMessage = "About me can be at most 500 characters.")]
        [Display(Name = "About me (optional)")]
        public string? Bio { get; set; }

        [Required(ErrorMessage = "Please enter a password.")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "Password must be at least 8 characters.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please confirm your password.")]
        [DataType(DataType.Password)]
        [Compare(nameof(Password), ErrorMessage = "The passwords do not match.")]
        [Display(Name = "Confirm password")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}

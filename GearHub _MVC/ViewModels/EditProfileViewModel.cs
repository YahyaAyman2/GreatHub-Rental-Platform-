using System.ComponentModel.DataAnnotations;

namespace GearHub.ViewModels
{
    // The Edit profile form. Email and password are not here:
    // the email is the login name, and the password has its own page.
    public class EditProfileViewModel
    {
        [Required(ErrorMessage = "Please enter your full name.")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "Full name must be 3 to 100 characters.")]
        [Display(Name = "Full name")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter your phone number.")]
        [RegularExpression(@"^01[0125][0-9]{8}$", ErrorMessage = "Enter a valid mobile number, e.g. 01012345678.")]
        [Display(Name = "Phone number")]
        public string? PhoneNumber { get; set; }

        [Required(ErrorMessage = "Please enter your address.")]
        [StringLength(200, MinimumLength = 5, ErrorMessage = "Address must be 5 to 200 characters.")]
        public string? Address { get; set; }

        [Required(ErrorMessage = "Please choose your gender.")]
        [RegularExpression("^(Male|Female)$", ErrorMessage = "Please choose Male or Female.")]
        public string? Gender { get; set; }

        [Required(ErrorMessage = "Please enter your date of birth.")]
        [DataType(DataType.Date)]
        [MinimumAge(16)]
        [Display(Name = "Date of birth")]
        public DateTime? DateOfBirth { get; set; }

        [Display(Name = "New profile photo (optional)")]
        public IFormFile? ProfileImage { get; set; }

        // Ticked = delete the current photo.
        [Display(Name = "Remove my current photo")]
        public bool RemoveImage { get; set; }

        [StringLength(500, ErrorMessage = "About me can be at most 500 characters.")]
        [Display(Name = "About me (optional)")]
        public string? Bio { get; set; }

        // Only for showing the current photo on the form.
        public string? ExistingImagePath { get; set; }
    }
}

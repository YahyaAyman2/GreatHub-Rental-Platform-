using System.ComponentModel.DataAnnotations;

namespace GearHub.ViewModels
{
    // A custom validation rule we can put on a date property, like [Required]:
    //     [MinimumAge(16)]
    // It fails when the person is younger than the minimum age (or older than 100,
    // which is almost certainly a typing mistake).
    public class MinimumAgeAttribute : ValidationAttribute
    {
        private readonly int _minimumAge;

        public MinimumAgeAttribute(int minimumAge)
        {
            _minimumAge = minimumAge;
            ErrorMessage = $"You must be at least {minimumAge} years old.";
        }

        public override bool IsValid(object? value)
        {
            // Empty is allowed here; [Required] handles empty values.
            if (value is not DateTime birthDate)
                return true;

            var today = DateTime.Today;
            var age = today.Year - birthDate.Year;
            if (birthDate.Date > today.AddYears(-age)) // birthday not reached yet this year
                age--;

            return age >= _minimumAge && age <= 100;
        }
    }
}

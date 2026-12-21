using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace GearHub.ViewModels
{
    // Used by both the Create and the Edit forms.
    // Why not use the Equipment model directly? Because the form needs things the
    // database does not store (the uploaded file, the category dropdown list),
    // and the database stores things the form must not change (CreatedAt, Bookings).
    public class EquipmentFormViewModel
    {
        public int Id { get; set; }   // 0 when creating, the real Id when editing

        [Required(ErrorMessage = "Please enter a name.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Name must be 2 to 100 characters.")]
        public string Name { get; set; } = string.Empty;

        [StringLength(50, ErrorMessage = "Brand can be at most 50 characters.")]
        public string? Brand { get; set; }

        [Required(ErrorMessage = "Please enter a description.")]
        [StringLength(1000, MinimumLength = 10, ErrorMessage = "Description must be 10 to 1000 characters.")]
        public string Description { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter a price.")]
        [Range(1, 100000, ErrorMessage = "Price must be between 1 and 100,000 EGP.")]
        [Display(Name = "Price (EGP per day)")]
        public decimal? PricePerDay { get; set; }

        [Required(ErrorMessage = "Please choose a category.")]
        [Display(Name = "Category")]
        public int? CategoryId { get; set; }

        [Display(Name = "Under maintenance (cannot be booked)")]
        public bool IsUnderMaintenance { get; set; }

        // The file the Admin picks from their device. Optional: the item can have no image.
        [Display(Name = "Image")]
        public IFormFile? ImageFile { get; set; }

        // Edit only: the image already saved, so the form can show it.
        public string? ExistingImagePath { get; set; }

        // Items for the category <select>. Filled by the controller, never posted back.
        [ValidateNever]
        public IEnumerable<SelectListItem> Categories { get; set; } = new List<SelectListItem>();
    }
}

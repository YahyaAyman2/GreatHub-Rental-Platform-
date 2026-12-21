using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GearHub.Models
{
    // The main entity of the project. The Admin can create, edit and delete it.
    public class Equipment
    {
        public int Id { get; set; }

        [Required, StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [StringLength(50)]
        public string? Brand { get; set; }

        [Required, StringLength(1000)]
        public string Description { get; set; } = string.Empty;

        // Price for one day of rental, in EGP. decimal(10,2) = up to 99,999,999.99
        [Range(1, 100000)]
        [Column(TypeName = "decimal(10,2)")]
        [Display(Name = "Price (EGP per day)")]
        public decimal PricePerDay { get; set; }

        // Path of the uploaded image, e.g. "/uploads/3f2a....jpg".
        // Null means "no image yet", and the site shows a placeholder.
        [StringLength(300)]
        public string? ImagePath { get; set; }

        // The Admin can take an item out of service. A maintained item cannot be booked.
        // Note: "Booked" is NOT stored here. We work it out from the Bookings table,
        // so it can never be out of date.
        [Display(Name = "Under maintenance")]
        public bool IsUnderMaintenance { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Foreign key + navigation property: each item belongs to one category.
        [Display(Name = "Category")]
        public int CategoryId { get; set; }
        public Category? Category { get; set; }

        // One item can be booked many times over its life (booking history).
        public List<Booking> Bookings { get; set; } = new();

        // ---------- Helpers (NOT columns: [NotMapped] tells EF Core to ignore them) ----------

        // The booking that is running right now, or null if the item is free.
        // A booking is active while today is before its EndDate.
        // Works only when the Bookings were loaded with .Include(...).
        [NotMapped]
        public Booking? ActiveBooking =>
            Bookings.FirstOrDefault(b => b.EndDate > DateTime.Today);

        // Can a User book this item right now?
        [NotMapped]
        public bool IsAvailable => !IsUnderMaintenance && ActiveBooking == null;
    }
}

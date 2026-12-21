using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GearHub.Models
{
    // A User renting one equipment item for a number of days.
    // Example: booked on 2026-12-21 for 2 days  ->  EndDate = 2026-12-23.
    public class Booking
    {
        public int Id { get; set; }

        // Which item was booked.
        public int EquipmentId { get; set; }
        public Equipment? Equipment { get; set; }

        // Who booked it. Identity user ids are strings (GUID text).
        [Required]
        public string UserId { get; set; } = string.Empty;
        public ApplicationUser? User { get; set; }

        // The rental starts on the day it is booked.
        [Column(TypeName = "date")]
        public DateTime StartDate { get; set; }

        [Range(1, 30)]
        public int Days { get; set; }

        // The real end date, saved in the database: StartDate + Days.
        // The booking is active while today is before EndDate.
        // If the booking is cancelled or ended early, EndDate is set to that day.
        [Column(TypeName = "date")]
        public DateTime EndDate { get; set; }

        // Total price at the moment of booking (Days x PricePerDay, minus 10% for 7+ days).
        // Saved so it does not change if the Admin edits the price later.
        [Column(TypeName = "decimal(10,2)")]
        public decimal TotalPrice { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}

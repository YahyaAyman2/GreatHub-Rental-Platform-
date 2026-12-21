using GearHub.Models;

namespace GearHub.ViewModels
{
    // The three homepages each need a different set of data, so each has its own small view model.

    // One category with how many of its items can be booked right now.
    public class CategorySummary
    {
        public Category Category { get; set; } = null!;
        public int AvailableCount { get; set; }
        public int TotalCount { get; set; }
    }

    // Guests (not logged in)
    public class LandingViewModel
    {
        public List<CategorySummary> Categories { get; set; } = new();
        public List<Equipment> AvailableItems { get; set; } = new();
        public int TotalItems { get; set; }
        public int AvailableNow { get; set; }
        public decimal LowestPrice { get; set; }
    }

    // Logged-in User
    public class UserHomeViewModel
    {
        public string FirstName { get; set; } = string.Empty;
        public List<Booking> ActiveBookings { get; set; } = new();
        public List<CategorySummary> Categories { get; set; } = new();
        public List<Equipment> AvailableItems { get; set; } = new();
    }

    // Admin
    public class AdminDashboardViewModel
    {
        public string FirstName { get; set; } = string.Empty;
        public int TotalItems { get; set; }
        public int AvailableCount { get; set; }
        public int BookedCount { get; set; }
        public int MaintenanceCount { get; set; }
        public int CustomerCount { get; set; }
        public int BookingsThisMonth { get; set; }
        public List<Booking> DueBack { get; set; } = new();      // active bookings, soonest end first
        public List<Equipment> InMaintenance { get; set; } = new();
        public List<Booking> LatestBookings { get; set; } = new();
    }
}

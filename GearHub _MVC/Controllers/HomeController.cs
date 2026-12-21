using System.Diagnostics;
using GearHub.Data;
using GearHub.Models;
using GearHub.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GearHub.Controllers
{
    // The homepage. One URL (/), three different pages:
    //   guest -> Landing,  Admin -> AdminDashboard,  User -> UserHome.
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public HomeController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            if (User.Identity?.IsAuthenticated != true)
                return await Landing();

            // The required User.IsInRole("Admin") check: pick the page by role.
            if (User.IsInRole("Admin"))
                return await AdminDashboard();

            return await UserHome();
        }

        // ---------- Guest ----------
        private async Task<IActionResult> Landing()
        {
            var items = await LoadEquipmentAsync();

            var model = new LandingViewModel
            {
                Categories = await SummarizeCategoriesAsync(items),
                AvailableItems = items.Where(e => e.IsAvailable).OrderByDescending(e => e.CreatedAt).Take(4).ToList(),
                TotalItems = items.Count,
                AvailableNow = items.Count(e => e.IsAvailable),
                LowestPrice = items.Count > 0 ? items.Min(e => e.PricePerDay) : 0
            };
            return View("Landing", model);
        }

        // ---------- User ----------
        private async Task<IActionResult> UserHome()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return Challenge();

            var items = await LoadEquipmentAsync();
            var today = DateTime.Today;

            var model = new UserHomeViewModel
            {
                FirstName = FirstNameOf(user),
                ActiveBookings = await _context.Bookings
                    .Where(b => b.UserId == user.Id && b.EndDate > today)
                    .Include(b => b.Equipment)
                    .OrderBy(b => b.EndDate)
                    .ToListAsync(),
                Categories = await SummarizeCategoriesAsync(items),
                AvailableItems = items.Where(e => e.IsAvailable).OrderByDescending(e => e.CreatedAt).Take(4).ToList()
            };
            return View("UserHome", model);
        }

        // ---------- Admin ----------
        private async Task<IActionResult> AdminDashboard()
        {
            var user = await _userManager.GetUserAsync(User);
            var items = await LoadEquipmentAsync();
            var today = DateTime.Today;
            var firstOfMonth = new DateTime(today.Year, today.Month, 1);

            var model = new AdminDashboardViewModel
            {
                FirstName = user == null ? "" : FirstNameOf(user),
                TotalItems = items.Count,
                AvailableCount = items.Count(e => e.IsAvailable),
                BookedCount = items.Count(e => e.ActiveBooking != null),
                MaintenanceCount = items.Count(e => e.IsUnderMaintenance),
                CustomerCount = (await _userManager.GetUsersInRoleAsync(DbSeeder.UserRole)).Count,
                BookingsThisMonth = await _context.Bookings.CountAsync(b => b.CreatedAt >= firstOfMonth),
                DueBack = await _context.Bookings
                    .Where(b => b.EndDate > today)
                    .Include(b => b.Equipment)
                    .Include(b => b.User)
                    .OrderBy(b => b.EndDate)
                    .Take(6)
                    .ToListAsync(),
                InMaintenance = items.Where(e => e.IsUnderMaintenance).ToList(),
                LatestBookings = await _context.Bookings
                    .Include(b => b.Equipment)
                    .Include(b => b.User)
                    .OrderByDescending(b => b.CreatedAt)
                    .Take(5)
                    .ToListAsync()
            };
            return View("AdminDashboard", model);
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        // ---------- Helpers ----------

        // All equipment with its category and its active booking (if any).
        private async Task<List<Equipment>> LoadEquipmentAsync()
        {
            var today = DateTime.Today;
            return await _context.Equipment
                .Include(e => e.Category)
                .Include(e => e.Bookings.Where(b => b.EndDate > today))
                .ToListAsync();
        }

        private async Task<List<CategorySummary>> SummarizeCategoriesAsync(List<Equipment> items)
        {
            var categories = await _context.Categories.OrderBy(c => c.Name).ToListAsync();

            return categories.Select(c => new CategorySummary
            {
                Category = c,
                TotalCount = items.Count(e => e.CategoryId == c.Id),
                AvailableCount = items.Count(e => e.CategoryId == c.Id && e.IsAvailable)
            }).ToList();
        }

        private static string FirstNameOf(ApplicationUser user) =>
            (user.FullName ?? "").Trim().Split(' ')[0];
    }
}

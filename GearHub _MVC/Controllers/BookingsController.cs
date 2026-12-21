using GearHub.Data;
using GearHub.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GearHub.Controllers
{
    // Users book equipment and manage their own bookings.
    // Admins see every booking and can end one early.
    [Authorize]
    public class BookingsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public BookingsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // POST /Bookings/Create  (the form on the equipment Details page)
        [HttpPost]
        [Authorize(Roles = "User")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(int equipmentId, int days)
        {
            var today = DateTime.Today;

            var item = await _context.Equipment
                .Include(e => e.Bookings.Where(b => b.EndDate > today))
                .FirstOrDefaultAsync(e => e.Id == equipmentId);

            if (item == null)
            {
                TempData["Error"] = "That equipment no longer exists.";
                return RedirectToAction("Index", "Equipment");
            }

            // Server-side checks. Never trust the browser, even if JavaScript checked already.
            if (days < Pricing.MinDays || days > Pricing.MaxDays)
            {
                TempData["Error"] = $"You can book for {Pricing.MinDays} to {Pricing.MaxDays} days.";
                return RedirectToAction("Details", "Equipment", new { id = equipmentId });
            }
            if (item.IsUnderMaintenance)
            {
                TempData["Error"] = $"\"{item.Name}\" is under maintenance and cannot be booked right now.";
                return RedirectToAction("Details", "Equipment", new { id = equipmentId });
            }
            if (item.ActiveBooking != null)
            {
                TempData["Error"] = $"Sorry, \"{item.Name}\" is already booked until {item.ActiveBooking.EndDate:dd MMM yyyy}.";
                return RedirectToAction("Details", "Equipment", new { id = equipmentId });
            }

            var booking = new Booking
            {
                EquipmentId = item.Id,
                UserId = _userManager.GetUserId(User)!,   // the logged-in user's id
                StartDate = today,
                Days = days,
                EndDate = today.AddDays(days),            // the real end date, e.g. 21 Dec + 2 = 23 Dec
                TotalPrice = Pricing.CalculateTotal(item.PricePerDay, days),
                CreatedAt = DateTime.Now
            };

            _context.Bookings.Add(booking);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Booked! \"{item.Name}\" is yours for {days} day{(days == 1 ? "" : "s")}, until {booking.EndDate:dd MMM yyyy}. Total: {Pricing.Format(booking.TotalPrice)}.";
            return RedirectToAction(nameof(My));
        }

        // GET /Bookings/My : the logged-in user's bookings, newest first.
        [Authorize(Roles = "User")]
        public async Task<IActionResult> My()
        {
            var userId = _userManager.GetUserId(User);

            var bookings = await _context.Bookings
                .Where(b => b.UserId == userId)
                .Include(b => b.Equipment)
                .OrderByDescending(b => b.CreatedAt)
                .ToListAsync();

            return View(bookings);
        }

        // POST /Bookings/Cancel/5 : a user cancels one of THEIR OWN active bookings.
        [HttpPost]
        [Authorize(Roles = "User")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var userId = _userManager.GetUserId(User);

            // "&& b.UserId == userId" stops a user from cancelling someone else's booking
            // just by changing the id in the form.
            var booking = await _context.Bookings
                .Include(b => b.Equipment)
                .FirstOrDefaultAsync(b => b.Id == id && b.UserId == userId);

            if (booking == null || booking.EndDate <= DateTime.Today)
            {
                TempData["Error"] = "This booking cannot be cancelled.";
                return RedirectToAction(nameof(My));
            }

            booking.EndDate = DateTime.Today; // ends today -> no longer active, item is free again
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Your booking for \"{booking.Equipment!.Name}\" was cancelled.";
            return RedirectToAction(nameof(My));
        }

        // GET /Bookings : every booking (Admin only).
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Index()
        {
            var bookings = await _context.Bookings
                .Include(b => b.Equipment)
                .Include(b => b.User)
                .OrderByDescending(b => b.CreatedAt)
                .ToListAsync();

            return View(bookings);
        }

        // POST /Bookings/End/5 : the Admin ends a booking early (item returned).
        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> End(int id)
        {
            var booking = await _context.Bookings
                .Include(b => b.Equipment)
                .FirstOrDefaultAsync(b => b.Id == id);

            if (booking == null || booking.EndDate <= DateTime.Today)
            {
                TempData["Error"] = "This booking is not active.";
                return RedirectToAction(nameof(Index));
            }

            booking.EndDate = DateTime.Today;
            await _context.SaveChangesAsync();

            TempData["Success"] = $"The booking for \"{booking.Equipment!.Name}\" was ended. The item is available again.";
            return RedirectToAction(nameof(Index));
        }
    }
}

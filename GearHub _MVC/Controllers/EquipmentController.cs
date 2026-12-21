using GearHub.Data;
using GearHub.Helpers;
using GearHub.Models;
using GearHub.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace GearHub.Controllers
{
    // [Authorize] on the class = every action needs a logged-in user,
    // except the ones marked [AllowAnonymous] (the catalog and the details page).
    // Actions that change data add [Authorize(Roles = "Admin")] on top of that.
    [Authorize]
    public class EquipmentController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _environment; // tells us where wwwroot is on disk

        public EquipmentController(ApplicationDbContext context, IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }

        // =====================================================================
        // READ
        // =====================================================================

        // GET /Equipment : the catalog, for customers and visitors.
        // [AllowAnonymous] = anyone can browse, even without an account.
        // Booking still needs a logged-in User (see BookingsController).
        [AllowAnonymous]
        public async Task<IActionResult> Index()
        {
            // The catalog is the customers' view. The Admin has the "Equipment" page instead.
            if (User.IsInRole("Admin"))
                return RedirectToAction(nameof(Manage));

            // The categories are sent too, for the filter buttons.
            ViewBag.Categories = await _context.Categories.OrderBy(c => c.Name).ToListAsync();
            return View(await LoadAllEquipmentAsync());
        }

        // GET /Equipment/Manage : the Admin's list of all equipment, with Edit and Delete.
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Manage()
        {
            ViewBag.Categories = await _context.Categories.OrderBy(c => c.Name).ToListAsync();
            return View(await LoadAllEquipmentAsync());
        }

        // GET /Equipment/Details/5 : open to everyone, like the catalog.
        [AllowAnonymous]
        public async Task<IActionResult> Details(int? id)
        {
            var item = await FindWithActiveBookingAsync(id);
            if (item == null)
                return ItemNotFound();

            return View(item);
        }

        // =====================================================================
        // CREATE (Admin)
        // =====================================================================

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create()
        {
            var model = new EquipmentFormViewModel
            {
                Categories = await GetCategoryListAsync()
            };
            return View(model);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(EquipmentFormViewModel model)
        {
            ValidateImage(model.ImageFile);
            await ValidateCategoryAsync(model.CategoryId);

            if (!ModelState.IsValid)
            {
                model.Categories = await GetCategoryListAsync();
                return View(model);
            }

            var item = new Equipment
            {
                Name = model.Name.Trim(),
                Brand = model.Brand?.Trim(),
                Description = model.Description.Trim(),
                PricePerDay = model.PricePerDay!.Value,
                CategoryId = model.CategoryId!.Value,
                IsUnderMaintenance = model.IsUnderMaintenance,
                CreatedAt = DateTime.Now
            };

            if (model.ImageFile != null)
                item.ImagePath = await ImageHelper.SaveAsync(model.ImageFile, _environment.WebRootPath, "uploads");

            _context.Equipment.Add(item);
            await _context.SaveChangesAsync(); // INSERT INTO Equipment ...

            TempData["Success"] = $"\"{item.Name}\" was added to the catalog.";
            return RedirectToAction(nameof(Details), new { id = item.Id });
        }

        // =====================================================================
        // UPDATE (Admin)
        // =====================================================================

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return ItemNotFound();

            var item = await _context.Equipment.FindAsync(id);
            if (item == null)
                return ItemNotFound();

            // Copy the entity into the form model.
            var model = new EquipmentFormViewModel
            {
                Id = item.Id,
                Name = item.Name,
                Brand = item.Brand,
                Description = item.Description,
                PricePerDay = item.PricePerDay,
                CategoryId = item.CategoryId,
                IsUnderMaintenance = item.IsUnderMaintenance,
                ExistingImagePath = item.ImagePath,
                Categories = await GetCategoryListAsync()
            };
            return View(model);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, EquipmentFormViewModel model)
        {
            // The id in the URL must match the id in the form.
            if (id != model.Id)
                return ItemNotFound();

            var item = await _context.Equipment.FindAsync(id);
            if (item == null)
                return ItemNotFound();

            ValidateImage(model.ImageFile);
            await ValidateCategoryAsync(model.CategoryId);

            if (!ModelState.IsValid)
            {
                model.ExistingImagePath = item.ImagePath;
                model.Categories = await GetCategoryListAsync();
                return View(model);
            }

            // Copy the form values onto the tracked entity. EF Core notices the changes.
            item.Name = model.Name.Trim();
            item.Brand = model.Brand?.Trim();
            item.Description = model.Description.Trim();
            item.PricePerDay = model.PricePerDay!.Value;
            item.CategoryId = model.CategoryId!.Value;
            item.IsUnderMaintenance = model.IsUnderMaintenance;

            // A new image replaces the old one (and the old file is deleted from disk).
            if (model.ImageFile != null)
            {
                ImageHelper.Delete(item.ImagePath, _environment.WebRootPath);
                item.ImagePath = await ImageHelper.SaveAsync(model.ImageFile, _environment.WebRootPath, "uploads");
            }

            await _context.SaveChangesAsync(); // UPDATE Equipment SET ...

            TempData["Success"] = $"\"{item.Name}\" was updated.";
            return RedirectToAction(nameof(Details), new { id = item.Id });
        }

        // =====================================================================
        // DELETE (Admin) : GET shows a confirmation page, POST really deletes
        // =====================================================================

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int? id)
        {
            var item = await FindWithActiveBookingAsync(id);
            if (item == null)
                return ItemNotFound();

            return View(item);
        }

        // ActionName("Delete") lets the form post to /Equipment/Delete/5 even though
        // C# needs a different method name (both methods would have the same signature).
        [HttpPost, ActionName("Delete")]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var item = await FindWithActiveBookingAsync(id);
            if (item == null)
                return ItemNotFound();

            // Business rule: an item that is booked right now cannot be deleted.
            if (item.ActiveBooking != null)
            {
                TempData["Error"] = $"\"{item.Name}\" is booked until {item.ActiveBooking.EndDate:dd MMM yyyy} and cannot be deleted. End the booking first.";
                return RedirectToAction(nameof(Details), new { id = item.Id });
            }

            ImageHelper.Delete(item.ImagePath, _environment.WebRootPath);
            _context.Equipment.Remove(item);   // old bookings are removed too (Cascade)
            await _context.SaveChangesAsync(); // DELETE FROM Equipment WHERE Id = ...

            TempData["Success"] = $"\"{item.Name}\" was deleted.";
            return RedirectToAction(nameof(Manage));
        }

        // =====================================================================
        // Helper methods (private = not reachable by URL)
        // =====================================================================

        // Every item with its category and its active booking (if any).
        // The counts on the pages are calculated from this list, so they are always live.
        private async Task<List<Equipment>> LoadAllEquipmentAsync()
        {
            var today = DateTime.Today;
            return await _context.Equipment
                .Include(e => e.Category)
                .Include(e => e.Bookings.Where(b => b.EndDate > today))
                    .ThenInclude(b => b.User)
                .OrderBy(e => e.Category!.Name).ThenBy(e => e.Name)
                .ToListAsync();
        }

        private async Task<Equipment?> FindWithActiveBookingAsync(int? id)
        {
            if (id == null)
                return null;

            var today = DateTime.Today;
            return await _context.Equipment
                .Include(e => e.Category)
                .Include(e => e.Bookings.Where(b => b.EndDate > today))
                    .ThenInclude(b => b.User)
                .FirstOrDefaultAsync(e => e.Id == id);
        }

        // Friendly 404 page for wrong or missing ids.
        private IActionResult ItemNotFound()
        {
            Response.StatusCode = StatusCodes.Status404NotFound;
            return View("NotFound");
        }

        private async Task<List<SelectListItem>> GetCategoryListAsync()
        {
            return await _context.Categories
                .OrderBy(c => c.Name)
                .Select(c => new SelectListItem { Value = c.Id.ToString(), Text = c.Name })
                .ToListAsync();
        }

        // Someone could edit the HTML and post a category id that does not exist.
        private async Task ValidateCategoryAsync(int? categoryId)
        {
            if (categoryId != null && !await _context.Categories.AnyAsync(c => c.Id == categoryId))
                ModelState.AddModelError(nameof(EquipmentFormViewModel.CategoryId), "Please choose a valid category.");
        }

        private void ValidateImage(IFormFile? file)
        {
            var error = ImageHelper.Validate(file);
            if (error != null)
                ModelState.AddModelError(nameof(EquipmentFormViewModel.ImageFile), error);
        }
    }
}

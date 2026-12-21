using GearHub.Data;
using GearHub.Helpers;
using GearHub.Models;
using GearHub.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GearHub.Controllers
{
    // The logged-in person's own profile (works the same for Admin and User).
    // There is no id in the URL: we always load the CURRENT user, so nobody
    // can open or edit someone else's profile.
    [Authorize]
    public class ProfileController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _environment;

        public ProfileController(UserManager<ApplicationUser> userManager,
                                 SignInManager<ApplicationUser> signInManager,
                                 ApplicationDbContext context,
                                 IWebHostEnvironment environment)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _context = context;
            _environment = environment;
        }

        // GET /Profile : photo, details and the latest bookings.
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return Challenge(); // cookie points to a deleted user: log in again

            // The 5 most recent bookings of this user, for the profile page.
            ViewBag.RecentBookings = await _context.Bookings
                .Where(b => b.UserId == user.Id)
                .Include(b => b.Equipment)
                .OrderByDescending(b => b.CreatedAt)
                .Take(5)
                .ToListAsync();

            return View(user);
        }

        // GET /Profile/Edit : the form filled with the current values.
        public async Task<IActionResult> Edit()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return Challenge();

            var model = new EditProfileViewModel
            {
                FullName = user.FullName,
                PhoneNumber = user.PhoneNumber,
                Address = user.Address,
                Gender = user.Gender,
                DateOfBirth = user.DateOfBirth,
                Bio = user.Bio,
                ExistingImagePath = user.ProfileImagePath
            };
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(EditProfileViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return Challenge();

            var imageError = ImageHelper.Validate(model.ProfileImage);
            if (imageError != null)
                ModelState.AddModelError(nameof(model.ProfileImage), imageError);

            if (!ModelState.IsValid)
            {
                model.ExistingImagePath = user.ProfileImagePath;
                return View(model);
            }

            user.FullName = model.FullName.Trim();
            user.PhoneNumber = model.PhoneNumber;
            user.Address = model.Address?.Trim();
            user.Gender = model.Gender;
            user.DateOfBirth = model.DateOfBirth;
            user.Bio = model.Bio?.Trim();

            // Photo: a new file replaces the old one; "remove" deletes it.
            if (model.ProfileImage != null)
            {
                ImageHelper.Delete(user.ProfileImagePath, _environment.WebRootPath);
                user.ProfileImagePath = await ImageHelper.SaveAsync(model.ProfileImage, _environment.WebRootPath, "uploads/profiles");
            }
            else if (model.RemoveImage)
            {
                ImageHelper.Delete(user.ProfileImagePath, _environment.WebRootPath);
                user.ProfileImagePath = null;
            }

            // UpdateAsync saves the user through Identity (UPDATE AspNetUsers ...).
            await _userManager.UpdateAsync(user);

            TempData["Success"] = "Your profile was updated.";
            return RedirectToAction(nameof(Index));
        }

        // GET /Profile/ChangePassword
        public IActionResult ChangePassword()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return Challenge();

            // Identity checks the current password, checks the new one against the
            // password rules, and saves the new hash.
            var result = await _userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);
                return View(model);
            }

            // Changing the password changes the user's security stamp; refresh the
            // login cookie so the user stays logged in.
            await _signInManager.RefreshSignInAsync(user);

            TempData["Success"] = "Your password was changed.";
            return RedirectToAction(nameof(Index));
        }
    }
}

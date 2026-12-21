using GearHub.Data;
using GearHub.Helpers;
using GearHub.Models;
using GearHub.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace GearHub.Controllers
{
    // Handles Register, Login, Logout and Access Denied.
    public class AccountController : Controller
    {
        // UserManager: create users, check roles.  SignInManager: log in / log out (the cookie).
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;

        // Dependency injection gives us both managers (registered by AddIdentity in Program.cs).
        private readonly IWebHostEnvironment _environment; // where wwwroot is, for saving photos

        public AccountController(UserManager<ApplicationUser> userManager,
                                 SignInManager<ApplicationUser> signInManager,
                                 IWebHostEnvironment environment)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _environment = environment;
        }

        // ---------- REGISTER ----------

        // GET /Account/Register : show the empty form.
        [HttpGet]
        public IActionResult Register()
        {
            // Someone already logged in does not need to register.
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Home");

            return View();
        }

        // POST /Account/Register : the form was submitted.
        [HttpPost]
        [ValidateAntiForgeryToken] // blocks forged form posts from other websites
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            // The photo is checked here because its rules (type, size) are not Data Annotations.
            var imageError = ImageHelper.Validate(model.ProfileImage);
            if (imageError != null)
                ModelState.AddModelError(nameof(model.ProfileImage), imageError);

            // Server-side validation: checks the [Required], [EmailAddress], [Compare], [MinimumAge]... rules.
            if (!ModelState.IsValid)
                return View(model);

            var user = new ApplicationUser
            {
                UserName = model.Email,
                Email = model.Email,
                FullName = model.FullName.Trim(),
                PhoneNumber = model.PhoneNumber,   // Identity's built-in column
                Address = model.Address.Trim(),
                Gender = model.Gender,
                DateOfBirth = model.DateOfBirth,
                Bio = model.Bio?.Trim()
            };

            // Save the photo first, so its path is stored with the new user.
            if (model.ProfileImage != null)
                user.ProfileImagePath = await ImageHelper.SaveAsync(model.ProfileImage, _environment.WebRootPath, "uploads/profiles");

            // Identity checks the password rules, checks the email is unique,
            // hashes the password and saves the user.
            var result = await _userManager.CreateAsync(user, model.Password);

            if (!result.Succeeded)
            {
                // The account was not created, so the photo we saved is not needed.
                ImageHelper.Delete(user.ProfileImagePath, _environment.WebRootPath);

                // Show Identity's messages (e.g. "Email is already taken") on the form.
                foreach (var error in result.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);

                return View(model);
            }

            // Every new account gets the "User" role. Always. There is no way to pick Admin.
            await _userManager.AddToRoleAsync(user, DbSeeder.UserRole);

            // Log the new user in straight away and go to the homepage.
            await _signInManager.SignInAsync(user, isPersistent: false);
            TempData["Success"] = $"Welcome to GearHub, {user.FullName}! Your account is ready.";
            return RedirectToAction("Index", "Home");
        }

        // ---------- LOGIN ----------

        // GET /Account/Login?returnUrl=/Equipment
        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Home");

            return View(new LoginViewModel { ReturnUrl = returnUrl });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            // Checks the email + password against the hash in the database.
            // If correct, it writes the login cookie.
            var result = await _signInManager.PasswordSignInAsync(
                model.Email, model.Password, model.RememberMe, lockoutOnFailure: false);

            if (!result.Succeeded)
            {
                // Same message for "wrong email" and "wrong password": we do not tell
                // attackers which emails exist.
                ModelState.AddModelError(string.Empty, "Invalid email or password.");
                return View(model);
            }

            // Only follow returnUrl if it points inside our own site (stops "open redirect" tricks).
            if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
                return Redirect(model.ReturnUrl);

            // Home/Index decides which homepage to show (Admin or User).
            return RedirectToAction("Index", "Home");
        }

        // ---------- LOGOUT ----------

        // POST only (with anti-forgery), so a link on another site cannot log you out.
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync(); // deletes the login cookie
            TempData["Success"] = "You have been logged out.";
            return RedirectToAction("Index", "Home");
        }

        // ---------- ACCESS DENIED ----------

        // Identity sends logged-in users here when they lack the required role
        // (e.g. a User opening /Equipment/Edit/1). Path set in Program.cs.
        [HttpGet]
        public IActionResult AccessDenied()
        {
            Response.StatusCode = StatusCodes.Status403Forbidden;
            return View();
        }
    }
}

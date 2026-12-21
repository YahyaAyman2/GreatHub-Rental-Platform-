using GearHub.Models;
using Microsoft.AspNetCore.Identity;

namespace GearHub.Data
{
    // Runs once every time the app starts (called from Program.cs).
    // It makes sure the two roles and the Admin account exist.
    // It always checks first, so running it again changes nothing.
    public static class DbSeeder
    {
        // Role names in one place, so we never mistype "Admin" somewhere.
        public const string AdminRole = "Admin";
        public const string UserRole = "User";

        public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration)
        {
            // Ask dependency injection for the two Identity managers.
            // RoleManager creates/reads roles, UserManager creates/reads users.
            var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

            // ---------- 1. Roles ----------
            foreach (var roleName in new[] { AdminRole, UserRole })
            {
                if (!await roleManager.RoleExistsAsync(roleName))
                {
                    await roleManager.CreateAsync(new IdentityRole(roleName));
                }
            }

            // ---------- 2. Admin account ----------
            // The details come from the "SeedAdmin" section of appsettings.Development.json
            // on your computer, or appsettings.Production.json on the live server,
            // so the password is not written inside our C# code.
            var adminEmail = configuration["SeedAdmin:Email"];
            var adminPassword = configuration["SeedAdmin:Password"];
            var adminName = configuration["SeedAdmin:FullName"] ?? "GearHub Admin";
            var adminPhone = configuration["SeedAdmin:PhoneNumber"];

            if (string.IsNullOrWhiteSpace(adminEmail) || string.IsNullOrWhiteSpace(adminPassword))
            {
                // Nothing configured: skip, the app still runs.
                return;
            }

            var admin = await userManager.FindByEmailAsync(adminEmail);
            if (admin == null)
            {
                admin = new ApplicationUser
                {
                    UserName = adminEmail,   // we log in with the email, so UserName = email
                    Email = adminEmail,
                    FullName = adminName,
                    PhoneNumber = adminPhone,
                    EmailConfirmed = true
                };

                // CreateAsync checks the password rules and stores only a HASH of the password.
                var result = await userManager.CreateAsync(admin, adminPassword);
                if (!result.Succeeded)
                {
                    var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                    throw new InvalidOperationException("Could not create the Admin account: " + errors);
                }
            }

            // The admin account may already exist from an older run without a phone number.
            if (string.IsNullOrEmpty(admin.PhoneNumber) && !string.IsNullOrEmpty(adminPhone))
            {
                admin.PhoneNumber = adminPhone;
                await userManager.UpdateAsync(admin);
            }

            // Give the account the Admin role (only if it does not have it yet).
            if (!await userManager.IsInRoleAsync(admin, AdminRole))
            {
                await userManager.AddToRoleAsync(admin, AdminRole);
            }
        }
    }
}

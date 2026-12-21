using GearHub.Data;
using GearHub.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GearHub
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // ---------- 1. Register services (dependency injection) ----------

            // Read the connection string named "DefaultConnection" from appsettings.json.
            var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

            // Tell EF Core to use SQL Server for our ApplicationDbContext.
            builder.Services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(connectionString));

            // Add ASP.NET Core Identity:
            // - ApplicationUser = our user class, IdentityRole = the built-in role class (Admin, User).
            // - AddEntityFrameworkStores = save users and roles in our database through ApplicationDbContext.
            // - AddDefaultTokenProviders = tokens used for things like password reset.
            builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
            {
                // Password rules (Identity checks these and hashes the password for us).
                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = true;
                options.Password.RequireUppercase = false;
                options.Password.RequireLowercase = true;
                options.Password.RequireNonAlphanumeric = false;

                // Every email can be used by one account only.
                options.User.RequireUniqueEmail = true;

                // We are not sending confirmation emails in this project.
                options.SignIn.RequireConfirmedAccount = false;
            })
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();

            // Where Identity sends people who are not logged in, or who lack the right role.
            // We will build these pages in Stage 3 (AccountController).
            builder.Services.ConfigureApplicationCookie(options =>
            {
                options.LoginPath = "/Account/Login";
                options.LogoutPath = "/Account/Logout";
                options.AccessDeniedPath = "/Account/AccessDenied";
            });

            builder.Services.AddControllersWithViews();

            var app = builder.Build();

            // ---------- Seed roles and the Admin account ----------
            // A "scope" is needed because the Identity managers and the DbContext
            // live per request; at startup there is no request, so we make one.
            using (var scope = app.Services.CreateScope())
            {
                // Create or update the database tables (applies any migration not applied yet).
                // On the live server this builds the whole database on the first start,
                // so nobody has to run "Update-Database" there by hand.
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                await db.Database.MigrateAsync();

                await DbSeeder.SeedAsync(scope.ServiceProvider, app.Configuration);
            }

            // ---------- 2. Configure the request pipeline (order matters) ----------

            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                app.UseHsts();

                // Send http:// visitors to https:// — only on the live server.
                // On your computer the app runs on http://localhost:5029 only (no https port),
                // so turning this on there just prints a warning.
                app.UseHttpsRedirection();
            }

            // Serves files that are added while the app runs, such as equipment images
            // uploaded by the Admin into wwwroot/uploads. (MapStaticAssets below only
            // knows about files that existed when the project was built.)
            app.UseStaticFiles();

            app.UseRouting();

            app.UseAuthentication(); // Who are you? (reads the login cookie)
            app.UseAuthorization();  // Are you allowed? (checks [Authorize] and roles)

            app.MapStaticAssets();
            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}")
                .WithStaticAssets();

            await app.RunAsync();
        }
    }
}

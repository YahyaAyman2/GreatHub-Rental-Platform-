using GearHub.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace GearHub.Data
{
    // The DbContext is the bridge between our C# classes and the SQL Server database.
    // Inheriting from IdentityDbContext<ApplicationUser> gives us all the Identity tables
    // (AspNetUsers, AspNetRoles, AspNetUserRoles, ...) for free.
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        // The options (which database, which connection string) come from Program.cs
        // through dependency injection.
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        // Each DbSet becomes a table.
        public DbSet<Category> Categories { get; set; }
        public DbSet<Equipment> Equipment { get; set; }
        public DbSet<Booking> Bookings { get; set; }

        // Extra rules that Data Annotations cannot express: relationships and seed data.
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Always call the base first: it configures the Identity tables.
            base.OnModelCreating(modelBuilder);

            // ---------- Relationships ----------

            // Category (1) -> Equipment (many).
            // Restrict: a category that still has equipment cannot be deleted.
            modelBuilder.Entity<Equipment>()
                .HasOne(e => e.Category)
                .WithMany(c => c.EquipmentItems)
                .HasForeignKey(e => e.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            // Equipment (1) -> Booking (many).
            // Cascade: deleting an item also deletes its old booking history.
            // (The Delete action will refuse to delete an item that has an ACTIVE booking.)
            modelBuilder.Entity<Booking>()
                .HasOne(b => b.Equipment)
                .WithMany(e => e.Bookings)
                .HasForeignKey(b => b.EquipmentId)
                .OnDelete(DeleteBehavior.Cascade);

            // User (1) -> Booking (many).
            // Restrict: a user who has bookings cannot be deleted by accident.
            modelBuilder.Entity<Booking>()
                .HasOne(b => b.User)
                .WithMany()
                .HasForeignKey(b => b.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Two categories cannot have the same name.
            modelBuilder.Entity<Category>()
                .HasIndex(c => c.Name)
                .IsUnique();

            // ---------- Seed data ----------
            // HasData puts these rows into the migration, so they are inserted
            // when the database is created. Ids must be written by hand here.

            modelBuilder.Entity<Category>().HasData(
                new Category { Id = 1, Name = "Cameras", IconClass = "bi-camera", Description = "Mirrorless, DSLR and action cameras." },
                new Category { Id = 2, Name = "Laptops", IconClass = "bi-laptop", Description = "Laptops for work, editing and gaming." },
                new Category { Id = 3, Name = "Projectors", IconClass = "bi-projector", Description = "Projectors and screens for events and meetings." },
                new Category { Id = 4, Name = "Photography Equipment", IconClass = "bi-lightbulb", Description = "Lenses, lights, tripods and studio gear." },
                new Category { Id = 5, Name = "Sports Equipment", IconClass = "bi-bicycle", Description = "Bikes, camping and outdoor gear." }
            );

            // Seeded items use the free Unsplash photos in wwwroot/images/equipment
            // (see wwwroot/images/CREDITS.md). Uploaded photos go to wwwroot/uploads instead.
            // A fixed date is needed: seed data must be the same every time the migration is built.
            var seedDate = new DateTime(2026, 12, 21);

            modelBuilder.Entity<Equipment>().HasData(
                new Equipment { Id = 1, ImagePath = "/images/equipment/sony-a7-iv.jpg", Name = "Sony Alpha a7 IV", Brand = "Sony", CategoryId = 1, PricePerDay = 950, CreatedAt = seedDate,
                    Description = "33MP full-frame mirrorless camera with 4K 60p video. Comes with a 28-70mm lens, two batteries and a 128GB card." },
                new Equipment { Id = 2, ImagePath = "/images/equipment/canon-eos-r6-ii.jpg", Name = "Canon EOS R6 Mark II", Brand = "Canon", CategoryId = 1, PricePerDay = 1100, CreatedAt = seedDate,
                    Description = "24MP full-frame camera with fast autofocus, great for weddings and events. Body plus RF 24-105mm lens." },
                new Equipment { Id = 3, ImagePath = "/images/equipment/gopro-hero12.jpg", Name = "GoPro HERO12 Black", Brand = "GoPro", CategoryId = 1, PricePerDay = 350, CreatedAt = seedDate,
                    Description = "Waterproof action camera with 5.3K video and stabilization. Includes chest mount and extra battery." },
                new Equipment { Id = 4, ImagePath = "/images/equipment/macbook-pro-14.jpg", Name = "MacBook Pro 14\" M3", Brand = "Apple", CategoryId = 2, PricePerDay = 800, CreatedAt = seedDate,
                    Description = "M3 chip, 16GB RAM, 512GB SSD. Ideal for video editing and design work. Charger included." },
                new Equipment { Id = 5, ImagePath = "/images/equipment/dell-xps-15.jpg", Name = "Dell XPS 15", Brand = "Dell", CategoryId = 2, PricePerDay = 600, CreatedAt = seedDate,
                    Description = "Intel Core i7, 16GB RAM, 15.6\" OLED screen. A reliable laptop for presentations and office work." },
                new Equipment { Id = 6, ImagePath = "/images/equipment/epson-4k-projector.jpg", Name = "Epson EH-TW7100 4K", Brand = "Epson", CategoryId = 3, PricePerDay = 700, CreatedAt = seedDate,
                    Description = "4K PRO-UHD home cinema projector, 3000 lumens. Includes HDMI cable and remote control." },
                new Equipment { Id = 7, ImagePath = "/images/equipment/benq-business-projector.jpg", Name = "BenQ MW560 Business Projector", Brand = "BenQ", CategoryId = 3, PricePerDay = 400, CreatedAt = seedDate,
                    Description = "Bright 4000-lumen projector for meeting rooms and classrooms. Comes with a 100\" tripod screen." },
                new Equipment { Id = 8, ImagePath = "/images/equipment/godox-sl60w.jpg", Name = "Godox SL60W LED Light Kit", Brand = "Godox", CategoryId = 4, PricePerDay = 300, CreatedAt = seedDate,
                    Description = "Two 60W daylight LED lights with softboxes and light stands. Perfect for interviews and product shots." },
                new Equipment { Id = 9, ImagePath = "/images/equipment/manfrotto-tripod.jpg", Name = "Manfrotto 190X Tripod", Brand = "Manfrotto", CategoryId = 4, PricePerDay = 150, CreatedAt = seedDate, IsUnderMaintenance = true,
                    Description = "Aluminium tripod with 3-way head, holds up to 7kg. Stable for photo and video." },
                new Equipment { Id = 10, ImagePath = "/images/equipment/trek-mountain-bike.jpg", Name = "Trek Marlin 5 Mountain Bike", Brand = "Trek", CategoryId = 5, PricePerDay = 250, CreatedAt = seedDate,
                    Description = "Hardtail mountain bike, size M, 21 speeds. Helmet and lock included." },
                new Equipment { Id = 11, ImagePath = "/images/equipment/camping-tent.jpg", Name = "Coleman 4-Person Camping Tent", Brand = "Coleman", CategoryId = 5, PricePerDay = 200, CreatedAt = seedDate,
                    Description = "Weatherproof dome tent for four people, sets up in 10 minutes. Includes carry bag and pegs." }
            );
        }
    }
}

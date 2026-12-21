# GearHub: equipment rental website

GearHub is a small website for renting equipment by the day: cameras, laptops, projectors, photography gear and sports gear.
Visitors can browse the catalog. Customers create an account and book items for 1 to 30 days. The Admin manages the equipment and the bookings.

Built with **ASP.NET Core MVC** and **ASP.NET Core Identity**, with SQL Server and Entity Framework Core.

---

## 1. Features

| Who | What they can do |
|---|---|
| **Visitor** (not logged in) | See the home page with live numbers, browse the full catalog, filter it, open any item, try the price calculator |
| **User** (customer) | Everything a visitor can do, plus book an item, see and cancel their bookings, and manage their profile |
| **Admin** | Dashboard, the Equipment page (add, edit, delete), all bookings (end a booking early), and their own profile |

Main features:

- **Register, log in, log out** with ASP.NET Core Identity. Passwords are hashed by Identity.
- **Two roles: Admin and User.** One Admin account is created automatically. Every new account gets the User role.
- **A home page for each role:**
  - Visitors get a landing page.
  - Users get their active bookings and the available items.
  - The Admin gets a dashboard with live numbers, items due back soon, items in maintenance and the latest bookings.
- **Equipment CRUD (Admin)**, with a photo uploaded from the computer (JPG, PNG or WEBP, up to 2 MB).
- **Bookings:**
  - A User books an item for N days, starting today. The end date is saved, for example 21 Dec + 2 days = 23 Dec.
  - 7 days or more get 10% off.
  - A booked item shows "Booked by *name* for N days" to logged-in people.
  - Visitors only see "Booked for N days", for privacy.
- **Live availability:**
  - Every number on the site is calculated from the database, for example "11 items" and "2 of 3 cameras available".
  - Adding an item or booking one changes the numbers right away.
- **Profiles:** photo, phone, address, gender, date of birth and bio. There are pages to view the profile, edit it and change the password. Clicking the photo in the navbar opens the profile.
- **One design for all pages**, which works on phones, tablets and computers.

---

## 2. Requirements and how they are met

| Requirement | Where it is done |
|---|---|
| Login and registration with ASP.NET Core Identity | `Controllers/AccountController.cs` uses `UserManager` and `SignInManager`. Views are in `Views/Account/` |
| Logout and password security | Logout is a POST form with an anti-forgery token. Password rules are in `Program.cs` (8+ characters, a number, a lowercase letter) |
| Two roles, a seeded Admin, new users get "User" | `Data/DbSeeder.cs` creates the roles and the Admin when the app starts. `AccountController.Register` adds the User role |
| Admin has full CRUD | `EquipmentController`: `Create`, `Edit`, `Delete` and `Manage` all have `[Authorize(Roles = "Admin")]` |
| User can only view, with no edit or delete | Users see no edit or delete buttons, **and** the server blocks them: a User opening `/Equipment/Create` gets "Access denied" |
| Pages protected on the server | `[Authorize]` on `EquipmentController`, `BookingsController` and `ProfileController`. `[Authorize(Roles = "Admin")]` and `[Authorize(Roles = "User")]` on each action. `[AllowAnonymous]` only on the catalog and details pages |
| `User.IsInRole("Admin")` | `HomeController.Index` picks the dashboard or the user home with it. The navbar (`_Layout.cshtml`) and several views use it to show the right links |
| A home page for each role | `Views/Home/Landing.cshtml`, `UserHome.cshtml` and `AdminDashboard.cshtml` |
| Consistent CSS | `wwwroot/css/site.css`: one design system (colors, font, buttons, cards, tables, forms) used by every page |
| JavaScript feature 1: **form validation** | Day counter check (1–30) on the booking slip. Photo type and size check. Required fields, phone, email and matching passwords use ASP.NET client validation (`_ValidationScriptsPartial`) |
| JavaScript feature 2: **dynamic content without a page refresh** | The catalog filter by category and search, with a live "Showing X of Y". The price calculator updates the return date, discount and total as you change the days. Photo preview |
| CRUD for an entity | **Equipment** (create, read, update, delete). Bookings are also created, read and ended |

All JavaScript is in **`wwwroot/js/site.js`**, with comments.

---

## 3. Technologies and versions

| | Version |
|---|---|
| .NET | 9 (SDK 9.0.321, runtime 9.0.23) |
| ASP.NET Core MVC + Identity | 9.0 |
| Microsoft.EntityFrameworkCore.SqlServer | 9.0.23 |
| Microsoft.EntityFrameworkCore.Tools | 9.0.23 |
| Microsoft.AspNetCore.Identity.EntityFrameworkCore | 9.0.23 |
| Database | SQL Server |
| Front end | Bootstrap 5.3 (grid and mobile menu), Bootstrap Icons 1.11, Archivo font, plain JavaScript |

---

## 4. How to run it

**You need:** Visual Studio 2022 (or the .NET 9 SDK) and SQL Server.

1. **Check the connection string** in `GearHub _MVC/appsettings.json`:
   ```json
   "DefaultConnection": "Server=DESKTOP-TUFF1K3;Database=GearHubDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
   ```
   On another computer, change `Server=` to that computer's SQL Server name. For example, `Server=.` or `Server=(localdb)\\MSSQLLocalDB`.

2. **Create the database.** Use one of these:
   - In Visual Studio, open **Package Manager Console** and run:
     ```
     Update-Database
     ```
   - In a terminal, inside the `GearHub _MVC` project folder, run:
     ```powershell
     dotnet ef database update
     ```
   This creates every table and adds the 5 categories and 11 sample items.

3. **Set the Admin password (first time only).** `appsettings.Development.json` is not in the repository, because it holds the real password. In the `GearHub _MVC` folder, copy `appsettings.Development.example.json`, name the copy `appsettings.Development.json`, and put your own password in `SeedAdmin` → `Password`. The password needs 8+ characters, a number and a lowercase letter.

4. **Run the app.** Press **F5** in Visual Studio, or run `dotnet run`. It opens at `http://localhost:5029`.

5. **Log in as Admin.** The Admin account is created automatically the first time the app starts:
   - Email: `admin123@gearhub.com`
   - Password: in `appsettings.Development.json`, under `SeedAdmin` → `Password`.

   To try the User role, click **Create an account** and register a new account.

---

## 5. Project structure

```
GearHub _MVC/
├── Controllers/
│   ├── AccountController.cs     Register, Login, Logout, Access denied
│   ├── HomeController.cs        The 3 home pages (visitor, user, admin)
│   ├── EquipmentController.cs   Catalog, details, Admin equipment page, CRUD
│   ├── BookingsController.cs    Book, My bookings, cancel (User); All bookings, end (Admin)
│   └── ProfileController.cs     View profile, edit profile, change password
├── Models/                      Database entities
│   ├── ApplicationUser.cs       The Identity user + FullName, Address, Gender, DateOfBirth, photo, Bio
│   ├── Category.cs, Equipment.cs, Booking.cs
│   └── Pricing.cs               The price rules (1–30 days, 10% off from 7 days)
├── ViewModels/                  Form models with the validation rules
├── Data/
│   ├── ApplicationDbContext.cs  Tables, relationships, sample data
│   └── DbSeeder.cs              Creates the roles and the Admin account
├── Helpers/ImageHelper.cs       Checks, saves and deletes uploaded photos
├── Migrations/                  Database history (3 migrations)
├── Views/                       Razor pages (one folder per controller + Shared)
└── wwwroot/
    ├── css/site.css             The whole design
    ├── js/site.js               All the JavaScript
    ├── images/                  Sample photos (see images/CREDITS.md)
    └── uploads/                 Photos uploaded through the site
```

---

## 6. Database

| Table | Main columns | Relationship |
|---|---|---|
| **Categories** | Id, Name, Description, IconClass | One category has many equipment items. A category can't be deleted while it has items (Restrict) |
| **Equipment** | Id, Name, Brand, Description, PricePerDay, ImagePath, IsUnderMaintenance, CreatedAt, CategoryId | One item has many bookings. Deleting an item deletes its old bookings (Cascade) |
| **Bookings** | Id, EquipmentId, UserId, StartDate, Days, EndDate, TotalPrice, CreatedAt | Each booking belongs to one item and one user. A user with bookings can't be deleted (Restrict) |
| **AspNetUsers, AspNetRoles…** | Identity tables. `AspNetUsers` also has FullName, Address, Gender, DateOfBirth, ProfileImagePath and Bio | Users ↔ roles through `AspNetUserRoles` |

**Is an item available?** Nothing extra is stored for this. It is worked out from the data:
- **In maintenance:** `IsUnderMaintenance` is true.
- **Booked:** it has a booking whose `EndDate` is after today.
- **Available:** neither of the above.

Cancelling or ending a booking sets its `EndDate` to today, so the item becomes available again and the booking stays in the history.

---

## 7. Business rules

- A booking is 1 to 30 days and starts today. Return date = today + days.
- 7 days or more: 10% off the total. The server calculates the price (`Pricing.CalculateTotal`). The JavaScript calculator only shows a preview.
- An item can't be booked while it's booked or in maintenance.
- A User can only cancel their own bookings.
- An item can't be deleted while it is booked. The Admin must end the booking first.
- Registration needs a valid Egyptian mobile number (11 digits starting with 010, 011, 012 or 015), an address, a gender and an age of 16 or more. The profile photo and bio are optional.
- Each email can be used by one account only.

---

## 8. Testing

The full testing checklist, with results, is in **[docs/02-testing-checklist.md](docs/02-testing-checklist.md)**.

Screenshots are in [docs/screenshots](docs/screenshots).

---

## 9. Credits

- Equipment photos are from Unsplash. The list is in `wwwroot/images/CREDITS.md`.
- [Archivo](https://fonts.google.com/specimen/Archivo) font (SIL Open Font License) and [Bootstrap Icons](https://icons.getbootstrap.com/) (MIT).

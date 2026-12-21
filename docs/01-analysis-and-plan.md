# GearHub: Requirements Analysis and Project Plan

Status: **approved with changes (21 Dec 2026)**. Stage 1 (setup) is done.

## 0. Decisions you made (these override anything below)

| Topic | Decision |
|---|---|
| Team | You work **alone**. The two-student split (section 10) is dropped. |
| Language / currency | English only. Prices in **EGP**. |
| Database | Full SQL Server `DESKTOP-TUFF1K3`, database `GearHubDb`, Windows login. |
| Admin account | `admin123@gearhub.com`, seeded at startup (password still to choose). |
| Categories | Seeded only (no category CRUD). Full CRUD is on Equipment. |
| Images | Admin **uploads an image file from their device** (saved in `wwwroot/uploads`). No image URL field. |
| Daily rate | Removed as requested. What the price calculator uses instead is still open. |
| Bookings | **In scope.** A User can book an item for a number of days. The item then shows "Booked by <name> for N days". |
| Discount | 10% off for bookings of 7 days or more. |
| Namespace | `GearHub`. |
| Git | Repository created on branch `main`. |

---

## 1. What we found on your machine

| Item | Found | Meaning for us |
|---|---|---|
| .NET SDK | 9.0.321 | We target **.NET 9** (the project already does). |
| Project | Empty ASP.NET Core MVC template (`GearHub _MVC`) | Good starting point. No Identity or EF Core yet. |
| SQL Server | Full instance `MSSQLSERVER` (running) and `MSSQLLocalDB` | Either can host the database. |
| Root namespace | `GearHub__MVC` (the space in the folder name became `__`) | Works, but looks odd in code. We can change it to `GearHub`. |
| Git | Not a git repository | For two students, git + GitHub makes sharing work much easier. |

---

## 2. Project overview

**GearHub** is a website where a rental shop shows the equipment it rents out (cameras, laptops, projectors, photography gear, sports gear).

- **Admins** (shop staff) manage the catalog: add, edit and delete equipment.
- **Users** (customers) sign up, browse the catalog, filter by category, open an item's details, and estimate the rental cost with a price calculator.

Problem it solves: customers can see what is available and how much it will cost before they contact the shop, and staff keep one up-to-date catalog.

---

## 3. Requirements checklist (assignment to GearHub)

| Assignment requirement | How GearHub meets it |
|---|---|
| ASP.NET Core Identity: register, login, logout, password security | Custom `AccountController` with Register / Login / Logout views using `UserManager` and `SignInManager`. Identity hashes passwords. |
| Two roles: Admin and User | Both roles are created automatically at startup (seeding). |
| Seed one Admin account | Created at startup if it does not exist, and given the Admin role. |
| New registrations get the User role | `Register` action always calls `AddToRoleAsync(user, "User")`. The form has no role field, so nobody can pick Admin. |
| `[Authorize]` and `[Authorize(Roles = "Admin")]` | Catalog and Details need login; Create / Edit / Delete need Admin. |
| `User.IsInRole("Admin")` | Home page picks the Admin or User homepage; layout and views show admin buttons only to admins. |
| Admin has full CRUD | Create, Edit, Delete (with confirmation page) for Equipment. |
| User can only view | User sees catalog + details. Typing `/Equipment/Edit/1` returns Access Denied (server-side). |
| Role-tailored homepage | Admin: dashboard with counts (total items, available, rented, per category) and management links. User: welcome, featured available items, category shortcuts. |
| Consistent CSS on all pages | One custom design system in `site.css` (colors, fonts, cards, buttons, forms, tables, alerts). Bootstrap only for the grid. |
| JavaScript: at least 2 features | 1) **Category filtering + live search** on the catalog with a live result counter (no page refresh). 2) **Dynamic price calculator** on the Details page. 3) **Client-side form validation** on Equipment and Register forms (bonus third feature). |
| Basic CRUD on one entity | `Equipment`. |

---

## 4. Actors and roles

| Actor | Can do |
|---|---|
| Visitor (not logged in) | See the public landing page, Register, Login. Any protected page redirects to Login. |
| User | Everything a visitor can, plus: User homepage, catalog, filter/search, details, price calculator, Logout. |
| Admin | Everything a user can, plus: Admin dashboard, Create / Edit / Delete equipment. |

---

## 5. Functional requirements

1. A visitor can register with full name, email, password and password confirmation.
2. A registered person can log in and log out.
3. A new account always gets the **User** role.
4. After login, Admins land on the Admin dashboard and Users on the User homepage.
5. A logged-in person can browse all equipment as cards and filter them by category and by name without reloading.
6. A logged-in person can open an item's details and calculate a rental estimate.
7. An Admin can add, edit and delete equipment. Every change is saved to SQL Server.
8. Success and error messages appear after each Admin action ("Canon EOS R6 was added").
9. Invalid IDs or missing items show a friendly "Not found" page instead of crashing.

---

## 6. Business rules (proposed, please confirm)

- **BR1** Daily rate must be greater than 0 (e.g. between 1 and 100,000).
- **BR2** Every equipment item belongs to exactly one category.
- **BR3** Availability has three states: **Available**, **Rented**, **Under Maintenance**. Only "Available" items show the calculator as active.
- **BR4** Price calculator: rental days must be between 1 and 30. Total = days x daily rate. Optional discount: **10% off for 7 days or more** (needs your yes or no).
- **BR5** A category cannot be deleted while it still has equipment (Restrict delete).
- **BR6** The seeded Admin cannot be created through the Register page; there is no way to self-assign Admin.

---

## 7. Database design

Two tables of our own, plus the standard Identity tables (`AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`, ...) that EF Core creates for us.

```
Category (1) ──────< (many) Equipment
```

### Category
| Column | Type | Rules |
|---|---|---|
| Id | int | Primary key |
| Name | nvarchar(50) | Required, unique |
| Description | nvarchar(200) | Optional |
| IconClass | nvarchar(50) | Optional, an icon name used for nice category chips |

### Equipment
| Column | Type | Rules |
|---|---|---|
| Id | int | Primary key |
| Name | nvarchar(100) | Required |
| Brand | nvarchar(50) | Optional |
| Description | nvarchar(1000) | Required |
| DailyRate | decimal(10,2) | Required, > 0 |
| Status | int (enum `EquipmentStatus`) | Available / Rented / UnderMaintenance |
| ImageUrl | nvarchar(500) | Optional; a placeholder image is shown when empty |
| CategoryId | int | Foreign key to Category, **Restrict** on delete |
| CreatedAt | datetime2 | Set automatically when created |

### ApplicationUser (extends IdentityUser)
| Extra column | Type | Why |
|---|---|---|
| FullName | nvarchar(100) | So the homepage can say "Welcome, Sara" |

Seed data: 5 categories (Cameras, Laptops, Projectors, Photography Equipment, Sports Equipment) and about 10 sample equipment items, so the catalog looks real on first run.

---

## 8. MVC analysis

### Models
- `Category`, `Equipment`, `EquipmentStatus` (enum), `ApplicationUser`
- ViewModels: `RegisterViewModel`, `LoginViewModel`, `EquipmentFormViewModel` (Create/Edit form + category dropdown), `AdminDashboardViewModel`, `CatalogViewModel`

### Data
- `ApplicationDbContext` (inherits `IdentityDbContext<ApplicationUser>`)
- `DbSeeder` (creates roles, the Admin account, categories and sample equipment)

### Controllers
| Controller | Actions | Protection |
|---|---|---|
| `HomeController` | `Index` (landing / Admin dashboard / User home), `Error` | Public; picks view with `User.IsInRole("Admin")` |
| `AccountController` | `Register`, `Login`, `Logout`, `AccessDenied` | Public (Logout needs login) |
| `EquipmentController` | `Index`, `Details` | `[Authorize]` |
| | `Create`, `Edit`, `Delete`, `DeleteConfirmed` | `[Authorize(Roles = "Admin")]` |

### Views
- `Shared/_Layout` (responsive navbar that changes by role), `_Alerts` partial (success/error messages)
- `Home/Landing`, `Home/AdminDashboard`, `Home/UserHome`
- `Account/Register`, `Account/Login`, `Account/AccessDenied`
- `Equipment/Index` (card catalog for everyone, with admin buttons only for admins), `Details` (with calculator), `Create`, `Edit`, `Delete`, `NotFound`

### Folder structure (simple)
```
GearHub _MVC/
  Controllers/
  Data/            ApplicationDbContext.cs, DbSeeder.cs
  Migrations/      (generated by EF Core)
  Models/          entities + enum
  ViewModels/
  Views/
  wwwroot/css/site.css
  wwwroot/js/catalog.js, price-calculator.js, form-validation.js
```

---

## 9. Client-side view (User experience)

Since the User pages are what customers see, they get the most polish:

- **Landing page** (before login): hero section, the five categories, "how it works" in 3 steps, Register / Login buttons.
- **User homepage**: personal welcome, quick category tiles, "Available now" featured items, link to full catalog.
- **Catalog**: sticky filter bar with category chips and a search box, responsive card grid (1 column on phone, 2 on tablet, 3-4 on desktop), status badges (green Available, amber Rented, grey Maintenance), live "Showing 6 of 12 items" counter, friendly empty state when nothing matches.
- **Details**: large image, specs, status, and the price calculator card (choose dates or number of days, see the total update instantly, with the discount line when it applies).
- **Design identity**: dark navy + warm amber accent ("gear / workshop" feel), rounded cards with soft shadows, clear focus states for keyboard users, mobile hamburger menu.

---

## 10. Team split (fair and both technical)

| | Student 1: Backend and security | Student 2: Catalog, UI and JavaScript |
|---|---|---|
| Stage 1 | NuGet packages, connection string, DbContext | Clean up template, set up `site.css` design tokens and layout skeleton |
| Stage 2 | Models, relationships, migrations, seed data | Review models, prepare sample images / data |
| Stage 3 | Identity config, roles, Admin seed, Account controller | Style Login / Register / Access Denied pages |
| Stage 4 | `[Authorize]` rules, server validation, Admin dashboard data | Equipment CRUD controller + views |
| Stage 5 | Role-based homepage logic | Landing, User home, catalog, details designs; responsive navbar |
| Stage 6 | Server-side checks that match the JS rules | Category filter, price calculator, client validation |
| Stage 7 | Auth/authorization tests, README setup section | CRUD/UI/JS tests, README features section |

**Integration points:** the `Equipment` / `Category` models and `ApplicationDbContext` (Student 1 builds, Student 2 uses); `_Layout.cshtml` navbar (role links from Student 1, design from Student 2); homepages (role logic from Student 1, design from Student 2); validation rules (Data Annotations from Student 1 power Student 2's client validation).

**Equal contribution checklist:** each student owns at least one controller, at least 4 views, and at least one of the JS features or security features; each student can explain the whole request flow from browser to database and back.

---

## 11. Development roadmap

| Stage | Goal | How we verify before moving on |
|---|---|---|
| 1. Setup | Packages, connection string, DbContext, Identity wiring | App builds and runs; home page opens |
| 2. Database | Models, relationship, first migration, seed data | Tables and seed rows visible in SQL Server |
| 3. Auth and roles | Register, Login, Logout, role seeding, Admin account | Register a user and see the User role in `AspNetUserRoles`; log in as Admin |
| 4. CRUD | Equipment controller + views + authorization | Create/Edit/Delete change the database; User gets Access Denied on Edit/Delete URLs |
| 5. UI | Layout, homepages, styling, responsive | Check pages at phone, tablet and desktop widths |
| 6. JavaScript | Filtering, calculator, validation | Each feature tested in the browser |
| 7. Testing | Full test table from the brief, README | Every row tested for real, results written down |

---

## 12. Questions that need your answers

See the thread message; the same questions are listed there.

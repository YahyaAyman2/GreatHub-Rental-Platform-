# GearHub: the Views folder explained

This file explains **every file in `Views/`**, plus the code behind each page: the controller action that opens it, the model it receives, the CSS that styles it and the JavaScript that makes it interactive.

Read part 1 first. It explains the Razor features that every page uses, so the rest makes sense.

---

## Part 1: How a page is made (the basics)

### 1.1 The path of a request

```
Browser asks for /Equipment/Details/1
        │
        ▼
Routing (Program.cs: "{controller=Home}/{action=Index}/{id?}")
        │   controller = Equipment, action = Details, id = 1
        ▼
EquipmentController.Details(1)      ← reads the database with EF Core
        │   return View(item);      ← sends the item to the view (the "model")
        ▼
Views/Equipment/Details.cshtml      ← Razor turns C# + HTML into plain HTML
        │   placed inside Views/Shared/_Layout.cshtml (navbar + footer)
        ▼
HTML sent to the browser, then site.css styles it and site.js adds behaviour
```

**How ASP.NET finds the view:**
- `return View()` in `EquipmentController.Details` looks for `Views/Equipment/Details.cshtml`. The folder is the controller name, and the file is the action name.
- `return View("Landing", model)` asks for a view by name instead. `HomeController` does this to pick one of three home pages.

### 1.2 Razor syntax used in this project

| Syntax | Meaning | Example from the project |
|---|---|---|
| `@model Type` | The type of data this view receives from the controller | `@model Equipment` in `Details.cshtml` |
| `@Model.Something` | Print a value from that data. HTML is encoded automatically, so it is safe | `@Model.Name` |
| `@{ ... }` | A block of C# code (variables, small helpers) | `@{ var isAdmin = User.IsInRole("Admin"); }` |
| `@if`, `@foreach` | C# `if` and loops mixed with HTML | `@foreach (var item in Model) { ... }` |
| `@( ... )` | A C# expression inside HTML | `@(booking.Days == 1 ? "" : "s")` |
| `@* ... *@` | A Razor comment. It never reaches the browser | `@* The check-out slip *@` |
| `User` | The logged-in person | `User.Identity.IsAuthenticated`, `User.IsInRole("Admin")` |
| `ViewData["Title"]` | Sends the page title up to `_Layout`, which puts it in the `<title>` tag | `ViewData["Title"] = "Catalog";` |
| `ViewBag.Something` | Extra data from the controller besides the model | `ViewBag.Categories` (the filter buttons) |
| `TempData["Success"]` | A message that survives **one** redirect. It is used for "Saved!" alerts | Set in controllers, shown by `_Alerts.cshtml` |

### 1.3 Tag Helpers (the `asp-` attributes)

These are switched on in `_ViewImports.cshtml`. On the server, they turn into normal HTML.

| Tag Helper | What it does | Becomes |
|---|---|---|
| `asp-controller="Equipment" asp-action="Details" asp-route-id="5"` on `<a>` or `<form>` | Builds the correct URL from the routing rules | `href="/Equipment/Details/5"` |
| `asp-route-category="2"` | Adds a value that isn't part of the route as a query string | `/Equipment?category=2` |
| `asp-for="Email"` on `<input>` | Links the input to a ViewModel property. It sets `name`, `id`, `type` and the value, **and** the `data-val-*` validation rules taken from `[Required]`, `[EmailAddress]` and so on | `<input name="Email" type="email" data-val-required="...">` |
| `asp-for` on `<label>` | Uses the property's `[Display(Name = "...")]` as the label text | `<label for="Email">Email</label>` |
| `asp-items="Model.Categories"` on `<select>` | Fills the `<option>` list | One option for each category |
| `asp-validation-for="Email"` on `<span>` | The place where that field's error message appears | `<span data-valmsg-for="Email">` |
| `asp-validation-summary="ModelOnly"` | Shows errors that belong to no single field, such as "Invalid email or password." | A list of errors |
| `<form method="post">` | **Adds a hidden anti-forgery token automatically.** The controller checks it with `[ValidateAntiForgeryToken]` | `<input name="__RequestVerificationToken" type="hidden">` |
| `<partial name="_Card" model="item" />` | Puts another view (a "partial") inside this one | The card's HTML |
| `asp-append-version="true"` | Adds a version number to a CSS or JS link, so the browser loads the new file after a change | `site.css?v=Xyz` |

### 1.4 Three kinds of view files

- **Pages**, for example `Index.cshtml` and `Login.cshtml`: an action opens them with `return View(...)`.
- **Partials**, whose names start with `_`, for example `_Card.cshtml`: small pieces reused on several pages with `<partial>`. They are never opened by a URL.
- **Special files:** `_ViewImports`, `_ViewStart` and `_Layout`, explained in part 2.

### 1.5 Where the styles and scripts come from

| File | Role |
|---|---|
| `wwwroot/lib/bootstrap/` | Bootstrap 5: the grid (`row`, `col-md-6`), spacing (`mb-3`, `gap-2`), form controls and the mobile menu |
| `wwwroot/lib/bootstrap-icons/` | The icons: `<i class="bi bi-camera"></i>` |
| `wwwroot/css/site.css` | **Our own design.** Every class with a plain English name, like `item-card`, `status-tag`, `booking-slip` or `btn-yellow`, comes from here. The top of the file lists them by page |
| `wwwroot/js/site.js` | **Our own JavaScript**: filters, price calculator, photo preview and photo check |
| `wwwroot/lib/jquery-validation*` | Client-side form validation. It reads the `data-val-*` attributes made by `asp-for` |

---

## Part 2: The special files

### `Views/_ViewImports.cshtml`
Runs before **every** view. It adds the `using` lines, so views can write `Equipment` instead of `GearHub.Models.Equipment`, and it switches on the Tag Helpers:
```cshtml
@using GearHub
@using GearHub.Models
@using GearHub.ViewModels
@addTagHelper *, Microsoft.AspNetCore.Mvc.TagHelpers
```

### `Views/_ViewStart.cshtml`
Also runs before every page. It sets `Layout = "_Layout"`, so every page is placed inside `Shared/_Layout.cshtml`.

### `Views/Shared/_Layout.cshtml`: the frame around every page

What it contains, from top to bottom:

1. **A C# block at the top:**
   - It reads which controller and action are open (`ViewContext.RouteData`).
   - `Active("Equipment", "Index")` is a small function that returns `"active"` for the current page. That class underlines the matching navbar link.
   - `isLoggedIn` and `isAdmin` are worked out once and reused below.
2. **`<head>`:** the page title (`@ViewData["Title"] · GearHub`), Bootstrap CSS, Bootstrap Icons, `site.css`, and a *preload* of the Archivo font, so the text appears in the right font straight away.
3. **The "Skip to content" link** (`skip-link`). It is hidden until someone presses Tab, so keyboard users can jump past the menu.
4. **The navbar** (`<nav class="navbar navbar-expand-lg top-navbar">`):
   - **The logo** links to Home. The yellow tag shape is pure CSS (`logo-tag`).
   - **The ☰ button** (`navbar-toggler`) appears on small screens. Bootstrap's JavaScript opens and closes `#mainMenu` through `data-bs-toggle="collapse"`.
   - **The links depend on who is logged in**, using `isLoggedIn`, `isAdmin` and `User.IsInRole("User")`:

     | Visitor | User | Admin |
     |---|---|---|
     | Catalog | Home, Catalog, My bookings, My profile | Dashboard, Equipment, Add equipment, All bookings, My profile |

     Hiding a link is only for convenience. **The real protection is `[Authorize]` on the controllers.** Typing the address of a page you're not allowed to see still gets you "Access denied".
   - `<partial name="_LoginPartial" />` adds the right side (photo, name, Log out).
5. **`<main id="main">`:**
   - If `TempData` holds a message, `_Alerts` shows it.
   - `@RenderBody()` is **where each page's own content goes**.
6. **The footer:** the logo, a short line, and links. Its Catalog/Equipment and Log in/My profile links change with the role, the same way as the navbar.
7. **Scripts at the end of `<body>`**, loaded last so the page shows faster:
   - jQuery, the Bootstrap bundle (for the mobile menu and closing alerts) and `site.js`.
   - `@await RenderSectionAsync("Scripts", required: false)` is where pages with forms add `_ValidationScriptsPartial`.

### `Views/Shared/_LoginPartial.cshtml`: the right side of the navbar
- `@inject UserManager<ApplicationUser> UserManager` asks ASP.NET for the Identity service, so the view can load the full user (`GetUserAsync(User)`) and read their `FullName` and photo.
- **First name only:** `FullName.Trim().Split(' ')[0]` takes "Yahya Ayman" and gives "Yahya".
- **The photo is a link to My profile** (`<a class="profile-photo-link" asp-controller="Profile">`). With no photo, a yellow circle shows the first letter (`navbar-photo-letter`). The yellow ring on hover comes from `.profile-photo-link:hover` in `site.css`.
- **The Admin label:** `@if (User.IsInRole("Admin")) { <span class="admin-label">Admin</span> }`.
- **Log out is a `<form method="post">`, not a link.** Logging out changes something, so it must be a POST with the anti-forgery token. Otherwise, another site could log you out with a hidden link.
- **For visitors:** "Log in" and "Create an account".

### `Views/Shared/_Alerts.cshtml`: the green and red messages
- A controller does `TempData["Success"] = "Booked! ..."` and then redirects. On the next page, the layout includes this partial.
- `TempData["Success"] is string success` reads the message (it is then deleted automatically) and shows a green `message-success` box. `TempData["Error"]` gives a red box.
- The × button uses Bootstrap's `data-bs-dismiss="alert"`.

### `Views/Shared/_ValidationScriptsPartial.cshtml`
Loads jQuery Validation and jQuery Validation Unobtrusive. Pages with forms add it in `@section Scripts`.
- These scripts read the `data-val-*` attributes and show errors **before** the form is sent.
- Those attributes come from the ViewModel's `[Required]`, `[StringLength]`, `[RegularExpression]`, `[Compare]` and `[Range]`.

### `Views/Shared/NotFound.cshtml`
- The friendly "We couldn't find that item" page.
- `EquipmentController.ItemNotFound()` sets the status to 404 and returns this view when an id is wrong (for example `/Equipment/Details/999`).
- It reuses the paper tag look (`status-tag status-maintenance`) for "Not on the shelf".

### `Views/Shared/Error.cshtml`
- Shown by `HomeController.Error` when the app crashes outside Development mode.
- `@model ErrorViewModel` holds a `RequestId`, which is printed so the error can be found in the logs.

---

## Part 3: Home pages (`Views/Home/`)

**Controller:** `HomeController.Index()` is the only page action, and it decides **which of the 3 views** to show:

```csharp
if (!User.Identity.IsAuthenticated) return View("Landing", model);     // visitor
if (User.IsInRole("Admin"))         return View("AdminDashboard", model);
return View("UserHome", model);                                         // customer
```

**Models:** the three classes in `ViewModels/HomeViewModels.cs`.
- A **ViewModel** is a class made only to carry exactly what one page needs.
- Every number is **counted from the database each time the page opens**, so adding or booking an item changes them at once.
- Helper methods in the controller:
  - `LoadEquipmentAsync` loads every item with its category and active booking.
  - `SummarizeCategoriesAsync` builds "x of y available" for each category.
  - `FirstNameOf` gets the first name.

### `Landing.cshtml` (visitors), `@model LandingViewModel`
| Section | What it shows | Where the data comes from |
|---|---|---|
| Hero | Headline, "Browse the catalog" and "Create a free account" buttons, the gear photo | Text, and `wwwroot/images/site/hero-gear.jpg` |
| Hero facts | **items to rent**, **available today**, **lowest daily price** | `Model.TotalItems`, `Model.AvailableNow`, `Model.LowestPrice` (formatted with `Pricing.Format`) |
| What you can rent | One tile for each category: icon, name, "2 of 3 available". Each tile opens `/Equipment?category=ID` | `Model.Categories` (a list of `CategorySummary`) |
| How renting works | 3 numbered steps. The numbers come from CSS (`counter` in `.how-step`), because it really is a sequence | Text |
| Available today | Up to 4 available items as cards (`_Card` partial) | `Model.AvailableItems` |
| Call to action | Yellow band with "Create a free account" | Text |

### `UserHome.cshtml` (customers), `@model UserHomeViewModel`
- **"Welcome back, First name"**, and "You have N items out."
- **Your active bookings:** one small slip (`booking-mini-card`) for each active booking, with a photo, a link to the item, the return date and total, and "**N days left**":
  - The days left are worked out in the view with `(b.EndDate - today).Days`.
  - The `soon` class turns it orange when 1 day or less is left.
  - If there are none, an empty-state box (`empty-box`) with a button.
- **Browse by category:** the same tiles as the landing page.
- **Available today:** up to 4 cards.

### `AdminDashboard.cshtml` (Admin), `@model AdminDashboardViewModel`
- **6 number tiles** (`number-tiles`): Items, Available, Booked, In maintenance, Customers, Bookings this month. The colored dots match the status tag colors.
- **Due back soonest:** active bookings ordered by `EndDate`, with the customer's name and phone, and "Tomorrow" or "In N days".
- **In maintenance:** each such item, with an Edit button.
- **Latest bookings:** the 5 newest, with the total.

---

## Part 4: Account pages (`Views/Account/`)

**Controller:** `AccountController`. It uses Identity's `UserManager` (create users, add roles) and `SignInManager` (log in and out, cookies).

### `Register.cshtml`, `@model RegisterViewModel`
- **Layout:** split screen (`login-page`), with a photo on the left and the form on the right. On phones and tablets (below 992 px), the photo is hidden.
- **`enctype="multipart/form-data"`** on the form is **required** so the profile photo file is sent.
- **Fields:**
  - Full name, Email, Phone, Address, Gender (select), Date of birth (`type="date"`), Profile photo (optional, with a round live preview), Bio (optional), Password, Confirm password.
  - Each field is `label asp-for` + `input asp-for` + `span asp-validation-for`.
- **Validation rules live in `RegisterViewModel`:**
  - `[Required]` on the required fields.
  - `[RegularExpression("^01[0125][0-9]{8}$")]` for the phone.
  - `[Compare("Password")]` so the two passwords match.
  - `[MinimumAge(16)]`, a custom attribute in `ViewModels/MinimumAgeAttribute.cs`.

  The age rule is checked only on the server. All the others are checked in the browser **and** again on the server.
- **What happens on submit** (`AccountController.Register`, POST):
  1. If `ModelState.IsValid` is false, the same view is returned with the errors.
  2. `ImageHelper` checks the photo and saves it in `wwwroot/uploads/profiles`.
  3. `UserManager.CreateAsync(user, password)` saves the user. Identity **hashes** the password.
  4. `AddToRoleAsync(user, "User")`: every new account gets the User role.
  5. The user is signed in, a "Welcome" message is set in TempData, and they go to Home.
- **Errors like "Email is already taken"** come from Identity and appear in `asp-validation-summary`.

### `Login.cshtml`, `@model LoginViewModel`
- The same split-screen look.
- Fields: Email, Password, Remember me (a checkbox that keeps you logged in after closing the browser).
- **`<input asp-for="ReturnUrl" type="hidden" />`:** if you opened a protected page first, for example `/Bookings/My`, you were sent here with `?ReturnUrl=/Bookings/My`. After logging in, the controller sends you back there.
  - It only does this if `Url.IsLocalUrl` is true, which **stops someone sending you to another website** with a fake link.
- A wrong email or password shows "Invalid email or password." The message doesn't say which one was wrong, on purpose.

### `AccessDenied.cshtml`
- Shown when a logged-in person opens a page their role can't use, for example a User typing `/Equipment/Create`.
- The cookie settings in `Program.cs` (`AccessDeniedPath = "/Account/AccessDenied"`) send them here, and the action returns status **403**.

---

## Part 5: Equipment pages (`Views/Equipment/`)

**Controller:** `EquipmentController`.
- `[Authorize]` on the class means you must be logged in by default.
- `Index` and `Details` have `[AllowAnonymous]`, so visitors can browse.
- `Manage`, `Create`, `Edit` and `Delete` have `[Authorize(Roles = "Admin")]`.

**Model:** `Models/Equipment.cs`. Two helper properties are worked out in C#, not stored in the database (`[NotMapped]`):
```csharp
ActiveBooking => Bookings.FirstOrDefault(b => b.EndDate > DateTime.Today);  // who has it now
IsAvailable   => !IsUnderMaintenance && ActiveBooking == null;
```
The controller loads only the active bookings: `.Include(e => e.Bookings.Where(b => b.EndDate > today)).ThenInclude(b => b.User)`.

### Partials (the reusable pieces)

| File | Model | What it draws | Used on |
|---|---|---|---|
| `_StatusTag.cshtml` | `Equipment` | The **paper tag** with one of three states: green "Available", rust "Back on 22 Dec" (booked) or grey "In maintenance". The tag shape, with its hole, is CSS (`.status-tag`, `clip-path`) | Cards, details, delete, the Admin table |
| `_Image.cshtml` | `Equipment` | The item photo (`loading="lazy"`, so it loads only when it scrolls into view). With no photo, it shows the **category icon** and "No photo yet" | Cards, details, delete |
| `_Card.cshtml` | `Equipment` | One product card: photo + tag, category and brand, the name linking to Details, "With Sara for 2 days" if booked, and the price per day. Visitors see "Booked for 2 days", **without the name**, for privacy | Catalog, Landing, UserHome |
| `_Filters.cshtml` | `List<Equipment>` | The filter bar: an "All" button, one button per category with its count, the search box, and "Showing X of Y items". The categories come from `ViewBag.Categories` | Catalog and the Admin Equipment page |
| `_Form.cshtml` | `EquipmentFormViewModel` | All the fields of the equipment form, in two panels. On the left: name, brand, category, price, description and the maintenance checkbox. On the right: the photo with a **live preview box** (`#imagePreview`) | Create and Edit |

> `_Card` uses full paths (`~/Views/Equipment/_StatusTag.cshtml`) because it is also shown from `Views/Home`. A short name like `_StatusTag` would only be looked for in `Views/Home` and `Views/Shared`.

### `Index.cshtml`: the Catalog (visitors and Users)
- **Action:** `Index()`. An Admin is redirected to `Manage`. Everyone else gets the items list plus `ViewBag.Categories`.
- **Top:** "11 items, 9 available to book today", counted in the view with `Model.Count(e => e.IsAvailable)`. Visitors also see a "Create an account to book" button.
- **`<partial name="_Filters" />`:** the filter bar.
- **The grid** (`#catalogGrid`): one column for each item, holding a `_Card`. **Every column has two data attributes for JavaScript:**
  ```html
  <div data-category-id="1" data-search="sony alpha a7 iv sony cameras">
  ```
- **`#catalogNoResults`:** a hidden "No equipment matches" box with a **Clear filters** button. JavaScript shows it when nothing matches.
- **How the filtering works**, in `site.js` → `setUpCatalogFilters()`:
  1. Clicking a category button saves its `data-category-id` and sets `aria-pressed="true"` on it. The CSS turns pressed buttons dark.
  2. Typing in the search box runs on every key press (the `input` event).
  3. `applyFilters()` loops over the items and hides (`item.hidden = true`) those whose category or `data-search` text doesn't match. Then it updates "Showing X of Y".
  4. If the URL has `?category=2`, for example from a tile on the home page, that button is selected when the page opens.

  **Nothing is reloaded from the server.** All the items are already on the page, and JavaScript only hides and shows them.

### `Manage.cshtml`: the Admin's Equipment page
- **Action:** `Manage()`, Admin only. It loads the same data as the catalog.
- **Top:** "11 items: 9 available, 1 booked, 1 in maintenance", and an "Add equipment" button.
- **The same `_Filters` bar**, and the same JavaScript.
- **A table** (`data-table`) instead of cards: item (thumbnail, name, brand), category, price, status tag, **Booked by** (customer name, days and return date), and Edit/Delete icon buttons.
  - The rows (`<tr>`) carry the same `data-category-id` and `data-search` as the catalog cards, so one JavaScript function works for both pages.
- **On phones and tablets** (below 992 px), the CSS turns every row into a small card. `thead` is hidden, and each cell shows its column name from its `data-label`, for example `<td data-label="Price">`, through `td::before { content: attr(data-label) }`.

### `Details.cshtml`: one item and the check-out slip
- **Action:** `Details(id)`. Anyone can open it. A wrong id shows `NotFound` (404).
- **Left column:** a large photo with the tag, "About this item", and a spec list (`<dl class="item-specs">`) with Category, Brand, Price and Discount.
- **Right column: the check-out slip** (`#checkoutSlip`, styled like a paper receipt with a scalloped top edge, `.booking-slip`). What it shows depends on the item and the visitor:

  | Situation | What the slip shows |
  |---|---|
  | The item is booked | "Booked by *Name* for N days, from … to …". Visitors see it without the name |
  | In maintenance | "In maintenance. This item is being checked…" |
  | A User or a visitor, and the item is available | **The booking form and calculator**: − / + day counter, Starts, Return by, price × days, the discount line, Total. Users get **Book now**; visitors get **Log in to book** |
  | The Admin | "Available. Customers can book this item from this page." plus Edit and Delete buttons |

- **The booking form** posts to `BookingsController.Create` with `equipmentId` and `days`.
- **The numbers JavaScript needs are written into the HTML by Razor:**
  ```html
  <div id="checkoutSlip" data-price-per-day="950.00" data-discount-from="7" data-discount-rate="0.10">
  ```
  `CultureInfo.InvariantCulture` makes sure the price is written as `950.00`, with a dot, which JavaScript can read.
- **The calculator**, in `site.js` → `setUpPriceCalculator()`:
  - **Buttons:** − and + change the days, kept between 1 and 30.
  - **Recalculating:** every change runs `updateSlip()`:
    - return date = today + days;
    - subtotal = price × days;
    - if days ≥ 7, a discount = 10% of the subtotal;
    - total = subtotal − discount, rounded to 2 decimals.

    These are the same rules as `Models/Pricing.cs`.
  - **Wrong input:** "Choose between 1 and 30 days." appears, and the form is not sent.
  - **Visitors:** pressing Enter doesn't send the form (`data-guest="true"`).
  - **The server has the final word:** `BookingsController.Create` checks the days again and calculates the real price with `Pricing.CalculateTotal`. JavaScript only shows a preview.

### `Create.cshtml` and `Edit.cshtml`
- **Model:** `EquipmentFormViewModel`. It is a separate class from the `Equipment` entity because the form needs extra things:
  - `IFormFile ImageFile`: the uploaded file.
  - `List<SelectListItem> Categories`: for the dropdown.
  - `ExistingImagePath`: so Edit can show the current photo.
- Both pages are the same frame around `<partial name="_Form" />`:
  - **Create** posts to `Create`, and its back and Cancel links go to the Equipment page.
  - **Edit** also sends `<input type="hidden" asp-for="Id" />`, and the controller checks that it matches the id in the URL.
- **`enctype="multipart/form-data"`** is needed so the photo is sent.
- **Photo preview and check**, in `site.js` → `setUpPhotoInputs()`:
  - The file input has `data-preview="imagePreview"`.
  - When a file is picked, JavaScript checks its type (JPG, PNG or WEBP) and size (2 MB or less). A wrong file is cleared and a message is shown.
  - Otherwise, `URL.createObjectURL(file)` makes a temporary link to the file on your own computer, and an `<img>` shows it **before anything is uploaded**.
- **On save:**
  - The controller checks everything again, including `ImageHelper.Validate` and that the category exists.
  - It saves the file with a random `Guid` name in `wwwroot/uploads`, then saves the row.
  - When a new photo replaces an old one, the old file is deleted.

### `Delete.cshtml`
- **Action:** `Delete(id)` GET shows this confirmation page. `DeleteConfirmed(id)` POST really deletes.
- It shows a small card of the item with its tag.
- **If the item is booked:** a red box ("Booked by … until …"), **no delete button**, and a link to All bookings. The controller also refuses on the server.
- **Otherwise:** a `<form method="post">` with **Delete item** and **Keep the item**. Deleting also removes the photo file and the old bookings (Cascade).

---

## Part 6: Bookings pages (`Views/Bookings/`)

**Controller:** `BookingsController`.
- `[Authorize]` on the class.
- `Create`, `My` and `Cancel` are for the **User** role.
- `Index` and `End` are for the **Admin** role.

### `My.cshtml`: "My bookings" (User), `@model List<Booking>`
- **Action:** `My()` loads only the current user's bookings (`b.UserId == the logged-in user's id`), newest first.
- **Top:** "1 active, 2 ended." A booking is active when `EndDate > today`.
- **A table** (`data-table`): Item, From, Return by, Days, Total, Status, and a **Cancel booking** button for active bookings.
- **The Status pill** is green "Active" (`booking-status-active`) or grey "Ended" (`booking-status-ended`).
- **Cancel** is a small `<form method="post">` with `onsubmit="return confirm('...')"`, the browser's own "Are you sure?" box.
  - The controller checks that **the booking belongs to this user** and sets `EndDate = today`.
  - The row stays in the history, and the item becomes available.
- **Empty state:** "You haven't booked anything yet", with a button.

### `Index.cshtml`: "All bookings" (Admin), `@model List<Booking>`
- **Action:** `Index()` loads every booking with its item and customer.
- The same table, plus a **Customer** column (name, email and phone) and an **End now** button for active bookings. The button posts to `End(id)`, which also sets `EndDate = today`.
- On phones and tablets, the rows become cards (the same CSS as the Admin Equipment page).

**Booking a new item** has no view of its own:
- The slip on `Details.cshtml` posts to `Create`.
- The controller checks: the item exists, days are 1–30, it is not in maintenance, and it is not already booked.
- It saves `StartDate = today`, `EndDate = today + days` and `TotalPrice = Pricing.CalculateTotal(...)`.
- Then it redirects to **My bookings** with the "Booked!" message.

---

## Part 7: Profile pages (`Views/Profile/`)

**Controller:** `ProfileController` with `[Authorize]`, so both roles can use it.
- **Every action uses the logged-in user** (`_userManager.GetUserAsync(User)`), never an id from the URL.
- So nobody can open or edit someone else's profile.

### `_ProfilePhoto.cshtml`, `@model ApplicationUser`
The user's photo as a large circle, or their first initial if there's no photo.

### `Index.cshtml`: "My profile", `@model ApplicationUser`
- **The profile card** (left): a dark band, then the photo, full name, email, a role badge ("Customer" in yellow or "Admin" in slate), the bio, and the **Edit profile** and **Change password** buttons.
- **Personal details:** phone, address, gender and date of birth.
  - The small helper `Show(value)` prints "Not added yet" for empty values.
  - A hint appears if details are missing (for example, an account made before these fields existed).
- **Recent bookings** (Users only, `@if (!isAdmin)`): the latest 5, from `ViewBag.RecentBookings`, with a "See all" link.

### `Edit.cshtml`: "Edit profile", `@model EditProfileViewModel`
- The same fields as Register, without the email and password.
- If there is a photo: a small preview and a **Remove my current photo** checkbox (`RemoveImage`).
- A **new photo** shows a round live preview (`#profilePreview`, the same JavaScript as the equipment form).
- **On save:** a replaced or removed photo's old file is deleted. Then `UserManager.UpdateAsync(user)` runs.

### `ChangePassword.cshtml`, `@model ChangePasswordViewModel`
- Current password, new password, and confirm new password (`[Compare]`).
- **On save:** `UserManager.ChangePasswordAsync` checks the current password. A wrong one gives "Incorrect password."
- Then `SignInManager.RefreshSignInAsync`, so you stay logged in.

---

## Part 8: The CSS design system (`wwwroot/css/site.css`)

The file is split into numbered sections. The main ideas:

| What | How |
|---|---|
| **Colors** | Written directly as `rgb(red, green, blue)`. The main ones: dark slate `rgb(27, 36, 48)` (text, navbar), paper `rgb(245, 246, 243)` (background), yellow `rgb(255, 200, 61)` (main buttons), green `rgb(31, 138, 91)` (available), rust `rgb(194, 65, 12)` (booked, delete), grey `rgb(107, 114, 128)` (maintenance), steel `rgb(91, 102, 117)` (soft text) |
| **Font** | Archivo, stored in `wwwroot/fonts/archivo-latin.woff2` with `@font-face`. Headings use a wider version of the same font (`font-stretch`) |
| **Buttons** | `btn-yellow` (yellow), `btn-white`, `btn-darkblue`, `btn-red` and `btn-red-outline`. They are built on Bootstrap's `.btn` by setting Bootstrap's own variables (`--bs-btn-bg` …) |
| **The status tag** (`status-tag`) | A small paper luggage tag: `clip-path` cuts the pointed end, and a radial mask makes the hole. Its color class (`status-available`, `-booked`, `-maintenance`) matches the item's state |
| **Cards** (`item-card`) | Photo on top, info below, price at the bottom |
| **The slip** (`booking-slip`) | A white receipt with a scalloped top edge made with `radial-gradient` |
| **Tables** (`data-table`) | Turn into stacked cards below 992 px, using `data-label` |
| **Responsive** | Bootstrap's grid (`col-12 col-sm-6 col-lg-4`) plus `@media` rules. The navbar folds into ☰ below 992 px |
| **Accessibility** | Visible focus outlines, the "Skip to content" link, `aria-label` on icon-only buttons, `aria-live` on "Showing X of Y", and `prefers-reduced-motion` (turns animations off for people who ask for that) |
| **`[hidden] { display: none !important; }`** | The last rule. When JavaScript sets `element.hidden = true`, the element always disappears, even if another rule gives it `display: flex` |

---

## Part 9: The JavaScript (`wwwroot/js/site.js`)

- It is one file, loaded on every page by `_Layout`.
- It starts when the page is ready (`DOMContentLoaded`) and runs three set-up functions.
- **Each one first checks that its HTML exists**, and stops quietly if it doesn't. That's why one file can serve every page.

| Function | Runs on | What it does |
|---|---|---|
| `setUpCatalogFilters()` | Catalog, Admin Equipment page | Category buttons, live search, "Showing X of Y", the "No results" box with Clear filters, and `?category=` from the URL |
| `setUpPriceCalculator()` | Item details (when the slip has the form) | − / + buttons, typing the days, the return date, subtotal, 10% discount and total, the "1 to 30 days" error, and stopping a wrong submit |
| `setUpPhotoInputs()` | Add/Edit equipment, Register, Edit profile | Checks the file type and size, then shows a preview without uploading |

The other form checks (required fields, email format, phone pattern, matching passwords) are **not** in `site.js`. They come from jQuery Validation reading the ViewModel rules, as described in part 2.

---

## Part 10: Which file to open when you want to change something

| I want to change… | Open |
|---|---|
| The navbar or footer links | `Views/Shared/_Layout.cshtml` |
| The photo, name or Log out at the top right | `Views/Shared/_LoginPartial.cshtml` |
| How a product card looks | `Views/Equipment/_Card.cshtml`, and `.item-card` in `site.css` |
| The Available / Booked / Maintenance tag | `Views/Equipment/_StatusTag.cshtml`, and `.status-tag` in `site.css` |
| The fields of the equipment form | `Views/Equipment/_Form.cshtml` + `ViewModels/EquipmentFormViewModel.cs` + `EquipmentController` (Create/Edit) |
| A field on Register or Edit profile | The view + `RegisterViewModel` / `EditProfileViewModel` + `Models/ApplicationUser.cs` (then add a migration) |
| The numbers on a home page | `HomeController` (where they are counted) + `ViewModels/HomeViewModels.cs` + the view |
| Price rules (max days, discount) | `Models/Pricing.cs`. The JavaScript reads the numbers from the page, so it updates by itself (only the "1 to 30" message and limits come from the `min`/`max` attributes, which also use `Pricing`) |
| Colors or fonts for the whole site | The variables at the top of `wwwroot/css/site.css` |
| Filter or calculator behaviour | `wwwroot/js/site.js` |
| Green or red messages after an action | `TempData["Success"]` / `TempData["Error"]` in the controller action |

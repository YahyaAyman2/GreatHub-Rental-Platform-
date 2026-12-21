# GearHub: testing checklist

Tested on **21 December 2026**, on .NET 9 and SQL Server (`GearHubDb`).

How each test was done:
- **Script:** an automated test that sends real requests to the running site and checks the database. The scripts are in `docs/tests/`.
- **Browser:** clicked through by hand in a browser, on phone (375 px), tablet (768 px) and desktop widths.

Every test below passed. The latest automated run was 8 + 30 + 20 + 5 + 13 checks, all passing.

You can also use this list as a demo script. Do the steps in order with a fresh browser.

---

## A. Accounts and roles (ASP.NET Core Identity)

| # | Steps | Expected result | How | Result |
|---|---|---|---|---|
| A1 | Start the app for the first time | Roles "Admin" and "User" and the Admin account are created | Script | ✅ |
| A2 | Log in as `admin123@gearhub.com` | Admin dashboard opens. The navbar shows an "Admin" label | Script | ✅ |
| A3 | Log in with a wrong password | "Invalid email or password." and you stay on the login page | Script | ✅ |
| A4 | Register with passwords that don't match | Error under Confirm password. No account is created | Script | ✅ |
| A5 | Register with a date of birth under 16 years | "You must be at least 16 years old." | Script | ✅ |
| A6 | Register with a bad phone number, for example `12345` | "Enter a valid mobile number" | Script | ✅ |
| A7 | Register correctly | You are logged in, the user home page opens, and the account has the **User** role | Script | ✅ |
| A8 | Register again with the same email | "already taken" error | Script | ✅ |
| A9 | Click Log out | Back to the visitor home page with "You have been logged out." | Script | ✅ |
| A10 | As a visitor, open `/Profile` | Sent to the login page | Script | ✅ |

## B. Role protection on the server

| # | Steps | Expected result | How | Result |
|---|---|---|---|---|
| B1 | As a User, open the catalog and an item | No Add, Edit or Delete buttons | Script | ✅ |
| B2 | As a User, type `/Equipment/Create` in the address bar | "Access denied" page | Script | ✅ |
| B3 | As a User, send a Delete request directly (not through a button) | Blocked by the server. The item is not deleted | Script | ✅ |
| B4 | As a visitor, open `/Equipment/Manage` | Sent to the login page | Script | ✅ |
| B5 | As the Admin, open `/Equipment` (the catalog) | Sent to the Admin **Equipment** page | Script | ✅ |
| B6 | Open `/Equipment/Details/999` | Friendly "not found" page (404) | Script | ✅ |

## C. Equipment CRUD (Admin)

| # | Steps | Expected result | How | Result |
|---|---|---|---|---|
| C1 | Add equipment with empty fields and price 0 | Error messages. Nothing is saved | Script + Browser | ✅ |
| C2 | Add equipment with a PDF as the photo | "Only JPG, PNG or WEBP images are allowed." | Script + Browser | ✅ |
| C3 | Add equipment correctly with a photo | A new row in the database. The photo is saved in `wwwroot/uploads` and shown on the site | Script | ✅ |
| C4 | Edit the item (name and price) | The database is updated, and the photo is kept | Script | ✅ |
| C5 | Try to delete an item that is booked right now | Refused: "End the booking first." | Script | ✅ |
| C6 | Delete an item that is not booked | The row, its old bookings and its photo file are removed | Script | ✅ |

## D. Bookings

| # | Steps | Expected result | How | Result |
|---|---|---|---|---|
| D1 | As a User, book an item for 2 days | Saved with StartDate = today and EndDate = today + 2. Total = price × 2 | Script | ✅ |
| D2 | Open that item again | "Booked by *name* for 2 days", and the tag says "Back on …" | Script | ✅ |
| D3 | Another user tries to book the same item | Refused: already booked | Script | ✅ |
| D4 | Book for 31 days by changing the form | Refused by the server | Script | ✅ |
| D5 | Book an item in maintenance | Refused | Script | ✅ |
| D6 | Book for 7 days (250 EGP/day) | 1,750 − 10% = **1,575 EGP** | Script | ✅ |
| D7 | A user tries to cancel someone else's booking | Blocked | Script | ✅ |
| D8 | A user cancels their own booking | EndDate becomes today, and the item is available again | Script | ✅ |
| D9 | The Admin opens All bookings and clicks "End now" | The booking ends today, and the item is available | Script | ✅ |

## E. Live numbers and visitors

| # | Steps | Expected result | How | Result |
|---|---|---|---|---|
| E1 | As the Admin, add a camera | The home page changes from 11 to 12 items, and "2 of 3 cameras" becomes "3 of 4" | Script | ✅ |
| E2 | A user books that camera | "Available today" goes down by 1 for everyone, including visitors | Script | ✅ |
| E3 | Delete the camera | All numbers go back | Script | ✅ |
| E4 | As a visitor, open the catalog and an item | Both open without logging in. The item shows "Log in to book" | Script + Browser | ✅ |
| E5 | As a visitor, look at a booked item | "Booked for N days", without the customer's name | Script | ✅ |

## F. JavaScript (no page refresh)

| # | Steps | Expected result | How | Result |
|---|---|---|---|---|
| F1 | Catalog: click a category button | Only that category shows, for example "Showing 3 of 12 items" | Browser | ✅ |
| F2 | Catalog: type `epson` in the search box | One item shows while you type | Browser | ✅ |
| F3 | Type something that matches nothing, then click "Clear filters" | A "No equipment matches" message, then all items come back | Browser | ✅ |
| F4 | Click a category tile on the home page | The catalog opens with that category already selected | Browser | ✅ |
| F5 | Item page: click + twice | 3 days, the return date moves 3 days ahead, and the total = price × 3 | Browser | ✅ |
| F6 | Type 8 days | The "10% off" line appears. For 950 EGP: 7,600 − 760 = **6,840 EGP** | Browser | ✅ |
| F7 | Type 80 days | "Choose between 1 and 30 days." The form is not sent | Browser | ✅ |
| F8 | Add equipment: choose a photo | A preview shows before saving | Browser | ✅ |
| F9 | Choose a PDF or a photo over 2 MB | A message appears and the file is cleared | Browser | ✅ |
| F10 | Submit Register with empty fields | Error messages appear before anything is sent (client validation) | Browser | ✅ |

## G. Profile

| # | Steps | Expected result | How | Result |
|---|---|---|---|---|
| G1 | Click your photo in the navbar | My profile opens | Script + Browser | ✅ |
| G2 | Edit the profile, remove the photo, save | Changes are saved, and the old photo file is deleted | Script | ✅ |
| G3 | Upload a new profile photo | Shown on the profile and in the navbar, next to the first name | Script | ✅ |
| G4 | Change password with a wrong current password | "Incorrect password." | Script | ✅ |
| G5 | Change password correctly, log out, log in with the new one | Works | Script | ✅ |

## H. Design and screen sizes

| # | Steps | Expected result | How | Result |
|---|---|---|---|---|
| H1 | Open every page as a visitor, a User and the Admin | Every page loads, with no errors | Script (all pages) | ✅ |
| H2 | Phone width (375 px) | The menu folds into ☰, cards stack, and tables turn into cards | Browser | ✅ |
| H3 | Tablet width (768 px) | The layout fits with no sideways scrolling | Browser | ✅ |
| H4 | Desktop | Same colors, font, buttons and cards on every page | Browser | ✅ |

---

## Running the automated tests yourself (optional)

They need Python 3 with the `requests` package (`pip install requests`), and `sqlcmd`.

1. Start the app (F5 in Visual Studio, at `http://localhost:5029`).
2. In the `docs/tests` folder, run:

```powershell
python stage4_test.py
```

The other scripts are `profile_test.py`, `phone_test.py`, `counts_test.py` and `stage3-test.ps1`. Each one creates its own `@test.local` accounts and test items, and deletes them when it finishes.

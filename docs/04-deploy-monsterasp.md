# Put GearHub online for free (MonsterASP.NET)

The free plan costs nothing and needs no credit card. It gives you 1 website and 1 SQL Server database, and the site gets a free address like `gearhub.runasp.net`.

The project is already prepared for it:
- On its first start, the app **creates all the tables by itself** (`Database.MigrateAsync()` in `Program.cs`). You don't have to run `Update-Database` on the server.
- It also creates the 5 categories, the 11 sample items, the roles and the Admin account.
- `appsettings.Production.json` holds the live settings (database + Admin password). It is **git-ignored**, so it is never uploaded to GitHub.

---

## Step 1: Create the free account

1. Open https://www.monsterasp.net/ and click **Sign up / Free hosting**. Use any email you like.
2. Confirm your email, then log in to the **Control Panel**.

## Step 2: Create the website

1. In the Control Panel, click **Websites → Create website**.
2. Pick a name, for example `gearhub`. Your address becomes `https://gearhub.runasp.net` (or similar).
3. Choose **.NET 9** if it asks for a version.

## Step 3: Create the database

1. Click **Databases → Create database → MSSQL**.
2. When it's created, open it and copy the **connection string**. If it shows two, copy the **local / internal** one: the website uses that one.

## Step 4: Paste the connection string into the project

1. In Visual Studio, open `appsettings.Production.json` (it's in the `GearHub _MVC` folder, next to `appsettings.json`).
2. Replace `PASTE-THE-MONSTERASP-CONNECTION-STRING-HERE` with the connection string you copied. Keep the quotes around it.
3. Add `TrustServerCertificate=True;` at the end of the string if it isn't there.
4. Save. The Admin email and password are already in this file (the same as on your computer).

## Step 5: Download the publish profile

1. In the Control Panel, open your website → **Deploy** (or **Visual Studio / WebDeploy**).
2. Turn **WebDeploy on**, then click **Download publish profile**. You get a `.publishSettings` file.

## Step 6: Publish from Visual Studio

1. **Stop the app** in Visual Studio if it's running.
2. In Solution Explorer, right-click the **GearHub _MVC** project → **Publish**.
3. Click **Add a publish profile** → **Import Profile** → choose the `.publishSettings` file → **Finish**.
4. Click **Publish**. Visual Studio builds the project and uploads it (this takes a minute or two).
5. When it finishes, it opens your site. The first page load is slower, because the app is creating the database.

## Step 7: Check it

- The home page shows the 11 items.
- Log in as `admin123@gearhub.com` with your Admin password.
- Register a test customer and book something.
- As Admin, add an item with a photo.

---

## If something goes wrong

| Problem | Fix |
|---|---|
| **HTTP 500 / "An error occurred"** right away | Usually the connection string. Check Step 4, then publish again. |
| You want to see the real error | In the Control Panel, open the website's **log files** (stdout logs), or temporarily set the environment variable `ASPNETCORE_ENVIRONMENT=Development` in the panel. Set it back afterwards. |
| The Admin can't log in | The password in `appsettings.Production.json` must have 8+ characters, a number and a lowercase letter. |
| Photos you uploaded on your PC don't appear online | Normal: the online site has its own empty database and its own `uploads` folder. Add the items again online. |
| You changed the code | Just click **Publish** again. The online database and its data stay. |

## Good to know

- The free plan is for learning and personal projects, which fits a university project.
- The online database is separate from `GearHubDb` on your computer. Accounts and bookings made on one don't appear on the other.
- Never paste the connection string or the Admin password into GitHub, the README or chat.

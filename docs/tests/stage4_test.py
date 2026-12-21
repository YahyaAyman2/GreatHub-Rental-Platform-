import base64, json, os, re, subprocess, sys, time
from datetime import date, timedelta
import requests

BASE = "http://localhost:5029"
PROJ = r"C:\Users\ENG Yahya Ayman\Desktop\EF\GearHub _MVC\GearHub _MVC"
cfg = json.load(open(os.path.join(PROJ, "appsettings.Development.json"), encoding="utf-8-sig"))["SeedAdmin"]
PNG = base64.b64decode("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==")
results = []

def check(name, ok, extra=""):
    results.append(ok)
    print(f"{name:<62} {'PASS' if ok else 'FAIL'} {extra}")

def sql(q):
    out = subprocess.run(["sqlcmd", "-S", "DESKTOP-TUFF1K3", "-E", "-C", "-I", "-d", "GearHubDb", "-h", "-1", "-W",
                          "-Q", "SET NOCOUNT ON; " + q], capture_output=True, text=True).stdout
    return [l.strip() for l in out.splitlines() if l.strip()]

def token(s, path):
    html = s.get(BASE + path).text
    return re.search(r'name="__RequestVerificationToken" type="hidden" value="([^"]+)"', html).group(1)

def post(s, path, data, files=None, form_page=None, **kw):
    data = dict(data)
    data["__RequestVerificationToken"] = token(s, form_page or path)
    return s.post(BASE + path, data=data, files=files, **kw)

def login(email, pw):
    s = requests.Session()
    post(s, "/Account/Login", {"Email": email, "Password": pw, "RememberMe": "false"})
    return s

today = date.today()

# ---- Anonymous ----
anon = requests.Session()
r = anon.get(BASE + "/Equipment", allow_redirects=False)
check("Anonymous /Equipment is open (public catalog)", r.status_code == 200 and "Catalog" in r.text)

# ---- Admin CRUD ----
admin = login(cfg["Email"], cfg["Password"])
before = int(sql("SELECT COUNT(*) FROM Equipment")[0])

r = post(admin, "/Equipment/Create", {"Name": "", "Description": "short", "PricePerDay": "0", "CategoryId": ""})
check("Invalid create shows validation errors", "Please enter a name." in r.text and "Price must be between" in r.text)
check("Invalid create saved nothing", int(sql("SELECT COUNT(*) FROM Equipment")[0]) == before)

r = post(admin, "/Equipment/Create", {"Name": "Test Drone", "Description": "A small drone used for automated testing.", "PricePerDay": "300", "CategoryId": "1"},
         files={"ImageFile": ("notes.txt", b"hello", "text/plain")})
check("Non-image upload rejected", "Only JPG, PNG or WEBP images are allowed." in r.text)

r = post(admin, "/Equipment/Create", {"Name": "Test Drone", "Brand": "DJI", "Description": "A small drone used for automated testing.", "PricePerDay": "300", "CategoryId": "1"},
         files={"ImageFile": ("drone.png", PNG, "image/png")})
new_id = int(sql("SELECT MAX(Id) FROM Equipment")[0])
img = sql(f"SELECT ImagePath FROM Equipment WHERE Id={new_id}")[0]
check("Admin create saves row in database", int(sql("SELECT COUNT(*) FROM Equipment")[0]) == before + 1 and "was added" in r.text)
check("Uploaded image saved to wwwroot/uploads", img.startswith("/uploads/") and os.path.exists(os.path.join(PROJ, "wwwroot", img.lstrip("/").replace("/", "\\"))))
check("Uploaded image is served by the site", requests.get(BASE + img).status_code == 200)

r = post(admin, f"/Equipment/Edit/{new_id}", {"Id": str(new_id), "Name": "Test Drone Pro", "Brand": "DJI", "Description": "A small drone used for automated testing.", "PricePerDay": "500", "CategoryId": "1"})
row = sql(f"SELECT Name + '|' + CAST(PricePerDay AS varchar) + '|' + ISNULL(ImagePath,'') FROM Equipment WHERE Id={new_id}")[0]
check("Admin edit updates database (name, price, keeps image)", row == f"Test Drone Pro|500.00|{img}", row)

r = admin.get(BASE + "/Equipment/Details/999999")
check("Missing id shows friendly 404", r.status_code == 404 and "find that item" in r.text)

# ---- User ----
email = f"stage4.user.{int(time.time())}@test.local"
user = requests.Session()
post(user, "/Account/Register", {"FullName": "Sara Tester", "Email": email, "Password": "testpass1", "ConfirmPassword": "testpass1", "PhoneNumber": "01012345678", "Address": "1 Test Street", "Gender": "Female", "DateOfBirth": "2000-01-01"})
r = user.get(BASE + "/Equipment")
check("User can view catalog", r.status_code == 200 and f"{before + 1} items" in r.text)
check("User sees no Add/Edit/Delete buttons", "Add equipment" not in r.text and ">Edit<" not in r.text)
for path in ["/Equipment/Create", "/Equipment/Edit/1", "/Equipment/Delete/1", "/Bookings"]:
    r = user.get(BASE + path)
    check(f"User GET {path} is forbidden", r.status_code == 403 and "Access denied" in r.text)
r = post(user, f"/Equipment/Delete/{new_id}", {}, form_page="/Bookings/My", allow_redirects=False)
check("User POST delete is blocked on the server", r.status_code in (302, 403) and int(sql(f"SELECT COUNT(*) FROM Equipment WHERE Id={new_id}")[0]) == 1)

# ---- Bookings ----
r = post(user, "/Bookings/Create", {"equipmentId": str(new_id), "days": "2"}, form_page=f"/Equipment/Details/{new_id}")
b = sql(f"SELECT CONVERT(varchar,StartDate,23)+'|'+CONVERT(varchar,EndDate,23)+'|'+CAST(Days AS varchar)+'|'+CAST(TotalPrice AS varchar) FROM Bookings WHERE EquipmentId={new_id}")
check("Booking saves real EndDate (today + 2) and total", b == [f"{today}|{today + timedelta(days=2)}|2|1000.00"], str(b))
check("Booking success message shown", "Booked!" in r.text)
r = user.get(BASE + f"/Equipment/Details/{new_id}")
check("Details shows Booked by Sara Tester for 2 days", "Booked by Sara Tester for 2 days</strong>" in r.text)
r = anon_admin = admin.get(BASE + "/Equipment")
check("Admin equipment page shows who booked it", "Sara Tester" in r.text and "2 days, back on" in r.text)

user2 = requests.Session()
post(user2, "/Account/Register", {"FullName": "Second Tester", "Email": "2." + email, "Password": "testpass1", "ConfirmPassword": "testpass1", "PhoneNumber": "01012345678", "Address": "1 Test Street", "Gender": "Female", "DateOfBirth": "2000-01-01"})
tok = token(user2, "/Bookings/My")
r = user2.post(BASE + "/Bookings/Create", data={"equipmentId": str(new_id), "days": "3", "__RequestVerificationToken": tok})
check("Second booking of a booked item is refused", "already booked" in r.text and int(sql(f"SELECT COUNT(*) FROM Bookings WHERE EquipmentId={new_id}")[0]) == 1)

r = post(user, "/Bookings/Create", {"equipmentId": "10", "days": "31"}, form_page="/Equipment/Details/10")
check("31 days refused", "1 to 30 days" in r.text)
r = post(user, "/Bookings/Create", {"equipmentId": "9", "days": "2"}, form_page="/Equipment/Details/10")
check("Item under maintenance cannot be booked", "under maintenance" in r.text)
r = post(user, "/Bookings/Create", {"equipmentId": "10", "days": "7"}, form_page="/Equipment/Details/10")
total = sql("SELECT CAST(TotalPrice AS varchar) FROM Bookings WHERE EquipmentId=10 AND EndDate > CAST(GETDATE() AS date)")
check("7 days gets 10% off (250 x 7 = 1750 -> 1575)", total == ["1575.00"], str(total))

# Someone else's booking cannot be cancelled
bid10 = sql("SELECT Id FROM Bookings WHERE EquipmentId=10 AND EndDate > CAST(GETDATE() AS date)")[0]
tok = token(user2, "/Bookings/My")
user2.post(BASE + f"/Bookings/Cancel/{bid10}", data={"__RequestVerificationToken": tok})
check("User cannot cancel another user's booking", sql(f"SELECT CONVERT(varchar,EndDate,23) FROM Bookings WHERE Id={bid10}") == [str(today + timedelta(days=7))])

r = post(user, f"/Bookings/Cancel/{bid10}", {}, form_page="/Bookings/My")
check("User cancels own booking (EndDate becomes today)", sql(f"SELECT CONVERT(varchar,EndDate,23) FROM Bookings WHERE Id={bid10}") == [str(today)] and "was cancelled" in r.text)

r = admin.get(BASE + "/Bookings")
check("Admin sees all bookings", r.status_code == 200 and "Sara Tester" in r.text)

# ---- Delete rules ----
r = post(admin, f"/Equipment/Delete/{new_id}", {})
check("Booked item cannot be deleted", "cannot be deleted" in r.text and int(sql(f"SELECT COUNT(*) FROM Equipment WHERE Id={new_id}")[0]) == 1)
bid = sql(f"SELECT Id FROM Bookings WHERE EquipmentId={new_id}")[0]
r = post(admin, f"/Bookings/End/{bid}", {}, form_page="/Bookings")
check("Admin ends booking early", "was ended" in r.text and sql(f"SELECT CONVERT(varchar,EndDate,23) FROM Bookings WHERE Id={bid}") == [str(today)])
r = post(admin, f"/Equipment/Delete/{new_id}", {})
img_path = os.path.join(PROJ, "wwwroot", img.lstrip("/").replace("/", "\\"))
check("Admin delete removes row, bookings and image file",
      "was deleted" in r.text and int(sql(f"SELECT COUNT(*) FROM Equipment WHERE Id={new_id}")[0]) == 0
      and int(sql(f"SELECT COUNT(*) FROM Bookings WHERE EquipmentId={new_id}")[0]) == 0 and not os.path.exists(img_path))

# ---- Cleanup test users and their bookings ----
sql("DELETE b FROM Bookings b JOIN AspNetUsers u ON u.Id=b.UserId WHERE u.Email LIKE '%stage4.user.%@test.local';"
    "DELETE ur FROM AspNetUserRoles ur JOIN AspNetUsers u ON u.Id=ur.UserId WHERE u.Email LIKE '%stage4.user.%@test.local';"
    "DELETE FROM AspNetUsers WHERE Email LIKE '%stage4.user.%@test.local';")
print(f"\n{sum(results)}/{len(results)} passed. Users left: {sql('SELECT COUNT(*) FROM AspNetUsers')[0]}, bookings left: {sql('SELECT COUNT(*) FROM Bookings')[0]}, equipment: {sql('SELECT COUNT(*) FROM Equipment')[0]}")



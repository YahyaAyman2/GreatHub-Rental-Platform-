import re, subprocess, requests

BASE = "http://localhost:5029"
results = []

def check(name, ok, extra=""):
    results.append(ok)
    print(f"{name:<62} {'PASS' if ok else 'FAIL'} {extra}")

def sql(q):
    out = subprocess.run(["sqlcmd", "-S", "DESKTOP-TUFF1K3", "-E", "-C", "-I", "-d", "GearHubDb", "-h", "-1", "-W",
                          "-Q", "SET NOCOUNT ON; " + q], capture_output=True, text=True).stdout
    return [l.strip() for l in out.splitlines() if l.strip()]

def post(s, path, data, form_page=None):
    html = s.get(BASE + (form_page or path)).text
    data = dict(data)
    data["__RequestVerificationToken"] = re.search(r'name="__RequestVerificationToken" type="hidden" value="([^"]+)"', html).group(1)
    return s.post(BASE + path, data=data, allow_redirects=False)

def landing_numbers():
    html = requests.get(BASE + "/").text
    total = int(re.search(r"<strong>(\d+)</strong>items to rent", html).group(1))
    avail = int(re.search(r"<strong>(\d+)</strong>available today", html).group(1))
    cams = re.search(r"<strong>Cameras</strong>\s*<span>(\d+) of (\d+) available", html).groups()
    return total, avail, tuple(map(int, cams))

guest = requests.Session()
r = guest.get(BASE + "/Equipment", allow_redirects=False)
check("Guest can open the catalog", r.status_code == 200)
r = guest.get(BASE + "/Equipment/Details/1", allow_redirects=False)
check("Guest can open an item, sees 'Log in to book'", r.status_code == 200 and "Log in to book" in r.text)
r = guest.get(BASE + "/Equipment/Manage", allow_redirects=False)
check("Guest cannot open the Admin equipment page", r.status_code == 302 and "/Account/Login" in r.headers["Location"])

# A temporary admin account, so the real admin password is not needed here.
post(requests.Session(), "/Account/Register", {"FullName": "Omar Counts", "Email": "counts.admin@test.local", "PhoneNumber": "01112345679",
     "Address": "12 Tahrir St, Cairo", "Gender": "Male", "DateOfBirth": "1995-05-10", "Password": "testpass1", "ConfirmPassword": "testpass1"})
sql("UPDATE ur SET RoleId=(SELECT Id FROM AspNetRoles WHERE Name='Admin') FROM AspNetUserRoles ur JOIN AspNetUsers u ON u.Id=ur.UserId WHERE u.Email='counts.admin@test.local'")
admin = requests.Session()
post(admin, "/Account/Login", {"Email": "counts.admin@test.local", "Password": "testpass1"})
r = admin.get(BASE + "/Equipment", allow_redirects=False)
check("Admin going to /Equipment is sent to /Equipment/Manage", r.status_code == 302 and r.headers["Location"].endswith("/Equipment/Manage"))
r = admin.get(BASE + "/Equipment/Manage")
check("Admin navbar shows Equipment, not Catalog", ">Equipment</a>" in r.text and ">Catalog</a>" not in r.text)

before = landing_numbers()
r = post(admin, "/Equipment/Create", {"Name": "Counts Test Camera", "Brand": "Test", "Description": "Temporary item for the counts test.",
                                       "PricePerDay": "123", "CategoryId": "1", "IsUnderMaintenance": "false"})
new_id = sql("SELECT Id FROM Equipment WHERE Name='Counts Test Camera'")[0]
after = landing_numbers()
check("Adding an item: items to rent +1", after[0] == before[0] + 1, f"{before[0]} -> {after[0]}")
check("Adding an item: available today +1", after[1] == before[1] + 1, f"{before[1]} -> {after[1]}")
check("Adding a camera: 'x of y cameras' updates", after[2] == (before[2][0] + 1, before[2][1] + 1), f"{before[2]} -> {after[2]}")
r = admin.get(BASE + "/")
check("Admin dashboard shows the new total", re.search(r"Items</div>\s*<div[^>]*>" + str(after[0]), r.text) is not None or f">{after[0]}<" in r.text)

# A user books it -> available goes down for guests
user = requests.Session()
email = "counts.user@test.local"
post(user, "/Account/Register", {"FullName": "Nour Counts", "Email": email, "PhoneNumber": "01112345678", "Address": "12 Tahrir St, Cairo",
                                 "Gender": "Female", "DateOfBirth": "2000-05-10", "Password": "testpass1", "ConfirmPassword": "testpass1"})
post(user, "/Bookings/Create", {"EquipmentId": new_id, "Days": "2"}, form_page=f"/Equipment/Details/{new_id}")
booked = landing_numbers()
check("After a booking: available today -1 for guests", booked[1] == after[1] - 1, f"{after[1]} -> {booked[1]}")
check("After a booking: cameras available -1", booked[2][0] == after[2][0] - 1, f"{after[2]} -> {booked[2]}")
r = guest.get(BASE + f"/Equipment/Details/{new_id}")
check("Guest sees 'Booked for 2 days' without the customer's name", "Booked for 2 days" in r.text and "Nour" not in r.text)

# Clean up: delete booking + item via SQL, remove test users
sql(f"DELETE FROM Bookings WHERE EquipmentId={new_id}; DELETE FROM Equipment WHERE Id={new_id}")
sql("DELETE ur FROM AspNetUserRoles ur JOIN AspNetUsers u ON u.Id=ur.UserId WHERE u.Email IN ('counts.user@test.local','counts.admin@test.local'); DELETE FROM AspNetUsers WHERE Email IN ('counts.user@test.local','counts.admin@test.local')")
final = landing_numbers()
check("After deleting it, the numbers go back", final == before, f"{final}")
print(f"\n{sum(results)}/{len(results)} passed")

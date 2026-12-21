import base64, json, os, re, subprocess, time
from datetime import date
import requests

BASE = "http://localhost:5029"
PROJ = r"C:\Users\ENG Yahya Ayman\Desktop\EF\GearHub _MVC\GearHub _MVC"
cfg = json.load(open(os.path.join(PROJ, "appsettings.Development.json"), encoding="utf-8-sig"))["SeedAdmin"]
PNG = base64.b64decode("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==")
results = []

def check(name, ok, extra=""):
    results.append(ok)
    print(f"{name:<60} {'PASS' if ok else 'FAIL'} {extra}")

def sql(q):
    out = subprocess.run(["sqlcmd", "-S", "DESKTOP-TUFF1K3", "-E", "-C", "-I", "-d", "GearHubDb", "-h", "-1", "-W",
                          "-Q", "SET NOCOUNT ON; " + q], capture_output=True, text=True).stdout
    return [l.strip() for l in out.splitlines() if l.strip()]

def post(s, path, data, files=None, form_page=None):
    html = s.get(BASE + (form_page or path)).text
    data = dict(data)
    data["__RequestVerificationToken"] = re.search(r'name="__RequestVerificationToken" type="hidden" value="([^"]+)"', html).group(1)
    return s.post(BASE + path, data=data, files=files)

def disk(webpath):
    return os.path.join(PROJ, "wwwroot", webpath.lstrip("/").replace("/", "\\"))

email = f"profile.test.{int(time.time())}@test.local"
young = date.today().replace(year=date.today().year - 15).isoformat()
reg = {"FullName": "Mona Tester", "Email": email, "PhoneNumber": "01112345678", "Address": "12 Tahrir St, Cairo",
       "Gender": "Female", "DateOfBirth": "2000-05-10", "Bio": "I love photography.",
       "Password": "testpass1", "ConfirmPassword": "testpass1"}

# Anonymous
r = requests.get(BASE + "/Profile", allow_redirects=False)
check("Anonymous /Profile redirects to login", r.status_code == 302 and "/Account/Login" in r.headers["Location"])

# Register validation
s = requests.Session()
r = post(s, "/Account/Register", dict(reg, DateOfBirth=young))
check("Under 16 rejected", "You must be at least 16 years old." in r.text)
r = post(s, "/Account/Register", dict(reg, Gender="Other", Address="abc"))
check("Bad gender + short address rejected", "Please choose Male or Female." in r.text and "Address must be 5 to 200" in r.text)
r = post(s, "/Account/Register", reg, files={"ProfileImage": ("cv.pdf", b"%PDF", "application/pdf")})
check("Non-image profile photo rejected", "Only JPG, PNG or WEBP" in r.text)
check("Nothing saved after invalid attempts", sql(f"SELECT COUNT(*) FROM AspNetUsers WHERE Email='{email}'") == ["0"])

# Register OK with photo
r = post(s, "/Account/Register", reg, files={"ProfileImage": ("me.png", PNG, "image/png")})
row = sql(f"SELECT PhoneNumber+'|'+Address+'|'+Gender+'|'+CONVERT(varchar,DateOfBirth,23)+'|'+Bio+'|'+ProfileImagePath FROM AspNetUsers WHERE Email='{email}'")
check("Register saves all new fields", row and row[0].startswith("01112345678|12 Tahrir St, Cairo|Female|2000-05-10|I love photography.|/uploads/profiles/"), str(row))
photo = row[0].split("|")[-1]
check("Profile photo file saved", os.path.exists(disk(photo)))

# Profile page
r = s.get(BASE + "/Profile")
check("Profile page shows details and photo", all(x in r.text for x in ["Mona Tester", "01112345678", "12 Tahrir St, Cairo", "Female", "10 May 2000", "I love photography.", photo]))
check("Profile page shows Recent bookings for User", "Recent bookings" in r.text)

# Edit profile
r = post(s, "/Profile/Edit", {"FullName": "Mona Edited", "PhoneNumber": "bad", "Address": "New address 5", "Gender": "Female", "DateOfBirth": "2000-05-10"})
check("Edit rejects bad phone", "Enter a valid mobile number" in r.text)
r = post(s, "/Profile/Edit", {"FullName": "Mona Edited", "PhoneNumber": "01298765432", "Address": "New address 5", "Gender": "Female",
                              "DateOfBirth": "1999-01-01", "Bio": "Updated bio", "RemoveImage": "true"})
row = sql(f"SELECT FullName+'|'+PhoneNumber+'|'+Address+'|'+CONVERT(varchar,DateOfBirth,23)+'|'+Bio+'|'+ISNULL(ProfileImagePath,'NULL') FROM AspNetUsers WHERE Email='{email}'")
check("Edit saves changes and removes photo", row == ["Mona Edited|01298765432|New address 5|1999-01-01|Updated bio|NULL"], str(row))
check("Removed photo file deleted from disk", not os.path.exists(disk(photo)))
r = post(s, "/Profile/Edit", {"FullName": "Mona Edited", "PhoneNumber": "01298765432", "Address": "New address 5", "Gender": "Female", "DateOfBirth": "1999-01-01"},
         files={"ProfileImage": ("new.png", PNG, "image/png")})
photo2 = sql(f"SELECT ISNULL(ProfileImagePath,'NULL') FROM AspNetUsers WHERE Email='{email}'")[0]
r = s.get(BASE + "/Profile")
check("User navbar: photo (links to profile) next to first name only", 'class="profile-photo-link"' in r.text and re.search(r'class="profile-photo-link"[^>]*href="/Profile"', r.text) is not None and re.search(r'<img src="' + re.escape(photo2) + r'" alt="" class="navbar-photo" />\s*</a>\s*Mona\s*</span>', r.text) is not None and "Mona Edited</span>" not in r.text)
check("Edit uploads a new photo", photo2.startswith("/uploads/profiles/") and os.path.exists(disk(photo2)))

# Change password
r = post(s, "/Profile/ChangePassword", {"CurrentPassword": "wrongpass1", "NewPassword": "newpass123", "ConfirmNewPassword": "newpass123"})
check("Wrong current password rejected", "Incorrect password" in r.text)
r = post(s, "/Profile/ChangePassword", {"CurrentPassword": "testpass1", "NewPassword": "newpass123", "ConfirmNewPassword": "newpass123"})
check("Password changed, still logged in", "Your password was changed." in r.text and "Log out" in r.text)
s2 = requests.Session()
r = post(s2, "/Account/Login", {"Email": email, "Password": "newpass123", "RememberMe": "false"})
check("Login works with the new password", "Welcome back," in r.text)

# Admin
check("Admin phone seeded as 01023192171", sql(f"SELECT PhoneNumber FROM AspNetUsers WHERE Email='{cfg['Email']}'") == ["01023192171"])
a = requests.Session()
post(a, "/Account/Login", {"Email": cfg["Email"], "Password": cfg["Password"], "RememberMe": "false"})
r = a.get(BASE + "/Profile")
check("Admin profile page works (no bookings section)", r.status_code == 200 and "01023192171" in r.text and "Recent bookings" not in r.text)
check("Admin navbar: My profile link + initial + first name only", ">My profile</a>" in r.text and re.search(r'navbar-photo-letter"[^>]*>G</span>\s*</a>\s*GearHub\s*<span class="admin-label">Admin', r.text) is not None)

# Cleanup
for p in sql(f"SELECT ProfileImagePath FROM AspNetUsers WHERE Email='{email}' AND ProfileImagePath IS NOT NULL"):
    if os.path.exists(disk(p)): os.remove(disk(p))
sql(f"DELETE ur FROM AspNetUserRoles ur JOIN AspNetUsers u ON u.Id=ur.UserId WHERE u.Email='{email}'; DELETE FROM AspNetUsers WHERE Email='{email}';")
print(f"\n{sum(results)}/{len(results)} passed. Users left: {sql('SELECT COUNT(*) FROM AspNetUsers')[0]}")

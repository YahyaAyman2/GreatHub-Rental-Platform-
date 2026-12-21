import re, subprocess, time
import requests

BASE = "http://localhost:5029"

def sql(q):
    out = subprocess.run(["sqlcmd", "-S", "DESKTOP-TUFF1K3", "-E", "-C", "-I", "-d", "GearHubDb", "-h", "-1", "-W",
                          "-Q", "SET NOCOUNT ON; " + q], capture_output=True, text=True).stdout
    return [l.strip() for l in out.splitlines() if l.strip()]

def register(data):
    s = requests.Session()
    html = s.get(BASE + "/Account/Register").text
    data["__RequestVerificationToken"] = re.search(r'name="__RequestVerificationToken" type="hidden" value="([^"]+)"', html).group(1)
    return s.post(BASE + "/Account/Register", data=data)

email = f"phone.test.{int(time.time())}@test.local"
base = {"FullName": "Phone Tester", "Email": email, "Address": "12 Tahrir St, Cairo", "Gender": "Male", "DateOfBirth": "2000-05-10", "Password": "testpass1", "ConfirmPassword": "testpass1"}

r = register(dict(base, PhoneNumber=""))
print("Empty phone rejected:   ", "Please enter your phone number." in r.text)
r = register(dict(base, PhoneNumber="12345"))
print("Bad phone rejected:     ", "Enter a valid mobile number" in r.text)
r = register(dict(base, PhoneNumber="01012345678"))
print("Good phone registers:   ", "Welcome back," in r.text)
print("Saved in PhoneNumber:   ", sql(f"SELECT PhoneNumber FROM AspNetUsers WHERE Email='{email}'"))
print("Form shows phone field: ", 'name="PhoneNumber"' in requests.get(BASE + "/Account/Register").text)

sql(f"DELETE ur FROM AspNetUserRoles ur JOIN AspNetUsers u ON u.Id=ur.UserId WHERE u.Email='{email}'; DELETE FROM AspNetUsers WHERE Email='{email}';")
print("Users left:", sql("SELECT COUNT(*) FROM AspNetUsers"))

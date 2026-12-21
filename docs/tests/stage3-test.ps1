$base = "http://localhost:5029"
$proj = "C:\Users\ENG Yahya Ayman\Desktop\EF\GearHub _MVC\GearHub _MVC"
$cfg = Get-Content "$proj\appsettings.Development.json" -Raw | ConvertFrom-Json

function Get-Token($html) { ([regex]'name="__RequestVerificationToken" type="hidden" value="([^"]+)"').Match($html).Groups[1].Value }
function Post-Form($session, $path, $fields) {
    $page = Invoke-WebRequest "$base$path" -WebSession $session -UseBasicParsing
    $fields["__RequestVerificationToken"] = Get-Token $page.Content
    Invoke-WebRequest "$base$path" -Method Post -Body $fields -WebSession $session -UseBasicParsing
}
function Check($name, $ok) { "{0,-55} {1}" -f $name, $(if ($ok) { "PASS" } else { "FAIL" }) }

# 1. Admin login
$admin = New-Object Microsoft.PowerShell.Commands.WebRequestSession
$r = Post-Form $admin "/Account/Login" @{ Email = $cfg.SeedAdmin.Email; Password = $cfg.SeedAdmin.Password; RememberMe = "false" }
Check "Admin login shows Admin homepage" ($r.Content -match 'Good to see you,')
Check "Navbar shows Admin badge" ($r.Content -match 'class="admin-label">Admin')

# 2. Wrong password
$anon = New-Object Microsoft.PowerShell.Commands.WebRequestSession
$r = Post-Form $anon "/Account/Login" @{ Email = $cfg.SeedAdmin.Email; Password = "wrongpass1"; RememberMe = "false" }
Check "Wrong password shows error" ($r.Content -match 'Invalid email or password')

# 3. Register with mismatched confirm (server-side validation)
$anon2 = New-Object Microsoft.PowerShell.Commands.WebRequestSession
$r = Post-Form $anon2 "/Account/Register" @{ FullName = "Test User"; Email = "bad@test.local"; Password = "testpass1"; ConfirmPassword = "different1" }
Check "Mismatched passwords rejected" ($r.Content -match 'The passwords do not match')

# 4. Register a new user
$email = "stage3.user.$(Get-Date -Format 'HHmmss')@test.local"
$user = New-Object Microsoft.PowerShell.Commands.WebRequestSession
$r = Post-Form $user "/Account/Register" @{ FullName = "Stage Three Tester"; Email = $email; PhoneNumber = "01112345678"; Address = "12 Tahrir St, Cairo"; Gender = "Male"; DateOfBirth = "2000-05-10"; Password = "testpass1"; ConfirmPassword = "testpass1" }
Check "New user logged in as User" ($r.Content -match 'Welcome back,')
Check "Welcome message shown" ($r.Content -match 'Welcome back, Stage')

# 5. Duplicate email
$dup = New-Object Microsoft.PowerShell.Commands.WebRequestSession
$r = Post-Form $dup "/Account/Register" @{ FullName = "Dup User"; Email = $email; PhoneNumber = "01112345678"; Address = "12 Tahrir St, Cairo"; Gender = "Male"; DateOfBirth = "2000-05-10"; Password = "testpass1"; ConfirmPassword = "testpass1" }
Check "Duplicate email rejected" ($r.Content -match 'is already taken')

# 6. Logout
$homePage = Invoke-WebRequest "$base/" -WebSession $user -UseBasicParsing
$token = Get-Token $homePage.Content
$r = Invoke-WebRequest "$base/Account/Logout" -Method Post -Body @{ __RequestVerificationToken = $token } -WebSession $user -UseBasicParsing
Check "Logout returns to guest homepage" ($r.Content -match 'You have been logged out' -and $r.Content -match 'Create an account')

$email


# Clean up the test accounts made by this script
sqlcmd -S DESKTOP-TUFF1K3 -E -C -I -d GearHubDb -Q "SET NOCOUNT ON; DELETE ur FROM AspNetUserRoles ur JOIN AspNetUsers u ON u.Id=ur.UserId WHERE u.Email LIKE 'stage3.%@test.local'; DELETE FROM AspNetUsers WHERE Email LIKE 'stage3.%@test.local'" | Out-Null

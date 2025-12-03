# Create Desktop Shortcuts for Direct File Access
# This script creates desktop shortcuts for all frontend login pages

$DesktopPath = [Environment]::GetFolderPath("Desktop")
$WorkspacePath = "C:\dev\MerchantComplaintSystem"

Write-Host "Creating desktop shortcuts for frontend login pages..." -ForegroundColor Green
Write-Host ""

# Function to create shortcut
function Create-Shortcut {
    param(
        [string]$ShortcutName,
        [string]$TargetPath,
        [string]$IconPath = $null
    )
    
    $WshShell = New-Object -ComObject WScript.Shell
    $ShortcutPath = Join-Path $DesktopPath "$ShortcutName.lnk"
    $Shortcut = $WshShell.CreateShortcut($ShortcutPath)
    $Shortcut.TargetPath = $TargetPath
    if ($IconPath) {
        $Shortcut.IconLocation = $IconPath
    }
    $Shortcut.Save()
    Write-Host "? Created: $ShortcutName" -ForegroundColor Green
}

# Staff Frontend Login
$StaffLoginPath = "$WorkspacePath\staff-frontend\public\login.html"
if (Test-Path $StaffLoginPath) {
    Create-Shortcut -ShortcutName "?? Staff Login" -TargetPath $StaffLoginPath
} else {
    Write-Host "? Staff login file not found: $StaffLoginPath" -ForegroundColor Red
}

# Admin Frontend Login  
$AdminLoginPath = "$WorkspacePath\admin-frontend\public\index.html"
if (Test-Path $AdminLoginPath) {
    Create-Shortcut -ShortcutName "?? Admin Login" -TargetPath $AdminLoginPath
} else {
    Write-Host "?? Admin login file not found: $AdminLoginPath" -ForegroundColor Yellow
}

# Merchant Frontend Login
$MerchantLoginPath = "$WorkspacePath\merchant-frontend\public\login.html"
if (Test-Path $MerchantLoginPath) {
    Create-Shortcut -ShortcutName "?? Merchant Login" -TargetPath $MerchantLoginPath
} else {
    Write-Host "?? Merchant login file not found: $MerchantLoginPath" -ForegroundColor Yellow
}

# Staff Frontend Folder (for easy file browsing)
$StaffFolderPath = "$WorkspacePath\staff-frontend\public"
if (Test-Path $StaffFolderPath) {
    Create-Shortcut -ShortcutName "?? Staff Frontend Folder" -TargetPath $StaffFolderPath
} else {
    Write-Host "? Staff frontend folder not found: $StaffFolderPath" -ForegroundColor Red
}

Write-Host ""
Write-Host "Desktop shortcuts created successfully!" -ForegroundColor Green
Write-Host ""
Write-Host "?? DIRECT FILE ACCESS INSTRUCTIONS:" -ForegroundColor Cyan
Write-Host "1. Double-click any of the shortcuts to open login pages directly" -ForegroundColor White
Write-Host "2. Or navigate to: $WorkspacePath\staff-frontend\public\" -ForegroundColor White
Write-Host "3. Double-click 'login.html' to open Staff Panel login" -ForegroundColor White
Write-Host ""
Write-Host "?? LOGIN CREDENTIALS:" -ForegroundColor Yellow
Write-Host "  Staff: agent1 / password123" -ForegroundColor White
Write-Host "  Admin: admin / admin123" -ForegroundColor White
Write-Host ""
Write-Host "?? NOTE: Make sure the API server is running (localhost:5000)" -ForegroundColor Red
Write-Host "   Start it with: cd src\MerchantComplaintAPI && dotnet run" -ForegroundColor White
Write-Host ""

Read-Host "Press Enter to exit"
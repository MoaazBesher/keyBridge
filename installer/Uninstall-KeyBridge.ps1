param(
    [string]$InstallDir = "$env:LOCALAPPDATA\Programs\KeyBridge"
)

$ErrorActionPreference = "SilentlyContinue"

Get-Process -Name "KeyBridge" | Stop-Process -Force
Start-Sleep -Milliseconds 300

Remove-ItemProperty -Path "HKCU:\Software\Microsoft\Windows\CurrentVersion\Run" -Name "KeyBridge"
Remove-Item -Path "HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\KeyBridge" -Recurse -Force
Remove-Item -Path (Join-Path $env:APPDATA "Microsoft\Windows\Start Menu\Programs\KeyBridge.lnk") -Force
Remove-Item -Path (Join-Path ([Environment]::GetFolderPath("Desktop")) "KeyBridge.lnk") -Force

if (Test-Path $InstallDir) {
    Remove-Item -Path $InstallDir -Recurse -Force
}

Write-Output "KeyBridge uninstalled."

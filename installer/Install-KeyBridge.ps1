param(
    [string]$InstallDir = "$env:LOCALAPPDATA\Programs\KeyBridge",
    [switch]$CreateDesktopShortcut,
    [switch]$EnableStartup,
    [switch]$NoLaunch
)

$ErrorActionPreference = "Stop"
$scriptRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$repoRoot = Split-Path -Parent $scriptRoot
$sourceDir = if (Test-Path (Join-Path $scriptRoot "KeyBridge.exe")) {
    $scriptRoot
} else {
    Join-Path $repoRoot "dist\KeyBridge"
}

if (-not (Test-Path (Join-Path $sourceDir "KeyBridge.exe"))) {
    throw "Published Release files not found at '$sourceDir'. Run 'dotnet publish src\KeyBridge.App\KeyBridge.App.csproj -c Release -r win-x64 --no-self-contained -o dist\KeyBridge' first."
}

# Stop running instance if present and wait for file lock release
Get-Process -Name "KeyBridge" -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 500

New-Item -ItemType Directory -Path $InstallDir -Force | Out-Null
Copy-Item -Path "$sourceDir\*" -Destination $InstallDir -Recurse -Force
Copy-Item -Path (Join-Path $scriptRoot "Uninstall-KeyBridge.ps1") -Destination $InstallDir -Force

$exePath = Join-Path $InstallDir "KeyBridge.exe"
$wsh = New-Object -ComObject WScript.Shell

# Start Menu shortcut
$startMenuDir = Join-Path $env:APPDATA "Microsoft\Windows\Start Menu\Programs"
$startShortcut = $wsh.CreateShortcut((Join-Path $startMenuDir "KeyBridge.lnk"))
$startShortcut.TargetPath = $exePath
$startShortcut.WorkingDirectory = $InstallDir
$startShortcut.Description = "KeyBridge - Windows Keyboard Layout Converter"
$startShortcut.Save()

if ($CreateDesktopShortcut) {
    $desktopShortcut = $wsh.CreateShortcut((Join-Path ([Environment]::GetFolderPath("Desktop")) "KeyBridge.lnk"))
    $desktopShortcut.TargetPath = $exePath
    $desktopShortcut.WorkingDirectory = $InstallDir
    $desktopShortcut.Description = "KeyBridge - Windows Keyboard Layout Converter"
    $desktopShortcut.Save()
}

if ($EnableStartup) {
    Set-ItemProperty -Path "HKCU:\Software\Microsoft\Windows\CurrentVersion\Run" -Name "KeyBridge" -Value "`"$exePath`" --minimized"
}

# Register per-user Uninstall entry
$uninstallKey = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\KeyBridge"
New-Item -Path $uninstallKey -Force | Out-Null
Set-ItemProperty -Path $uninstallKey -Name "DisplayName" -Value "KeyBridge"
Set-ItemProperty -Path $uninstallKey -Name "DisplayVersion" -Value "1.0.0"
Set-ItemProperty -Path $uninstallKey -Name "Publisher" -Value "KeyBridge"
Set-ItemProperty -Path $uninstallKey -Name "InstallLocation" -Value $InstallDir
Set-ItemProperty -Path $uninstallKey -Name "UninstallString" -Value "powershell.exe -NoProfile -ExecutionPolicy Bypass -File `"$InstallDir\Uninstall-KeyBridge.ps1`""
Set-ItemProperty -Path $uninstallKey -Name "NoModify" -Value 1 -Type DWord
Set-ItemProperty -Path $uninstallKey -Name "NoRepair" -Value 1 -Type DWord

Write-Output "KeyBridge installed to: $InstallDir"

if (-not $NoLaunch) {
    Start-Process -FilePath $exePath -ArgumentList "--minimized"
    Write-Output "KeyBridge launched in System Tray."
}

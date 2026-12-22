param(
    [string]$InstallDir = (Join-Path $env:LOCALAPPDATA "SelexTranslate"),
    [switch]$RemoveSettings
)

$ErrorActionPreference = "Stop"

Write-Host "Stopping Selex..."
Stop-Process -Name "Selex" -Force -ErrorAction SilentlyContinue
Start-Sleep -Milliseconds 300

$shortcutPath = Join-Path $env:APPDATA "Microsoft\Windows\Start Menu\Programs\Selex Translate.lnk"
if (Test-Path $shortcutPath) {
    Remove-Item $shortcutPath -Force
    Write-Host "Removed Start Menu shortcut."
}

$runKey = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Run"
if (Test-Path $runKey) {
    Remove-ItemProperty -Path $runKey -Name "SelexTranslate" -ErrorAction SilentlyContinue
    Write-Host "Removed Windows startup entry (if present)."
}

if (Test-Path $InstallDir) {
    Remove-Item $InstallDir -Recurse -Force
    Write-Host "Removed $InstallDir"
}

if ($RemoveSettings) {
    $settingsDir = Join-Path $env:APPDATA "selex-translate"
    if (Test-Path $settingsDir) {
        Remove-Item $settingsDir -Recurse -Force
        Write-Host "Removed $settingsDir"
    }
    $localDataDir = Join-Path $env:LOCALAPPDATA "selex-translate"
    if (Test-Path $localDataDir) {
        Remove-Item $localDataDir -Recurse -Force
        Write-Host "Removed $localDataDir"
    }
}

Write-Host "Selex Translate uninstalled."

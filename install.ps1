param(
    [string]$InstallDir = (Join-Path $env:LOCALAPPDATA "SelexTranslate"),
    [string]$DotnetPath = "dotnet",
    [switch]$NoLaunch
)

$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$projPath = Join-Path $repoRoot "src\Selex.App\Selex.App.csproj"

if (-not (Get-Command $DotnetPath -ErrorAction SilentlyContinue)) {
    $userDotnet = Join-Path $env:LOCALAPPDATA "Microsoft\dotnet\dotnet.exe"
    if (Test-Path $userDotnet) {
        $DotnetPath = $userDotnet
    } else {
        throw "dotnet SDK not found. Install .NET 10 SDK or pass -DotnetPath."
    }
}

Write-Host "Stopping any running Selex instance..."
Stop-Process -Name "Selex" -Force -ErrorAction SilentlyContinue
Start-Sleep -Milliseconds 300

Write-Host "Publishing single-file Selex.exe to $InstallDir ..."
New-Item -ItemType Directory -Path $InstallDir -Force | Out-Null

& $DotnetPath publish $projPath `
    -c Release `
    -r win-x64 `
    --self-contained false `
    -p:PublishSingleFile=true `
    -p:UseSharedCompilation=false `
    -o $InstallDir

if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed with exit code $LASTEXITCODE"
}

$exePath = Join-Path $InstallDir "Selex.exe"
$programsDir = Join-Path $env:APPDATA "Microsoft\Windows\Start Menu\Programs"
$shortcutPath = Join-Path $programsDir "Selex Translate.lnk"

Write-Host "Creating Start Menu shortcut: $shortcutPath"
$shell = New-Object -ComObject WScript.Shell
$shortcut = $shell.CreateShortcut($shortcutPath)
$shortcut.TargetPath = $exePath
$shortcut.WorkingDirectory = $InstallDir
$shortcut.IconLocation = "$exePath,0"
$shortcut.Description = "Select text anywhere and press Alt+Z to translate."
$shortcut.Save()

# Update autostart entry if already enabled so it points at the installed path.
$runKey = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Run"
if (Test-Path $runKey) {
    $existing = (Get-ItemProperty -Path $runKey -Name "SelexTranslate" -ErrorAction SilentlyContinue).SelexTranslate
    if ($existing) {
        Set-ItemProperty -Path $runKey -Name "SelexTranslate" -Value "`"$exePath`""
        Write-Host "Updated Windows startup entry to $exePath"
    }
}

Write-Host "Installed! You can now search 'Selex' or 'Translate' in the Windows Start Menu."

if (-not $NoLaunch) {
    Start-Process -FilePath $exePath
    Write-Host "Selex Translate started."
}

# Build script for USB Device Monitor installer
# Usage: .\build-installer.ps1 [-Version "1.0.0"]

param(
    [string]$Version = "1.0.0"
)

$ErrorActionPreference = "Stop"

Write-Host "Building USB Device Monitor v$Version installer..." -ForegroundColor Cyan

# Clean previous builds
Write-Host "Cleaning previous builds..."
if (Test-Path "publish") { Remove-Item -Recurse -Force "publish" }
if (Test-Path "installer\bin") { Remove-Item -Recurse -Force "installer\bin" }
if (Test-Path "installer\obj") { Remove-Item -Recurse -Force "installer\obj" }

# Update version in csproj
Write-Host "Setting version to $Version..."
$csprojPath = "src\UsbDeviceMonitor.Wpf\UsbDeviceMonitor.Wpf.csproj"
$csproj = Get-Content $csprojPath -Raw
$csproj = $csproj -replace '<Version>.*?</Version>', "<Version>$Version</Version>"
Set-Content $csprojPath $csproj

# Update version in WiX
$wxsPath = "installer\Package.wxs"
$wxs = Get-Content $wxsPath -Raw
$wxs = $wxs -replace 'Version="[0-9]+\.[0-9]+\.[0-9]+"', "Version=`"$Version`""
Set-Content $wxsPath $wxs

# Publish the application
Write-Host "Publishing application..."
dotnet publish src/UsbDeviceMonitor.Wpf -c Release -r win-x64 --self-contained false -o publish
if ($LASTEXITCODE -ne 0) { throw "Publish failed" }

# Build the installer
Write-Host "Building MSI installer..."
dotnet build installer/UsbDeviceMonitor.Installer.wixproj -c Release
if ($LASTEXITCODE -ne 0) { throw "Installer build failed" }

# Rename output to include version
$msiPath = "installer\bin\Release\UsbDeviceMonitor--Setup.msi"
$newMsiPath = "installer\bin\Release\UsbDeviceMonitor-$Version-Setup.msi"
if (Test-Path $msiPath) {
    Move-Item $msiPath $newMsiPath -Force
}

Write-Host ""
Write-Host "Build complete!" -ForegroundColor Green
Write-Host "Installer: $newMsiPath" -ForegroundColor Yellow
Write-Host ""
Write-Host "To install: msiexec /i `"$newMsiPath`"" -ForegroundColor Gray
Write-Host "To upgrade: just run the new installer (it will upgrade automatically)" -ForegroundColor Gray

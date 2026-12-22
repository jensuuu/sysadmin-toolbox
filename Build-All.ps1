# Builds the x64 and x86 installers with one automatic version number
$ErrorActionPreference = "Stop"

# Version 1.<year>.<day of year and 10-minute slot> grows with time, so new builds upgrade old ones
$now = Get-Date
$slot = $now.DayOfYear * 144 + [math]::Floor($now.TimeOfDay.TotalMinutes / 10)
$version = "1.$($now.ToString('yy')).$slot.0"

$projectBuild = Join-Path $PSScriptRoot "SystemAdministrator ToolBox\Build.ps1"
foreach ($platform in "x64", "x86") {
    & $projectBuild -Version $version -Platform $platform
}

$setupFolder = Join-Path $PSScriptRoot "SystemAdministrator ToolBox\artifacts\installer"
Write-Host "Done. Version $version" -ForegroundColor Green
Start-Process explorer.exe "`"$setupFolder`""

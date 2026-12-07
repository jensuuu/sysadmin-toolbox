param(
    [string]$Version = "1.0.0.0",
    [ValidateSet("x64", "x86", "ARM64")]
    [string]$Platform = "x64"
)

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$project = Join-Path $root "SystemAdministrator ToolBox.csproj"
$sourceInstallerDirectory = Join-Path $root "Installer"
$msiProject = Join-Path $sourceInstallerDirectory "SystemAdministratorToolbox.Msi.wixproj"
$bundleProject = Join-Path $sourceInstallerDirectory "SystemAdministratorToolbox.Bundle.wixproj"
$runtimeIdentifier = switch ($Platform) {
    "x64" { "win-x64" }
    "x86" { "win-x86" }
    "ARM64" { "win-arm64" }
}
$publishDirectory = Join-Path $root "artifacts\publish\$runtimeIdentifier"
$outputDirectory = Join-Path $root "artifacts\installer"
$msiPath = Join-Path $outputDirectory "msi\SystemAdministratorToolbox.msi"
$setupPath = Join-Path $outputDirectory "setup\SystemAdministratorToolbox-Setup.exe"

if ($Version -notmatch '^\d+\.\d+\.\d+\.\d+$') {
    throw "Version must use four numeric parts, for example 1.0.0.0."
}

foreach ($requiredPath in @($project, $msiProject, $bundleProject)) {
    if (-not (Test-Path -LiteralPath $requiredPath)) {
        throw "Required build file is missing: $requiredPath"
    }
}

Write-Host "Building SystemAdministrator Toolbox $Version ($Platform)..." -ForegroundColor Cyan
Write-Host "Publishing self-contained application..." -ForegroundColor Cyan
dotnet publish $project `
    -c Release `
    -p:Platform=$Platform `
    -p:PublishProfile=win-$($Platform.ToLowerInvariant()) `
    -p:PublishTrimmed=false `
    -p:PublishReadyToRun=false `
    -p:PublishDir="$publishDirectory\"
if ($LASTEXITCODE -ne 0) { throw "Application publish failed." }

Write-Host "Building MSI..." -ForegroundColor Cyan
dotnet build $msiProject `
    -c Release `
    -p:PublishDir="$publishDirectory" `
    -p:ProductVersion=$Version `
    -p:InstallerPlatform=$Platform
if ($LASTEXITCODE -ne 0) { throw "MSI build failed." }
if (-not (Test-Path -LiteralPath $msiPath)) { throw "MSI was not created: $msiPath" }

Write-Host "Building setup.exe..." -ForegroundColor Cyan
dotnet build $bundleProject `
    -c Release `
    -p:MsiPath="$msiPath" `
    -p:ProductVersion=$Version `
    -p:InstallerPlatform=$Platform
if ($LASTEXITCODE -ne 0) { throw "setup.exe build failed." }
if (-not (Test-Path -LiteralPath $setupPath)) { throw "setup.exe was not created: $setupPath" }

Write-Host ""
Write-Host "Build complete." -ForegroundColor Green
Write-Host "MSI:       $msiPath"
Write-Host "Setup EXE: $setupPath"

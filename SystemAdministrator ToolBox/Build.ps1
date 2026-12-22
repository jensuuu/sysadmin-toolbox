param(
    [string]$Version = "1.0.0.0",
    [ValidateSet("x64", "x86", "ARM64", "All")]
    [string]$Platform = "x64",
    # Also create and push the git tag v<Version>, which starts a GitHub release
    [switch]$Tag
)

$ErrorActionPreference = "Stop"
$tagName = "v$Version"

# Check before building, so the release matches what was built
if ($Tag) {
    $changes = git -C $PSScriptRoot status --porcelain
    if ($LASTEXITCODE -ne 0) { throw "git status failed." }
    if ($changes) { throw "Commit your changes before using -Tag." }
    if (git -C $PSScriptRoot tag -l $tagName) { throw "Tag $tagName already exists. Use a higher version." }
}

function Publish-Tag {
    git -C $PSScriptRoot tag $tagName
    if ($LASTEXITCODE -ne 0) { throw "Could not create tag $tagName." }
    git -C $PSScriptRoot push origin $tagName
    if ($LASTEXITCODE -ne 0) { throw "Could not push tag $tagName." }
    Write-Host "Pushed $tagName. GitHub is now building the release." -ForegroundColor Green
}

# "All" runs this script once for the 64-bit and once for the 32-bit version
if ($Platform -eq "All") {
    foreach ($target in "x64", "x86") {
        & $PSCommandPath -Version $Version -Platform $target
    }
    if ($Tag) { Publish-Tag }
    return
}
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
$outputDirectory = Join-Path $root "artifacts\installer\$($Platform.ToLowerInvariant())"
# Each platform needs its own temporary folders, otherwise WiX mixes up x64 and x86 files
$intermediate = Join-Path $sourceInstallerDirectory "obj\$($Platform.ToLowerInvariant())"
# x64 keeps the original file names; other platforms get a suffix so they don't overwrite each other
$suffix = if ($Platform -eq "x64") { "" } else { "-$($Platform.ToLowerInvariant())" }
$msiName = "SystemAdministratorToolbox$suffix"
$setupName = "SystemAdministratorToolbox-Setup$suffix"
$msiPath = Join-Path $outputDirectory "$msiName.msi"
$setupPath = Join-Path $outputDirectory "$setupName.exe"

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
    -p:Version=$Version `
    -p:PublishDir="$publishDirectory\"
if ($LASTEXITCODE -ne 0) { throw "Application publish failed." }

Write-Host "Building MSI..." -ForegroundColor Cyan
dotnet build $msiProject `
    -c Release `
    -p:OutputName=$msiName `
    -p:OutputPath="$outputDirectory/" `
    -p:IntermediateOutputPath="$intermediate\msi/" `
    -p:PublishDir="$publishDirectory" `
    -p:ProductVersion=$Version `
    -p:InstallerPlatform=$Platform
if ($LASTEXITCODE -ne 0) { throw "MSI build failed." }
if (-not (Test-Path -LiteralPath $msiPath)) { throw "MSI was not created: $msiPath" }

Write-Host "Building setup.exe..." -ForegroundColor Cyan
dotnet build $bundleProject `
    -c Release `
    -p:OutputName=$setupName `
    -p:OutputPath="$outputDirectory/" `
    -p:IntermediateOutputPath="$intermediate\setup/" `
    -p:MsiPath="$msiPath" `
    -p:ProductVersion=$Version `
    -p:InstallerPlatform=$Platform
if ($LASTEXITCODE -ne 0) { throw "setup.exe build failed." }
if (-not (Test-Path -LiteralPath $setupPath)) { throw "setup.exe was not created: $setupPath" }

Write-Host ""
Write-Host "Build complete." -ForegroundColor Green
Write-Host "MSI:       $msiPath"
Write-Host "Setup EXE: $setupPath"
if ($Tag) { Publish-Tag }

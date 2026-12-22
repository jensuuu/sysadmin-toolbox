param(
    [string]$Version = "1.0.0.0",
    [ValidateSet("x64", "x86", "ARM64", "All")]
    [string]$Platform = "x64",
    # Also create and push the git tag v<Version>, which starts a GitHub release
    [switch]$Tag
)

$ErrorActionPreference = "Stop"

$projectBuild = Join-Path $PSScriptRoot "SystemAdministrator ToolBox\Build.ps1"
if (-not (Test-Path -LiteralPath $projectBuild)) {
    throw "Project build script is missing: $projectBuild"
}

& $projectBuild -Version $Version -Platform $Platform -Tag:$Tag

param(
    [string]$Version = "1.0.0.0",
    [ValidateSet("x64", "x86", "ARM64")]
    [string]$Platform = "x64"
)

$projectBuild = Join-Path $PSScriptRoot "SystemAdministrator ToolBox\Build.ps1"
if (-not (Test-Path -LiteralPath $projectBuild)) {
    throw "Project build script is missing: $projectBuild"
}

& $projectBuild -Version $Version -Platform $Platform
exit $LASTEXITCODE

param(
    [string]$Version = "1.0.0.0",
    [ValidateSet("x64", "x86", "ARM64")]
    [string]$Platform = "x64"
)

& (Join-Path $PSScriptRoot "..\Build.ps1") -Version $Version -Platform $Platform
exit $LASTEXITCODE

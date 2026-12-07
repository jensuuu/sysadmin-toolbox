param(
    [string]$OutputDirectory = (Join-Path $PSScriptRoot "..\Assets")
)

$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing
Add-Type -AssemblyName System.Drawing.Common -ErrorAction SilentlyContinue

New-Item -ItemType Directory -Force -Path $OutputDirectory | Out-Null

function New-SysAdminBitmap {
    param([int]$Size)

    $bitmap = [System.Drawing.Bitmap]::new($Size, $Size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $graphics.Clear([System.Drawing.Color]::FromArgb(5, 10, 10, 10))

    $margin = [int]($Size * 0.045)
    $radius = [int]($Size * 0.19)
    $background = [System.Drawing.Drawing2D.GraphicsPath]::new()
    $background.AddArc($margin, $margin, $radius, $radius, 180, 90)
    $background.AddArc($Size - $margin - $radius, $margin, $radius, $radius, 270, 90)
    $background.AddArc($Size - $margin - $radius, $Size - $margin - $radius, $radius, $radius, 0, 90)
    $background.AddArc($margin, $Size - $margin - $radius, $radius, $radius, 90, 90)
    $background.CloseFigure()
    $graphics.FillPath([System.Drawing.Brushes]::Black, $background)
    $graphics.DrawPath([System.Drawing.Pen]::new([System.Drawing.Color]::FromArgb(35, 255, 255, 255), [Math]::Max(1, [int]($Size * 0.012))), $background)

    $green = [System.Drawing.Color]::FromArgb(0, 230, 118)
    $greenSoft = [System.Drawing.Color]::FromArgb(92, 255, 163)
    $terminalX = [int]($Size * 0.16)
    $terminalY = [int]($Size * 0.25)
    $terminalW = [int]($Size * 0.45)
    $terminalH = [int]($Size * 0.39)
    $terminalRadius = [int]($Size * 0.055)
    $terminal = [System.Drawing.Drawing2D.GraphicsPath]::new()
    $terminal.AddArc($terminalX, $terminalY, $terminalRadius, $terminalRadius, 180, 90)
    $terminal.AddArc($terminalX + $terminalW - $terminalRadius, $terminalY, $terminalRadius, $terminalRadius, 270, 90)
    $terminal.AddArc($terminalX + $terminalW - $terminalRadius, $terminalY + $terminalH - $terminalRadius, $terminalRadius, $terminalRadius, 0, 90)
    $terminal.AddArc($terminalX, $terminalY + $terminalH - $terminalRadius, $terminalRadius, $terminalRadius, 90, 90)
    $terminal.CloseFigure()
    $graphics.FillPath([System.Drawing.Brushes]::Black, $terminal)
    $graphics.DrawPath([System.Drawing.Pen]::new($green, [Math]::Max(2, [int]($Size * 0.025))), $terminal)

    $linePen = [System.Drawing.Pen]::new($greenSoft, [Math]::Max(2, [int]($Size * 0.027)))
    $linePen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $linePen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $graphics.DrawLines($linePen, [System.Drawing.Point[]]@(
        [System.Drawing.Point]::new([int]($Size * 0.25), [int]($Size * 0.38)),
        [System.Drawing.Point]::new([int]($Size * 0.32), [int]($Size * 0.445)),
        [System.Drawing.Point]::new([int]($Size * 0.25), [int]($Size * 0.51))))
    $graphics.DrawLine($linePen, [int]($Size * 0.37), [int]($Size * 0.51), [int]($Size * 0.47), [int]($Size * 0.51))

    $shield = [System.Drawing.Drawing2D.GraphicsPath]::new()
    $shieldPoints = [System.Drawing.Point[]]@(
        [System.Drawing.Point]::new([int]($Size * 0.70), [int]($Size * 0.20)),
        [System.Drawing.Point]::new([int]($Size * 0.86), [int]($Size * 0.26)),
        [System.Drawing.Point]::new([int]($Size * 0.84), [int]($Size * 0.57)),
        [System.Drawing.Point]::new([int]($Size * 0.70), [int]($Size * 0.77)),
        [System.Drawing.Point]::new([int]($Size * 0.56), [int]($Size * 0.57)),
        [System.Drawing.Point]::new([int]($Size * 0.54), [int]($Size * 0.26)))
    $shield.AddPolygon($shieldPoints)
    $graphics.FillPath([System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(12, 36, 23)), $shield)
    $graphics.DrawPath([System.Drawing.Pen]::new($green, [Math]::Max(2, [int]($Size * 0.025))), $shield)
    $graphics.DrawLines($linePen, [System.Drawing.Point[]]@(
        [System.Drawing.Point]::new([int]($Size * 0.62), [int]($Size * 0.48)),
        [System.Drawing.Point]::new([int]($Size * 0.68), [int]($Size * 0.54)),
        [System.Drawing.Point]::new([int]($Size * 0.79), [int]($Size * 0.39))))

    $graphics.Dispose()
    return $bitmap
}

$outputs = @{
    "AppIcon.png" = 256
    "InstallerLogo.png" = 256
    "Square150x150Logo.png" = 150
    "Square44x44Logo.png" = 44
    "StoreLogo.png" = 50
    "Wide310x150Logo.png" = 310
}

foreach ($output in $outputs.GetEnumerator()) {
    $bitmap = New-SysAdminBitmap $output.Value
    $path = Join-Path $OutputDirectory $output.Key
    $bitmap.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    $bitmap.Dispose()
}

$iconBitmap = New-SysAdminBitmap 256
$iconPath = Join-Path $OutputDirectory "AppIcon.ico"
$icon = [System.Drawing.Icon]::FromHandle($iconBitmap.GetHicon())
$stream = [System.IO.File]::Open($iconPath, [System.IO.FileMode]::Create)
$icon.Save($stream)
$stream.Dispose()
$icon.Dispose()
$iconBitmap.Dispose()

Write-Host "Generated app icon assets in $OutputDirectory" -ForegroundColor Green

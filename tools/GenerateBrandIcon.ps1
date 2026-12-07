param(
    [string]$IconPath = (Join-Path $PSScriptRoot "..\MFAAvalonia\Assets\logo.ico"),
    [string]$PngPath = (Join-Path $PSScriptRoot "..\docs\images\mubaiflow-logo_512x512.png")
)

$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing

function New-RoundedRectanglePath {
    param([System.Drawing.RectangleF]$Rect, [float]$Radius)

    $diameter = $Radius * 2
    $path = [System.Drawing.Drawing2D.GraphicsPath]::new()
    $path.AddArc($Rect.X, $Rect.Y, $diameter, $diameter, 180, 90)
    $path.AddArc($Rect.Right - $diameter, $Rect.Y, $diameter, $diameter, 270, 90)
    $path.AddArc($Rect.Right - $diameter, $Rect.Bottom - $diameter, $diameter, $diameter, 0, 90)
    $path.AddArc($Rect.X, $Rect.Bottom - $diameter, $diameter, $diameter, 90, 90)
    $path.CloseFigure()
    return $path
}

function New-BrandBitmap {
    param([int]$Size)

    $bitmap = [System.Drawing.Bitmap]::new($Size, $Size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $graphics.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $graphics.Clear([System.Drawing.Color]::Transparent)

    $inset = [float]($Size * 0.03)
    $rect = [System.Drawing.RectangleF]::new($inset, $inset, $Size - 2 * $inset, $Size - 2 * $inset)
    $backgroundPath = New-RoundedRectanglePath -Rect $rect -Radius ([float]($Size * 0.205))
    $background = [System.Drawing.Drawing2D.LinearGradientBrush]::new(
        $rect,
        [System.Drawing.ColorTranslator]::FromHtml("#176A73"),
        [System.Drawing.ColorTranslator]::FromHtml("#092F3A"),
        45.0)
    $graphics.FillPath($background, $backgroundPath)

    $foregroundPath = [System.Drawing.Drawing2D.GraphicsPath]::new()
    $foregroundPath.AddLines([System.Drawing.PointF[]]@(
        [System.Drawing.PointF]::new($Size * 0.23, $Size * 0.68),
        [System.Drawing.PointF]::new($Size * 0.23, $Size * 0.35),
        [System.Drawing.PointF]::new($Size * 0.39, $Size * 0.55),
        [System.Drawing.PointF]::new($Size * 0.50, $Size * 0.37),
        [System.Drawing.PointF]::new($Size * 0.61, $Size * 0.55),
        [System.Drawing.PointF]::new($Size * 0.77, $Size * 0.35),
        [System.Drawing.PointF]::new($Size * 0.77, $Size * 0.68)
    ))
    $foregroundPen = [System.Drawing.Pen]::new(
        [System.Drawing.ColorTranslator]::FromHtml("#F7FFFC"),
        [float]($Size * 0.094))
    $foregroundPen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $foregroundPen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $foregroundPen.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round
    $graphics.DrawPath($foregroundPen, $foregroundPath)

    $flowPath = [System.Drawing.Drawing2D.GraphicsPath]::new()
    $flowPath.AddBezier(
        [System.Drawing.PointF]::new($Size * 0.23, $Size * 0.80),
        [System.Drawing.PointF]::new($Size * 0.40, $Size * 0.70),
        [System.Drawing.PointF]::new($Size * 0.57, $Size * 0.86),
        [System.Drawing.PointF]::new($Size * 0.78, $Size * 0.70))
    $flowPen = [System.Drawing.Pen]::new(
        [System.Drawing.ColorTranslator]::FromHtml("#79E1CF"),
        [float]([Math]::Max(1.5, $Size * 0.043)))
    $flowPen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $flowPen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $graphics.DrawPath($flowPen, $flowPath)

    $flowPen.Dispose()
    $foregroundPen.Dispose()
    $foregroundPath.Dispose()
    $background.Dispose()
    $backgroundPath.Dispose()
    $graphics.Dispose()
    return $bitmap
}

$iconDirectory = Split-Path -Parent $IconPath
$pngDirectory = Split-Path -Parent $PngPath
[System.IO.Directory]::CreateDirectory($iconDirectory) | Out-Null
[System.IO.Directory]::CreateDirectory($pngDirectory) | Out-Null

$preview = New-BrandBitmap -Size 512
$preview.Save($PngPath, [System.Drawing.Imaging.ImageFormat]::Png)
$preview.Dispose()

$sizes = @(16, 20, 24, 32, 40, 48, 64, 128, 256)
$images = foreach ($size in $sizes) {
    $bitmap = New-BrandBitmap -Size $size
    $stream = [System.IO.MemoryStream]::new()
    $bitmap.Save($stream, [System.Drawing.Imaging.ImageFormat]::Png)
    $bitmap.Dispose()
    $bytes = $stream.ToArray()
    $stream.Dispose()
    [PSCustomObject]@{ Size = $size; Bytes = $bytes }
}

$output = [System.IO.MemoryStream]::new()
$writer = [System.IO.BinaryWriter]::new($output)
$writer.Write([uint16]0)
$writer.Write([uint16]1)
$writer.Write([uint16]$images.Count)

$imageOffset = 6 + 16 * $images.Count
foreach ($image in $images) {
    $dimension = if ($image.Size -eq 256) { 0 } else { $image.Size }
    $writer.Write([byte]$dimension)
    $writer.Write([byte]$dimension)
    $writer.Write([byte]0)
    $writer.Write([byte]0)
    $writer.Write([uint16]1)
    $writer.Write([uint16]32)
    $writer.Write([uint32]$image.Bytes.Length)
    $writer.Write([uint32]$imageOffset)
    $imageOffset += $image.Bytes.Length
}

foreach ($image in $images) {
    $writer.Write($image.Bytes)
}

$writer.Flush()
[System.IO.File]::WriteAllBytes($IconPath, $output.ToArray())
$writer.Dispose()
$output.Dispose()

Write-Output "Generated $IconPath"
Write-Output "Generated $PngPath"

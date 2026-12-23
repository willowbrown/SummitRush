# Draws the game icon: Assets/Icon/SummitRush.png and SummitRush.ico
Add-Type -AssemblyName System.Drawing
$root = Split-Path $PSScriptRoot -Parent
$folder = Join-Path $root 'Assets\Icon'
New-Item -ItemType Directory -Force $folder | Out-Null

# The picture is a shot from the game itself (run SummitRush.exe -selftest <folder> -icon).
$shot = [System.Drawing.Image]::FromFile((Join-Path $PSScriptRoot 'icon-source.png'))
$size = 1024
$bmp = New-Object System.Drawing.Bitmap $size, $size
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = 'AntiAlias'
$g.InterpolationMode = 'HighQualityBicubic'
$g.PixelOffsetMode = 'HighQuality'

# Rounded badge
$r = 190
$badge = New-Object System.Drawing.Drawing2D.GraphicsPath
$badge.AddArc(16, 16, $r, $r, 180, 90)
$badge.AddArc(1008 - $r, 16, $r, $r, 270, 90)
$badge.AddArc(1008 - $r, 1008 - $r, $r, $r, 0, 90)
$badge.AddArc(16, 1008 - $r, $r, $r, 90, 90)
$badge.CloseFigure()
$g.SetClip($badge)
$g.DrawImage($shot, (New-Object System.Drawing.Rectangle 0, 0, $size, $size))
$g.ResetClip()
$pen = New-Object System.Drawing.Pen ([System.Drawing.Color]::White), 22
$g.DrawPath($pen, $badge)
$pen.Dispose()
$shot.Dispose()
$g.Dispose()
$bmp.Save((Join-Path $folder 'SummitRush.png'), [System.Drawing.Imaging.ImageFormat]::Png)

# Multi-size .ico with PNG-compressed entries
$sizes = 16, 24, 32, 48, 64, 128, 256
$images = foreach ($s in $sizes) {
    $small = New-Object System.Drawing.Bitmap $s, $s
    $gs = [System.Drawing.Graphics]::FromImage($small)
    $gs.InterpolationMode = 'HighQualityBicubic'
    $gs.PixelOffsetMode = 'HighQuality'
    $gs.DrawImage($bmp, 0, 0, $s, $s)
    $gs.Dispose()
    $ms = New-Object System.IO.MemoryStream
    $small.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $small.Dispose()
    , $ms.ToArray()
}
$out = New-Object System.IO.BinaryWriter ([System.IO.File]::Create((Join-Path $root 'SummitRush.ico')))
$out.Write([uint16]0); $out.Write([uint16]1); $out.Write([uint16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $out.Write([byte]($sizes[$i] % 256)); $out.Write([byte]($sizes[$i] % 256))
    $out.Write([byte]0); $out.Write([byte]0)
    $out.Write([uint16]1); $out.Write([uint16]32)
    $out.Write([uint32]$images[$i].Length); $out.Write([uint32]$offset)
    $offset += $images[$i].Length
}
foreach ($img in $images) { $out.Write([byte[]]$img) }
$out.Dispose()
$bmp.Dispose()
"Icon written to $folder and $root\SummitRush.ico"

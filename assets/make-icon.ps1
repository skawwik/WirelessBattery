Add-Type -AssemblyName System.Drawing
$ErrorActionPreference = 'Stop'
$outDir = Join-Path $PSScriptRoot '..\assets'
$outDir = [IO.Path]::GetFullPath($outDir)
New-Item -ItemType Directory -Force $outDir | Out-Null

function New-RoundedPath([float]$x, [float]$y, [float]$w, [float]$h, [float]$r) {
    $p = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = $r * 2
    $p.AddArc($x, $y, $d, $d, 180, 90)
    $p.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $p.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $p.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $p.CloseFigure()
    return $p
}

$S = 1024
$bmp = New-Object System.Drawing.Bitmap($S, $S, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = 'AntiAlias'
$g.PixelOffsetMode = 'HighQuality'
$g.Clear([System.Drawing.Color]::Transparent)

# Background rounded square with subtle vertical gradient
$bgPath = New-RoundedPath 36 36 952 952 220
$bgBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush([System.Drawing.PointF]::new(0,0), [System.Drawing.PointF]::new(0,$S), [System.Drawing.Color]::FromArgb(255,20,32,54), [System.Drawing.Color]::FromArgb(255,9,14,26))
$g.FillPath($bgBrush, $bgPath)
$edgePen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255,45,68,104), 16)
$g.DrawPath($edgePen, $bgPath)

# Glow behind battery
$glowBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(38, 52, 211, 153))
$g.FillEllipse($glowBrush, 130, 170, 760, 680)

# Battery body outline
$bodyPath = New-RoundedPath 180 330 560 370 78
$batteryPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255,226,232,240), 48)
$batteryPen.LineJoin = 'Round'
$g.DrawPath($batteryPen, $bodyPath)

# Battery cap
$capPath = New-RoundedPath 748 432 82 166 30
$capBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255,226,232,240))
$g.FillPath($capBrush, $capPath)

# Charge fill (~78%)
$fillW = 392
$fillPath = New-RoundedPath 238 388 ($fillW) 254 46
$fillBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush([System.Drawing.PointF]::new(238,388), [System.Drawing.PointF]::new(238+$fillW,642), [System.Drawing.Color]::FromArgb(255,110,231,183), [System.Drawing.Color]::FromArgb(255,16,185,129))
$g.FillPath($fillBrush, $fillPath)

# Lightning bolt
$bolt = @(
    [System.Drawing.PointF]::new(545, 205),
    [System.Drawing.PointF]::new(385, 500),
    [System.Drawing.PointF]::new(505, 500),
    [System.Drawing.PointF]::new(455, 760),
    [System.Drawing.PointF]::new(665, 420),
    [System.Drawing.PointF]::new(545, 420),
    [System.Drawing.PointF]::new(615, 205)
)
$boltPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255,8,15,30), 34)
$boltPen.LineJoin = 'Round'
$boltBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255,250,204,21))
$g.FillPolygon($boltBrush, $bolt)
$g.DrawPolygon($boltPen, $bolt)

$g.Dispose()

$sizes = @(16, 20, 24, 32, 40, 48, 64, 128, 256)
$pngs = @()
foreach ($sz in $sizes) {
    $b = New-Object System.Drawing.Bitmap($sz, $sz, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $gg = [System.Drawing.Graphics]::FromImage($b)
    $gg.InterpolationMode = 'HighQualityBicubic'
    $gg.SmoothingMode = 'HighQuality'
    $gg.PixelOffsetMode = 'HighQuality'
    $gg.CompositingQuality = 'HighQuality'
    $gg.DrawImage($bmp, 0, 0, $sz, $sz)
    $gg.Dispose()
    $ms = New-Object System.IO.MemoryStream
    $b.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $pngs += ,@($sz, $ms.ToArray())
    $ms.Dispose(); $b.Dispose()
}
$bmp.Save((Join-Path $outDir 'app-256.png'), [System.Drawing.Imaging.ImageFormat]::Png)
$bmp.Dispose()

$icoPath = Join-Path $outDir 'app.ico'
$fs = [System.IO.File]::Create($icoPath)
$bw = New-Object System.IO.BinaryWriter($fs)
$bw.Write([UInt16]0); $bw.Write([UInt16]1); $bw.Write([UInt16]$pngs.Count)
$offset = 6 + 16 * $pngs.Count
foreach ($entry in $pngs) {
    $sz = $entry[0]; $data = $entry[1]
    $bw.Write([Byte]($(if ($sz -ge 256) { 0 } else { $sz })))
    $bw.Write([Byte]($(if ($sz -ge 256) { 0 } else { $sz })))
    $bw.Write([Byte]0); $bw.Write([Byte]0)
    $bw.Write([UInt16]1); $bw.Write([UInt16]32)
    $bw.Write([UInt32]$data.Length); $bw.Write([UInt32]$offset)
    $offset += $data.Length
}
foreach ($entry in $pngs) { $bw.Write($entry[1]) }
$bw.Dispose(); $fs.Dispose()
"ICO: $icoPath ($((Get-Item $icoPath).Length) bytes)"

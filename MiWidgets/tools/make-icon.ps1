# Generates app.ico (purple rounded square with four white tiles) at several sizes.
# Adapted from Soundboard's tools/make-icon.ps1.
param([string]$Out = "$PSScriptRoot\..\app.ico")
Add-Type -AssemblyName System.Drawing

function New-RoundRect([float]$x, [float]$y, [float]$w, [float]$h, [float]$r) {
    $p = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = 2 * $r
    $p.AddArc($x, $y, $d, $d, 180, 90); $p.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $p.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90); $p.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $p.CloseFigure(); return $p
}

$sizes = 16, 24, 32, 48, 64, 256
$pngs = foreach ($s in $sizes) {
    $bmp = New-Object System.Drawing.Bitmap $s, $s
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'; $g.Clear([System.Drawing.Color]::Transparent)
    $m = [Math]::Max(1, $s * 0.03)
    $rect = New-RoundRect $m $m ($s - 2 * $m) ($s - 2 * $m) ($s * 0.24)
    $br = New-Object System.Drawing.Drawing2D.LinearGradientBrush (New-Object System.Drawing.PointF 0, 0), (New-Object System.Drawing.PointF $s, $s), ([System.Drawing.Color]::FromArgb(255, 0x9A, 0x8C, 0xFF)), ([System.Drawing.Color]::FromArgb(255, 0x6A, 0x55, 0xE8))
    $g.FillPath($br, $rect)
    # four tiles (2x2), the top-right one gold like the widgets' accent
    $t = $s * 0.25; $gap = $s * 0.09; $o = ($s - 2 * $t - $gap) / 2; $rr = [Math]::Max(0.8, $s * 0.05)
    foreach ($ij in @(@(0,0),@(1,0),@(0,1),@(1,1))) {
        $x = $o + $ij[0] * ($t + $gap); $y = $o + $ij[1] * ($t + $gap)
        $c = if ($ij[0] -eq 1 -and $ij[1] -eq 0) { [System.Drawing.Color]::FromArgb(255, 0xF2, 0xD3, 0x9C) } else { [System.Drawing.Color]::White }
        $tb = New-Object System.Drawing.SolidBrush $c
        $g.FillPath($tb, (New-RoundRect $x $y $t $t $rr))
    }
    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    , $ms.ToArray()
}

$fs = [System.IO.File]::Create($Out); $w = New-Object System.IO.BinaryWriter $fs
$w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $s = $sizes[$i]; $b = if ($s -ge 256) { 0 } else { $s }
    $w.Write([byte]$b); $w.Write([byte]$b); $w.Write([byte]0); $w.Write([byte]0)
    $w.Write([uint16]1); $w.Write([uint16]32); $w.Write([uint32]$pngs[$i].Length); $w.Write([uint32]$offset)
    $offset += $pngs[$i].Length
}
foreach ($p in $pngs) { $w.Write($p) }
$w.Close()
"Icon written: $Out"

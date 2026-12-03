# Item icons of the mod's special arrows (UIAtlases/ItemIconAtlas/<item>.png, 160x160: the game builds its item icon
# atlas from mods' UIAtlases/ItemIconAtlas folders, ModManager.ModAtlasesDefaults; a plain ItemIcons folder is ignored):
# the vanilla iron arrow with the head recoloured (the wooden shaft keeps its colour) and an emblem in the corner,
# so the arrows can be told apart in the R ammo wheel (it ignores CustomIconTint).
# Run: & Source/gen_arrow_icons.ps1
param([string]$Out = (Join-Path $PSScriptRoot '..\UIAtlases\ItemIconAtlas'))
Add-Type -AssemblyName System.Drawing
$src = Join-Path $PSScriptRoot '..\..\..\Data\ItemIcons\ammoArrowIron.png'
if (-not (Test-Path $Out)) { New-Item -ItemType Directory $Out | Out-Null }

function Emblem($g, [string]$kind, [Drawing.Color]$c) {
    $g.SmoothingMode = 'AntiAlias'
    $outline = New-Object Drawing.Pen([Drawing.Color]::FromArgb(230, 0, 0, 0), 5); $outline.LineJoin = 'Round'
    $fill = New-Object Drawing.SolidBrush($c)
    $p = New-Object Drawing.Drawing2D.GraphicsPath
    switch ($kind) {
        'shock' {   # a lightning bolt
            $pts = @(28,92, 54,92, 40,118, 70,84, 50,84, 62,60)
            $arr = @(); for ($i = 0; $i -lt $pts.Length; $i += 2) { $arr += New-Object Drawing.PointF($pts[$i], $pts[$i + 1]) }
            $p.AddPolygon([Drawing.PointF[]]$arr)
        }
        'acid' {    # two drops
            foreach ($d in @(@(24, 84, 26), @(52, 100, 20))) {
                $x = $d[0]; $y = $d[1]; $s = $d[2]
                $q = New-Object Drawing.Drawing2D.GraphicsPath
                $q.AddBezier($x + $s / 2, $y, $x + $s / 2, $y + $s * 0.4, $x, $y + $s * 0.6, $x, $y + $s * 0.95)
                $q.AddArc($x, $y + $s * 0.45, $s, $s, 180, -180)
                $q.AddBezier($x + $s, $y + $s * 0.95, $x + $s, $y + $s * 0.6, $x + $s / 2, $y + $s * 0.4, $x + $s / 2, $y)
                $q.CloseFigure(); $p.AddPath($q, $false)
            }
        }
        'bleed' {   # three barbs (a serrated edge) over a drop
            foreach ($k in 0, 1, 2) {
                $x = 22 + $k * 16; $y = 72 + $k * 14
                $arr = @((New-Object Drawing.PointF($x, $y)), (New-Object Drawing.PointF(($x + 22), ($y + 4))), (New-Object Drawing.PointF(($x + 4), ($y + 16))))
                $p.AddPolygon([Drawing.PointF[]]$arr)
            }
        }
    }
    $g.DrawPath($outline, $p)
    $g.FillPath($fill, $p)
}

$arrows = @(
    @{ name = 'ammoArrowAposAcid';  color = [Drawing.Color]::FromArgb(110, 235, 60);  kind = 'acid' },
    @{ name = 'ammoArrowAposShock'; color = [Drawing.Color]::FromArgb(70, 170, 255);  kind = 'shock'; emblem = [Drawing.Color]::FromArgb(255, 230, 70) },
    @{ name = 'ammoArrowAposBleed'; color = [Drawing.Color]::FromArgb(225, 35, 50);   kind = 'bleed' }
)
foreach ($a in $arrows) {
    $bmp = New-Object Drawing.Bitmap($src)
    $t = $a.color
    for ($y = 0; $y -lt $bmp.Height; $y++) {
        for ($x = 0; $x -lt $bmp.Width; $x++) {
            $px = $bmp.GetPixel($x, $y)
            if ($px.A -lt 8) { continue }
            # the wooden shaft is orange (hue 10..50, saturated): keep it; the metal head is grey / bluish: recolour it
            if ($px.GetSaturation() -gt 0.3 -and $px.GetHue() -ge 10 -and $px.GetHue() -le 50) { continue }
            $l = $px.GetBrightness()
            $k = [Math]::Min(1.0, $l * 1.45)
            $hi = [Math]::Max(0.0, ($l - 0.75) * 2.2)   # keep the bright edge highlights
            $r = [int][Math]::Min(255, $t.R * $k + 255 * $hi)
            $gg = [int][Math]::Min(255, $t.G * $k + 255 * $hi)
            $b = [int][Math]::Min(255, $t.B * $k + 255 * $hi)
            $bmp.SetPixel($x, $y, [Drawing.Color]::FromArgb($px.A, $r, $gg, $b))
        }
    }
    $g = [Drawing.Graphics]::FromImage($bmp)
    $ec = if ($a.emblem) { $a.emblem } else { $a.color }
    Emblem $g $a.kind $ec
    $g.Dispose()
    $bmp.Save((Join-Path $Out ($a.name + '.png')), [Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
}
"ok: " + $arrows.Count + " icons in $Out"

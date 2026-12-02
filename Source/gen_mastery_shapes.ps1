# Draws the shapes of the Weapon Mastery window's skill cards (Source/AposMastery.cs, XUiC_AposMastery): white on
# transparent, 128x128, tinted in game. Fill, outline and dashed outline (a locked tier) for every kind:
#   sq = a normal skill, dia = a notable one (changes the mechanic), circ = a minor skill, hex = a hybrid.
# Run: & Source/gen_mastery_shapes.ps1   (writes UIAtlases/UIAtlas/ui_apos_ms_<kind>[_line|_dash].png)
param([string]$Out = (Join-Path $PSScriptRoot '..\UIAtlases\UIAtlas'))
Add-Type -AssemblyName System.Drawing
$S = 128

function Save-Shape([string]$name, [scriptblock]$path, [string]$mode) {
    $bmp = New-Object Drawing.Bitmap $S, $S, ([Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'; $g.PixelOffsetMode = 'HighQuality'
    $g.Clear([Drawing.Color]::Transparent)
    $p = & $path
    if ($mode -eq 'fill') { $g.FillPath([Drawing.Brushes]::White, $p) }
    else {
        $pen = New-Object Drawing.Pen([Drawing.Color]::White, 7)
        $pen.LineJoin = 'Miter'
        if ($mode -eq 'dash') { $pen.DashPattern = [float[]]@(2.2, 1.6) }
        $g.DrawPath($pen, $p)
    }
    $g.Dispose()
    $bmp.Save((Join-Path $Out "$name.png"), [Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
}

function Poly([float[]]$xy) {
    $p = New-Object Drawing.Drawing2D.GraphicsPath
    $pts = @(); for ($i = 0; $i -lt $xy.Length; $i += 2) { $pts += New-Object Drawing.PointF($xy[$i], $xy[$i + 1]) }
    $p.AddPolygon([Drawing.PointF[]]$pts); return $p
}

$shapes = [ordered]@{
    sq   = { Poly @(6,6, 122,6, 122,122, 6,122) }
    dia  = { Poly @(64,4, 124,64, 64,124, 4,64) }
    circ = { $p = New-Object Drawing.Drawing2D.GraphicsPath; $p.AddEllipse(6, 6, 116, 116); $p }
    hex  = { Poly @(64,4, 118,34, 118,94, 64,124, 10,94, 10,34) }
}
foreach ($k in $shapes.Keys) {
    Save-Shape "ui_apos_ms_$k" $shapes[$k] 'fill'
    Save-Shape "ui_apos_ms_${k}_line" $shapes[$k] 'line'
    Save-Shape "ui_apos_ms_${k}_dash" $shapes[$k] 'dash'
}
"ok: " + ($shapes.Count * 3) + " shapes in $Out"

# Regenerates the sleeping creature artwork (cloud, puff, letter and dot) from
# src/AppData/GameBoard/SleepArt.json (Windows, PowerShell 7). The shapes are original to this game.
Add-Type -AssemblyName System.Drawing

$appData = Join-Path $PSScriptRoot '../src/AppData'
$art = Get-Content (Join-Path $appData 'GameBoard/SleepArt.json') -Raw | ConvertFrom-Json
$folder = Join-Path $appData $art.folder
$null = New-Item -ItemType Directory -Force $folder

function Get-Color([string]$hex) { [System.Drawing.ColorTranslator]::FromHtml($hex) }

function Save-Art([string]$name, [int]$width, [int]$height, [scriptblock]$draw) {
    $bitmap = [System.Drawing.Bitmap]::new($width, $height)
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.SmoothingMode = 'AntiAlias'
    $graphics.PixelOffsetMode = 'HighQuality'
    & $draw $graphics
    $bitmap.Save((Join-Path $folder "$name.png"), [System.Drawing.Imaging.ImageFormat]::Png)
    $graphics.Dispose()
    $bitmap.Dispose()
    "$($art.folder)/${name}.png: ${width}x$height"
}

# A cloud is a heap of circles. Outlining them all before filling them leaves only the outer edge.
function Add-Cloud($graphics, $circles) {
    $outline = [System.Drawing.SolidBrush]::new((Get-Color $art.outlineColor))
    $shade = [System.Drawing.SolidBrush]::new((Get-Color $art.cloudShadeColor))
    $fill = [System.Drawing.SolidBrush]::new((Get-Color $art.cloudColor))
    $edge = $art.outlineWidth
    foreach ($c in $circles) {
        $r = $c[2] + $edge
        $graphics.FillEllipse($outline, $c[0] - $r, $c[1] - $r, 2 * $r, 2 * $r)
    }
    foreach ($c in $circles) {
        $graphics.FillEllipse($shade, $c[0] - $c[2], $c[1] - $c[2], 2 * $c[2], 2 * $c[2])
    }
    # A lighter circle set up and to the left leaves a shaded lower rim.
    foreach ($c in $circles) {
        $r = $c[2] * 0.9
        $graphics.FillEllipse($fill, $c[0] - $r - $c[2] * 0.05, $c[1] - $r - $c[2] * 0.08, 2 * $r, 2 * $r)
    }
    $outline.Dispose(); $shade.Dispose(); $fill.Dispose()
}

function Get-Polygon($points, [float]$dx = 0, [float]$dy = 0) {
    $path = [System.Drawing.Drawing2D.GraphicsPath]::new()
    $path.AddPolygon([System.Drawing.PointF[]]@($points | ForEach-Object {
        [System.Drawing.PointF]::new($_[0] + $dx, $_[1] + $dy) }))
    $path
}

# A thick outline, with a copy of it below and to the right for depth.
function Add-Raised($graphics, [scriptblock]$shape) {
    $outline = [System.Drawing.SolidBrush]::new((Get-Color $art.letterOutlineColor))
    $fill = [System.Drawing.SolidBrush]::new((Get-Color $art.letterColor))
    $pen = [System.Drawing.Pen]::new((Get-Color $art.letterOutlineColor), [float](2 * $art.outlineWidth))
    $pen.LineJoin = 'Round'
    $depth = $art.outlineWidth
    $back = & $shape $depth $depth
    $graphics.DrawPath($pen, $back)
    $graphics.FillPath($outline, $back)
    $front = & $shape 0 0
    $graphics.DrawPath($pen, $front)
    $graphics.FillPath($fill, $front)
    $outline.Dispose(); $fill.Dispose(); $pen.Dispose(); $back.Dispose(); $front.Dispose()
}

Save-Art 'Cloud' 320 232 {
    param($g)
    Add-Cloud $g @(
        @(70, 128, 52), @(112, 84, 56), @(184, 72, 54), @(244, 104, 56),
        @(236, 152, 50), @(172, 164, 54), @(104, 164, 48), @(160, 118, 72))
}

Save-Art 'Puff' 96 80 {
    param($g)
    Add-Cloud $g @(@(32, 45, 20), @(54, 33, 21), @(66, 48, 18), @(46, 50, 19))
}

Save-Art 'Z' 128 128 {
    param($g)
    $points = @(@(20, 14), @(108, 14), @(108, 38), @(62, 86), @(104, 86), @(104, 112),
        @(14, 112), @(14, 90), @(62, 40), @(20, 40))
    Add-Raised $g { param($dx, $dy) Get-Polygon $points $dx $dy }
    $shine = [System.Drawing.SolidBrush]::new((Get-Color $art.letterShineColor))
    $g.FillRectangle($shine, 27, 19, 72, 7)
    $shine.Dispose()
}

Save-Art 'Dot' 48 48 {
    param($g)
    Add-Raised $g {
        param($dx, $dy)
        $path = [System.Drawing.Drawing2D.GraphicsPath]::new()
        $path.AddEllipse([float](9 + $dx), [float](9 + $dy), [float]22, [float]22)
        $path
    }
}

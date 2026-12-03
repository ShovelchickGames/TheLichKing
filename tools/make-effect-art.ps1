# Regenerates the Fireball artwork (flame, smoke, embers and impact) from
# src/AppData/Effects/Fireball/FireballArt.json (Windows, PowerShell 7). The shapes are original to this game.
Add-Type -AssemblyName System.Drawing

$appData = Join-Path $PSScriptRoot '../src/AppData'
$art = Get-Content (Join-Path $appData 'Effects/Fireball/FireballArt.json') -Raw | ConvertFrom-Json
$folder = Join-Path $appData $art.folder
$null = New-Item -ItemType Directory -Force $folder

function Get-Color([string]$hex, [int]$alpha = 255) {
    [System.Drawing.Color]::FromArgb($alpha, [System.Drawing.ColorTranslator]::FromHtml($hex))
}

function Save-Art([string]$name, [int]$size, [scriptblock]$draw) {
    $bitmap = [System.Drawing.Bitmap]::new($size, $size)
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.SmoothingMode = 'AntiAlias'
    $graphics.PixelOffsetMode = 'HighQuality'
    & $draw $graphics ($size / 2.0)
    $bitmap.Save((Join-Path $folder "$name.png"), [System.Drawing.Imaging.ImageFormat]::Png)
    $graphics.Dispose()
    $bitmap.Dispose()
    "$($art.folder)/${name}.png: ${size}x$size"
}

# A circle that fades from its middle to nothing at its edge.
function Add-Glow($graphics, [float]$x, [float]$y, [float]$radius, [string]$color, [int]$alpha = 255, [float]$aspect = 1) {
    $path = [System.Drawing.Drawing2D.GraphicsPath]::new()
    $height = $radius * $aspect
    $path.AddEllipse($x - $radius, $y - $height, 2 * $radius, 2 * $height)
    $brush = [System.Drawing.Drawing2D.PathGradientBrush]::new($path)
    $brush.CenterColor = Get-Color $color $alpha
    $brush.SurroundColors = [System.Drawing.Color[]]@(Get-Color $color 0)
    $graphics.FillPath($brush, $path)
    $brush.Dispose()
    $path.Dispose()
}

# Seeded clusters of soft lobes give fire and smoke irregular, repeatable edges.
function Add-Turbulence($g, [int]$seed, [int]$count, [float]$x, [float]$y,
    [float]$spreadX, [float]$spreadY, [float]$radius, [string[]]$palette, [int]$alpha) {
    $random = [Random]::new($seed)
    for ($i = 0; $i -lt $count; $i++) {
        $angle = $random.NextDouble() * 2 * [Math]::PI
        $distance = [Math]::Sqrt($random.NextDouble())
        $px = $x + [Math]::Cos($angle) * $distance * $spreadX
        $py = $y + [Math]::Sin($angle) * $distance * $spreadY
        $lobe = $radius * (0.25 + 0.75 * $random.NextDouble())
        Add-Glow $g $px $py $lobe $palette[$random.Next($palette.Length)] $alpha (0.5 + $random.NextDouble() * 0.7)
    }
}

Save-Art 'Ball' 256 {
    param($g, $c)
    Add-Glow $g ($c + 25) $c 99 $art.glowColor 145 0.85
    Add-Turbulence $g 651 145 95 127 58 24 33 @($art.emberColor, $art.glowColor, $art.flameColor) 200
    Add-Turbulence $g 637 72 120 126 73 15 24 @($art.glowColor, $art.flameColor, $art.coreColor) 195
    Add-Glow $g 163 126 59 $art.flameColor 255 0.66
    Add-Turbulence $g 141 50 159 126 35 23 23 @($art.flameColor, $art.coreColor, $art.heartColor) 218
    Add-Glow $g 173 125 37 $art.heartColor 255 0.68
}

Save-Art 'Smoke' 192 {
    param($g, $c)
    Add-Turbulence $g 29 125 $c $c 53 49 34 @($art.smokeShadowColor, $art.smokeLightColor) 112
    Add-Turbulence $g 99 19 85 113 51 33 12 @($art.emberColor, $art.glowColor) 125
}

Save-Art 'Ember' 64 {
    param($g, $c)
    Add-Glow $g $c $c 31 $art.emberColor 185 0.32
    Add-Glow $g 38 $c 23 $art.flameColor 255 0.24
    Add-Glow $g 44 $c 12 $art.heartColor 255 0.32
}

Save-Art 'Burst' 256 {
    param($g, $c)
    Add-Glow $g $c $c 114 $art.emberColor 138
    Add-Turbulence $g 56 135 126 123 83 77 36 @($art.emberColor, $art.glowColor, $art.flameColor) 209
    Add-Turbulence $g 65 95 127 130 56 49 27 @($art.glowColor, $art.flameColor, $art.coreColor) 228
    Add-Turbulence $g 102 30 122 132 39 34 27 @($art.coreColor, $art.heartColor) 218
}

Save-Art 'Flash' 256 {
    param($g, $c)
    Add-Glow $g $c $c 125 $art.glowColor 190
    Add-Glow $g $c $c 88 $art.coreColor 235
    Add-Glow $g $c $c 58 $art.heartColor
}

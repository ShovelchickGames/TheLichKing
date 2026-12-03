# Regenerates the title words and Play button images from src/AppData/Game/TitleScreen/TitleScreenArt.json
# (Windows, PowerShell 7). Each word image is trimmed to its letters, so the game can size it exactly.
Add-Type -AssemblyName System.Drawing

$appData = Join-Path $PSScriptRoot '../src/AppData'
$art = Get-Content (Join-Path $appData 'Game/TitleScreen/TitleScreenArt.json') -Raw | ConvertFrom-Json
$family = [System.Drawing.FontFamily]::new($art.font)

function Get-WordPath([string]$text, [float]$size) {
    $path = [System.Drawing.Drawing2D.GraphicsPath]::new()
    $path.AddString($text, $family, 0, $size, [System.Drawing.PointF]::new(0, 0),
        [System.Drawing.StringFormat]::GenericTypographic)
    $path
}

function Save-Image([int]$width, [int]$height, $path, [float]$x, [float]$y,
    [string]$color, [string]$background, [string]$file) {
    $bitmap = [System.Drawing.Bitmap]::new($width, $height)
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.SmoothingMode = 'AntiAlias'
    $graphics.PixelOffsetMode = 'HighQuality'
    if ($background) { $graphics.Clear([System.Drawing.ColorTranslator]::FromHtml($background)) }
    $brush = [System.Drawing.SolidBrush]::new([System.Drawing.ColorTranslator]::FromHtml($color))
    $graphics.TranslateTransform($x, $y)
    $graphics.FillPath($brush, $path)
    $bitmap.Save((Join-Path $appData $file), [System.Drawing.Imaging.ImageFormat]::Png)
    $brush.Dispose()
    $graphics.Dispose()
    $bitmap.Dispose()
    "${file}: ${width}x$height"
}

# Pick the size that gives the main word its image width; the top word is sized relative to it.
$mainSize = 1000 * $art.mainWord.imageWidth / (Get-WordPath $art.mainWord.text 1000).GetBounds().Width

foreach ($word in @(@{ Art = $art.mainWord; Size = $mainSize },
                    @{ Art = $art.topWord; Size = $mainSize * $art.topWord.sizeRatio })) {
    $path = Get-WordPath $word.Art.text $word.Size
    $bounds = $path.GetBounds()
    Save-Image ([Math]::Ceiling($bounds.Width)) ([Math]::Ceiling($bounds.Height)) $path (-$bounds.X) (-$bounds.Y) `
        $art.textColor '' $word.Art.file
}

$button = $art.playButton
$path = Get-WordPath $button.text $button.fontSize
$bounds = $path.GetBounds()
# Centre on the height of the capital and ascender, so a descender does not lift the word.
$upper = (Get-WordPath $button.capText $button.fontSize).GetBounds()
Save-Image $button.imageWidth $button.imageHeight $path `
    (($button.imageWidth - $bounds.Width) / 2 - $bounds.X) (($button.imageHeight - $upper.Height) / 2 - $upper.Y) `
    $button.textColor $button.backgroundColor $button.file

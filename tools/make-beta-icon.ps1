# 261203_code
# 261203_documentation

# Draws the placeholder icon of the Beta set, src/AppData/Set/Beta/Icon.png: a 64x64 hexagon in the colour of the
# other sets' placeholder icons (Windows, PowerShell 7). Replace it with real art when there is some.
Add-Type -AssemblyName System.Drawing
$folder = Join-Path $PSScriptRoot '../src/AppData/Set'
$sample = [System.Drawing.Bitmap]::new((Join-Path $folder 'TheDragon/Icon.png'))
$color = $sample.GetPixel(32, 12)
$sample.Dispose()
$bitmap = [System.Drawing.Bitmap]::new(64, 64, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$graphics = [System.Drawing.Graphics]::FromImage($bitmap)
$graphics.SmoothingMode = 'AntiAlias'
$points = 0..5 | ForEach-Object {
    $angle = [Math]::PI / 3 * $_ - [Math]::PI / 2
    [System.Drawing.PointF]::new(32 + 29 * [Math]::Cos($angle), 32 + 29 * [Math]::Sin($angle))
}
$graphics.FillPolygon([System.Drawing.SolidBrush]::new($color), [System.Drawing.PointF[]]$points)
$graphics.Dispose()
$bitmap.Save((Join-Path $folder 'Beta/Icon.png'), [System.Drawing.Imaging.ImageFormat]::Png)
$bitmap.Dispose()
'Beta/Icon.png written.'

param([Parameter(Mandatory)][string]$Source, [Parameter(Mandatory)][int]$Number)
Add-Type -AssemblyName System.Drawing, PresentationCore
$file = [System.IO.File]::OpenRead((Resolve-Path $Source))
$encoder = New-Object System.Windows.Media.Imaging.PngBitmapEncoder
$encoder.Frames.Add([System.Windows.Media.Imaging.BitmapDecoder]::Create($file, "None", "OnLoad").Frames[0])
$png = New-Object System.IO.MemoryStream
$encoder.Save($png); $file.Close()
$image = [System.Drawing.Bitmap]::new($png)
$minX = $image.Width; $minY = $image.Height; $maxX = -1; $maxY = -1
for ($y = 0; $y -lt $image.Height; $y++) {
    for ($x = 0; $x -lt $image.Width; $x++) {
        if ($image.GetPixel($x, $y).A -gt 8) {
            if ($x -lt $minX) { $minX = $x }; if ($x -gt $maxX) { $maxX = $x }
            if ($y -lt $minY) { $minY = $y }; if ($y -gt $maxY) { $maxY = $y }
        }
    }
}
$bounds = New-Object System.Drawing.Rectangle $minX, $minY, ($maxX - $minX + 1), ($maxY - $minY + 1)
$trimmed = $image.Clone($bounds, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$target = Join-Path $PSScriptRoot "..\HaveWeMet.Plugin\HuntPortraits\$Number.png"
$trimmed.Save($target, [System.Drawing.Imaging.ImageFormat]::Png)
$image.Dispose(); $trimmed.Dispose()
"Saved $Number.png ($($bounds.Width)x$($bounds.Height))"

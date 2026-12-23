param([Parameter(Mandatory)][int]$Number, [double]$Share = 0.08)
Add-Type -AssemblyName System.Drawing
$path = (Get-ChildItem (Join-Path $PSScriptRoot "..\..\HaveWeMet.Plugin\Frontend\Resources\HuntPortraits") -Recurse -Filter "* $Number.png").FullName
if (-not $path) { throw "There is no portrait for $Number." }
$source = [System.Drawing.Bitmap]::new([System.IO.MemoryStream]::new([System.IO.File]::ReadAllBytes($path)))
$padX = [int]($source.Width * $Share); $padY = [int]($source.Height * $Share)
$padded = New-Object System.Drawing.Bitmap ($source.Width + 2 * $padX), ($source.Height + 2 * $padY), ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$graphics = [System.Drawing.Graphics]::FromImage($padded)
$graphics.DrawImage($source, $padX, $padY, $source.Width, $source.Height)
$graphics.Dispose(); $source.Dispose()
$padded.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
"Padded $Number.png to $($padded.Width)x$($padded.Height)"
$padded.Dispose()

Add-Type -AssemblyName System.Drawing
$bmp = New-Object System.Drawing.Bitmap 192, 192
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.Clear([System.Drawing.Color]::FromArgb(13, 110, 253))
$font = New-Object System.Drawing.Font("Segoe UI Emoji", 70)
$brush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::White)
$g.DrawString("🏭", $font, $brush, 20, 30)
$bmp.Save("$PSScriptRoot\DashboardAdmin\wwwroot\icon-192.png", [System.Drawing.Imaging.ImageFormat]::Png)

$bmp512 = New-Object System.Drawing.Bitmap 512, 512
$g512 = [System.Drawing.Graphics]::FromImage($bmp512)
$g512.Clear([System.Drawing.Color]::FromArgb(13, 110, 253))
$font512 = New-Object System.Drawing.Font("Segoe UI Emoji", 200)
$g512.DrawString("🏭", $font512, $brush, 40, 80)
$bmp512.Save("$PSScriptRoot\DashboardAdmin\wwwroot\icon-512.png", [System.Drawing.Imaging.ImageFormat]::Png)

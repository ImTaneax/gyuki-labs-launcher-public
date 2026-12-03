<#
.SYNOPSIS
  Builds src\GyukiLabs.Launcher\Assets\GyukiLabs.ico from the official Gyuki Labs mark, exactly as the app draws it
  (Themes\Theme.xaml: Brand.White in C.Txt, Brand.Red in C.Red, 48x48 design box), on a transparent background.
  Frames: 16, 24, 32, 48, 64, 128, 256 px, each stored as PNG inside the ICO (Windows Vista and newer).
    powershell -NoProfile -ExecutionPolicy Bypass -File scripts\make-icon.ps1
#>
Add-Type -AssemblyName PresentationCore, WindowsBase
$root = Split-Path $PSScriptRoot -Parent
$theme = Get-Content (Join-Path $root 'src\GyukiLabs.Launcher\Themes\Theme.xaml') -Raw
function Pick($pattern) { if ($theme -match $pattern) { $Matches[1] } else { throw "not found in Theme.xaml: $pattern" } }
$white = Pick '<Geometry x:Key="Brand.White">([^<]+)</Geometry>'
$red = Pick '<Geometry x:Key="Brand.Red">([^<]+)</Geometry>'
$cTxt = Pick '<Color x:Key="C.Txt">([^<]+)</Color>'
$cRed = Pick '<Color x:Key="C.Red">([^<]+)</Color>'

$sizes = 16, 24, 32, 48, 64, 128, 256
$frames = foreach ($s in $sizes) {
    $dv = New-Object System.Windows.Media.DrawingVisual
    $dc = $dv.RenderOpen()
    # The mark spans 0..48 in both axes; a small margin keeps anti-aliased edges inside the frame.
    $pad = if ($s -le 24) { 0.5 } else { $s * 0.03 }
    $scale = ($s - 2 * $pad) / 48.0
    $dc.PushTransform((New-Object System.Windows.Media.TranslateTransform($pad, $pad)))
    $dc.PushTransform((New-Object System.Windows.Media.ScaleTransform($scale, $scale)))
    $conv = New-Object System.Windows.Media.BrushConverter
    $dc.DrawGeometry($conv.ConvertFromString($cTxt), $null, [System.Windows.Media.Geometry]::Parse($white))
    $dc.DrawGeometry($conv.ConvertFromString($cRed), $null, [System.Windows.Media.Geometry]::Parse($red))
    $dc.Pop(); $dc.Pop(); $dc.Close()
    $bmp = New-Object System.Windows.Media.Imaging.RenderTargetBitmap($s, $s, 96, 96, [System.Windows.Media.PixelFormats]::Pbgra32)
    $bmp.Render($dv)
    $enc = New-Object System.Windows.Media.Imaging.PngBitmapEncoder
    $enc.Frames.Add([System.Windows.Media.Imaging.BitmapFrame]::Create($bmp))
    $ms = New-Object System.IO.MemoryStream
    $enc.Save($ms)
    , @($s, $ms.ToArray())
}

$out = Join-Path $root 'src\GyukiLabs.Launcher\Assets\GyukiLabs.ico'
New-Item -ItemType Directory -Force (Split-Path $out) | Out-Null
$fs = [System.IO.File]::Create($out)
$w = New-Object System.IO.BinaryWriter($fs)
$w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$frames.Count)
$offset = 6 + 16 * $frames.Count
foreach ($f in $frames) {
    $s = $f[0]; $data = $f[1]
    $w.Write([byte]($s % 256)); $w.Write([byte]($s % 256))   # 256 is stored as 0
    $w.Write([byte]0); $w.Write([byte]0)
    $w.Write([uint16]1); $w.Write([uint16]32)
    $w.Write([uint32]$data.Length); $w.Write([uint32]$offset)
    $offset += $data.Length
}
foreach ($f in $frames) { $w.Write([byte[]]$f[1]) }
$w.Close()
# Preview sheet of every frame for review.
foreach ($f in $frames) { [System.IO.File]::WriteAllBytes((Join-Path $env:TEMP "gyuki-icon-$($f[0]).png"), $f[1]) }
"wrote $out ($((Get-Item $out).Length) bytes, frames: $($sizes -join ', '))"

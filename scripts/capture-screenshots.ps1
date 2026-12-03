<#
.SYNOPSIS
  Starts the built launcher, selects every page of the navigation with UI Automation and saves a real
  window capture of each (PrintWindow, so the window need not be in front), at each requested size.
    powershell -NoProfile -ExecutionPolicy Bypass -File scripts\capture-screenshots.ps1 [-Exe <path>] [-Out <dir>]
  Writes <Out>\<width>x<height>\NN-<page>.png and <Out>\index.json (page names, sizes, files).
#>
param(
  [string]$Exe = (Join-Path $PSScriptRoot "..\src\GyukiLabs.Launcher\bin\Release\net8.0-windows\GyukiLabs.Launcher.exe"),
  [string]$Out = (Join-Path $PSScriptRoot "..\artifacts\screenshots"),
  [string[]]$Sizes = @("1366x820", "1024x700", "1920x1080"),
  [int]$SettleMilliseconds = 900
)
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, System.Drawing
Add-Type @"
using System; using System.Runtime.InteropServices;
public static class Win {
  [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
  [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
  [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr h, IntPtr hdc, uint flags);
  [DllImport("user32.dll")] public static extern bool MoveWindow(IntPtr h, int x, int y, int w, int hgt, bool repaint);
  [DllImport("user32.dll")] public static extern uint GetDpiForWindow(IntPtr h);
}
"@

function Save-Capture($h, $file) {
  $r = New-Object Win+RECT
  [void][Win]::GetWindowRect($h, [ref]$r)
  $bmp = New-Object System.Drawing.Bitmap ($r.Right - $r.Left), ($r.Bottom - $r.Top)
  $g = [System.Drawing.Graphics]::FromImage($bmp); $hdc = $g.GetHdc()
  [void][Win]::PrintWindow($h, $hdc, 2)
  $g.ReleaseHdc($hdc); $g.Dispose(); $bmp.Save($file, [System.Drawing.Imaging.ImageFormat]::Png); $bmp.Dispose()
}

$Exe = (Resolve-Path $Exe).Path
New-Item -ItemType Directory -Force $Out | Out-Null
$proc = Start-Process $Exe -PassThru
try {
  $deadline = (Get-Date).AddSeconds(30)
  do { Start-Sleep -Milliseconds 300; $proc.Refresh() } while ($proc.MainWindowHandle -eq [IntPtr]::Zero -and (Get-Date) -lt $deadline)
  if ($proc.MainWindowHandle -eq [IntPtr]::Zero) { throw "The launcher window did not appear." }
  $hwnd = $proc.MainWindowHandle
  Start-Sleep -Milliseconds 1500
  $window = [System.Windows.Automation.AutomationElement]::FromHandle($hwnd)
  $navCond = New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::AutomationIdProperty, "NavList")
  $nav = $window
  $itemCond = New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::ControlTypeProperty, [System.Windows.Automation.ControlType]::RadioButton)
  $pages = "Overview","Projects","Graphics","Runtime","Shaders","Controls","Diagnostics","Backups","Updates","Community","Settings","About"
  $found = @($nav.FindAll([System.Windows.Automation.TreeScope]::Descendants, $itemCond))
  $items = @($pages | ForEach-Object { $p = $_; $found | Where-Object { $_.Current.Name -eq $p } | Select-Object -First 1 })
  if ($items.Count -ne 12) { throw "Found $($items.Count) of 12 navigation items." }
  $dpi = [Win]::GetDpiForWindow($hwnd)
  $index = @()
  foreach ($size in $Sizes) {
    $w, $h = $size.Split("x") | ForEach-Object { [int]$_ }
    # Sizes are in device-independent pixels; the window is moved in physical pixels.
    $scale = $dpi / 96.0
    [void][Win]::MoveWindow($hwnd, 0, 0, [int]($w * $scale), [int]($h * $scale), $true)
    $dir = Join-Path $Out $size
    New-Item -ItemType Directory -Force $dir | Out-Null
    $n = 0
    Start-Sleep -Milliseconds $SettleMilliseconds
    Save-Capture $hwnd (Join-Path $dir "00-start.png")
    $index += [pscustomobject]@{ size = $size; dpi = $dpi; page = "start (first run or overview)"; file = (Join-Path $dir "00-start.png") }
    foreach ($item in $items) {
      $n++
      $name = $item.Current.Name
      if ([string]::IsNullOrWhiteSpace($name)) {
        $text = $item.FindFirst([System.Windows.Automation.TreeScope]::Descendants,
          (New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::ControlTypeProperty, [System.Windows.Automation.ControlType]::Text)))
        $name = if ($text) { $text.Current.Name } else { "page$n" }
      }
      $item.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Select()
      Start-Sleep -Milliseconds $SettleMilliseconds
      $r = New-Object Win+RECT
      [void][Win]::GetWindowRect($hwnd, [ref]$r)
      $bmp = New-Object System.Drawing.Bitmap ($r.Right - $r.Left), ($r.Bottom - $r.Top)
      $g = [System.Drawing.Graphics]::FromImage($bmp)
      $hdc = $g.GetHdc()
      [void][Win]::PrintWindow($hwnd, $hdc, 2)
      $g.ReleaseHdc($hdc); $g.Dispose()
      $safe = ($name -replace '[^A-Za-z0-9]+', '-').Trim('-').ToLowerInvariant()
      $file = Join-Path $dir ("{0:00}-{1}.png" -f $n, $safe)
      $bmp.Save($file, [System.Drawing.Imaging.ImageFormat]::Png); $bmp.Dispose()
      $index += [pscustomobject]@{ size = $size; dpi = $dpi; page = $name; file = (Resolve-Path $file).Path }
      Write-Host "captured $size $name"
    }
  }
  $index | ConvertTo-Json | Set-Content (Join-Path $Out "index.json") -Encoding UTF8
} finally {
  if (-not $proc.HasExited) { $proc.CloseMainWindow() | Out-Null; if (-not $proc.WaitForExit(5000)) { $proc.Kill() } }
}

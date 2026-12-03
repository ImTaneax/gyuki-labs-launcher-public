<#
.SYNOPSIS
  Reproducible launcher resource measurement: start time to the first window, working set and private
  memory after an idle wait, and CPU over a quiet window, each over several starts with an isolated data
  folder (GYUKI_LAUNCHER_TEST_ROOT), so the user's own launcher data is never touched.
    powershell -NoProfile -ExecutionPolicy Bypass -File scripts\measure-resources.ps1 [-Exe <path>] [-Runs 3] [-IdleSeconds 20]
#>
param(
  [string]$Exe = (Join-Path $PSScriptRoot "..\src\GyukiLabs.Launcher\bin\Release\net8.0-windows\GyukiLabs.Launcher.exe"),
  [int]$Runs = 3,
  [int]$IdleSeconds = 20,
  [int]$CpuSeconds = 10
)
$ErrorActionPreference = "Stop"
$Exe = (Resolve-Path $Exe).Path
$rows = foreach ($i in 1..$Runs) {
  $root = Join-Path $env:TEMP ("gyuki-measure-" + [guid]::NewGuid().ToString("N"))
  $env:GYUKI_LAUNCHER_TEST_ROOT = $root
  $sw = [Diagnostics.Stopwatch]::StartNew()
  $p = Start-Process $Exe -PassThru
  do { Start-Sleep -Milliseconds 25; $p.Refresh() } while ($p.MainWindowHandle -eq 0 -and $sw.Elapsed.TotalSeconds -lt 30)
  $window = $sw.Elapsed.TotalSeconds
  Start-Sleep -Seconds $IdleSeconds
  $p.Refresh()
  $ws = $p.WorkingSet64 / 1MB; $priv = $p.PrivateMemorySize64 / 1MB
  $c0 = $p.TotalProcessorTime.TotalMilliseconds
  Start-Sleep -Seconds $CpuSeconds
  $p.Refresh()
  $cpu = ($p.TotalProcessorTime.TotalMilliseconds - $c0) / ($CpuSeconds * 1000) / [Environment]::ProcessorCount * 100
  Stop-Process -Id $p.Id -Force
  Start-Sleep -Milliseconds 500
  Remove-Item $root -Recurse -Force -ErrorAction SilentlyContinue
  [pscustomobject]@{ Run = $i; WindowSeconds = [math]::Round($window, 2); WorkingSetMB = [math]::Round($ws); PrivateMB = [math]::Round($priv); CpuPercent = [math]::Round($cpu, 3) }
}
$rows | Format-Table -AutoSize | Out-String
"median: window {0:N2} s, working set {1} MB, private {2} MB, CPU {3:N3} %" -f `
  (($rows.WindowSeconds | Sort-Object)[[math]::Floor($Runs / 2)]), (($rows.WorkingSetMB | Sort-Object)[[math]::Floor($Runs / 2)]),
  (($rows.PrivateMB | Sort-Object)[[math]::Floor($Runs / 2)]), (($rows.CpuPercent | Sort-Object)[[math]::Floor($Runs / 2)])

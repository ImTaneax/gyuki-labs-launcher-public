<#
.SYNOPSIS
  Drives the built launcher with UI Automation in an isolated data root (GYUKI_LAUNCHER_TEST_ROOT) and checks:
  every nav item opens its page, Graphics drop-downs show labels (not record text), a changed setting is saved,
  survives a restart, and the Basic/Advanced tabs show/hide the advanced rows. Real launcher data is never touched.
    powershell -NoProfile -ExecutionPolicy Bypass -File scripts\check-interactions.ps1
  Exit code 0 = all checks passed.
#>
param(
  [string]$Exe = (Join-Path $PSScriptRoot "..\src\GyukiLabs.Launcher\bin\Release\net8.0-windows\GyukiLabs.Launcher.exe")
)
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
$A = [System.Windows.Automation.AutomationElement]
$Scope = [System.Windows.Automation.TreeScope]
$root = Join-Path ([IO.Path]::GetTempPath()) ("gyuki-ui-check-" + [guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Force (Join-Path $root "config") | Out-Null
# Finished first run, so the main window opens on the overview.
'{ "FirstRunCompletedAtUtc": "2026-01-01T00:00:00Z" }' | Set-Content (Join-Path $root "config\launcher.json") -Encoding UTF8
$results = New-Object System.Collections.Generic.List[object]
function Check($name, [bool]$ok, $detail = "") { $results.Add([pscustomobject]@{ check = $name; ok = $ok; detail = $detail }); Write-Host ("{0} {1} {2}" -f ($(if ($ok) { "PASS" } else { "FAIL" })), $name, $detail) }

function Start-Launcher {
  $psi = New-Object System.Diagnostics.ProcessStartInfo $Exe
  $psi.UseShellExecute = $false
  $psi.EnvironmentVariables["GYUKI_LAUNCHER_TEST_ROOT"] = $root
  $p = [System.Diagnostics.Process]::Start($psi)
  $deadline = (Get-Date).AddSeconds(30)
  do { Start-Sleep -Milliseconds 300; $p.Refresh() } while ($p.MainWindowHandle -eq [IntPtr]::Zero -and (Get-Date) -lt $deadline)
  if ($p.MainWindowHandle -eq [IntPtr]::Zero) { throw "Launcher window did not appear." }
  Start-Sleep -Milliseconds 1500
  return $p
}
function Find-ByName($parent, $name, $type) {
  $c = New-Object System.Windows.Automation.AndCondition(
    (New-Object System.Windows.Automation.PropertyCondition($A::NameProperty, $name)),
    (New-Object System.Windows.Automation.PropertyCondition($A::ControlTypeProperty, $type)))
  return $parent.FindFirst($Scope::Descendants, $c)
}
function Nav($win, $page) {
  $item = Find-ByName $win $page ([System.Windows.Automation.ControlType]::RadioButton)
  if (-not $item) { throw "Nav item $page not found" }
  $item.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Select()
  Start-Sleep -Milliseconds 700
}
function Combo-Text($combo) {
  # The closed ComboBox's shown text: the Name of its selected item.
  $sel = $combo.GetCurrentPattern([System.Windows.Automation.SelectionPattern]::Pattern).Current.GetSelection()
  if ($sel.Count -gt 0) { return $sel[0].Current.Name }
  return ""
}
function Select-ComboItem($combo, $label) {
  $ec = $combo.GetCurrentPattern([System.Windows.Automation.ExpandCollapsePattern]::Pattern)
  $ec.Expand(); Start-Sleep -Milliseconds 400
  $item = Find-ByName $combo $label ([System.Windows.Automation.ControlType]::ListItem)
  if (-not $item) { $ec.Collapse(); throw "Option $label not found" }
  $item.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Select()
  Start-Sleep -Milliseconds 200
  try { $ec.Collapse() } catch {}
  Start-Sleep -Milliseconds 300
}

$p = $null
try {
  $p = Start-Launcher
  $win = $A::FromHandle($p.MainWindowHandle)
  $crumb = { param($w) ($w.FindAll($Scope::Descendants, (New-Object System.Windows.Automation.PropertyCondition($A::ControlTypeProperty, [System.Windows.Automation.ControlType]::Text))) | ForEach-Object { $_.Current.Name }) }

  foreach ($page in "Overview","Projects","Graphics","Runtime","Shaders","Controls","Diagnostics","Backups","Updates","Community","Settings","About") {
    Nav $win $page
    $texts = & $crumb $win
    Check "nav $page" ($texts -contains $page) ""
  }

  Nav $win "Graphics"
  $combo = Find-ByName $win "Output resolution" ([System.Windows.Automation.ControlType]::ComboBox)
  Check "graphics combo found" ($null -ne $combo)
  $shown = Combo-Text $combo
  Check "combo shows label, not record" ($shown -notmatch "Option \{|Value =") "shown='$shown'"
  Select-ComboItem $combo "2560 × 1440"
  Check "combo selection applied" ((Combo-Text $combo) -eq "2560 × 1440") ("shown='" + (Combo-Text $combo) + "'")

  $adv = Find-ByName $win "Render scale" ([System.Windows.Automation.ControlType]::ComboBox)
  Check "advanced rows hidden on Basic" ($null -eq $adv -or $adv.Current.IsOffscreen)
  (Find-ByName $win "Advanced" ([System.Windows.Automation.ControlType]::RadioButton)).GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Select()
  Start-Sleep -Milliseconds 500
  $adv = Find-ByName $win "Render scale" ([System.Windows.Automation.ControlType]::ComboBox)
  Check "advanced rows shown on Advanced" ($null -ne $adv)

  $save = Find-ByName $win "Save preferences" ([System.Windows.Automation.ControlType]::Button)
  $save.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
  Start-Sleep -Milliseconds 1200
  $json = Get-Content (Join-Path $root "config\launcher.json") -Raw | ConvertFrom-Json
  Check "saved to config" ($json.OutputResolution -eq "2560x1440") ("stored='" + $json.OutputResolution + "'")

  $p.CloseMainWindow() | Out-Null; if (-not $p.WaitForExit(8000)) { $p.Kill() }
  $p = Start-Launcher
  $win = $A::FromHandle($p.MainWindowHandle)
  Nav $win "Graphics"
  $combo = Find-ByName $win "Output resolution" ([System.Windows.Automation.ControlType]::ComboBox)
  Check "setting survives restart" ((Combo-Text $combo) -eq "2560 × 1440") ("shown='" + (Combo-Text $combo) + "'")
}
catch { Check "script" $false $_.Exception.Message }
finally {
  if ($p -and -not $p.HasExited) { $p.CloseMainWindow() | Out-Null; if (-not $p.WaitForExit(5000)) { $p.Kill() } }
  Remove-Item -Recurse -Force $root -ErrorAction SilentlyContinue
}
$failed = @($results | Where-Object { -not $_.ok }).Count
Write-Host "checks: $($results.Count), failed: $failed"
exit $(if ($failed -eq 0) { 0 } else { 1 })

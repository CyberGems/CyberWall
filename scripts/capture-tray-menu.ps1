<#
.SYNOPSIS
  Captures CyberWall's tray menu with the Pause-alerts flyout open, aligned
  with its trigger row, composited over the gallery backdrop (1060x680).
.DESCRIPTION
  Thin wrapper around scripts\tray-capture, which hosts the real
  TrayContextMenuWindow in-process (no elevation, no settings changes on
  disk), asserts the flyout alignment and renders the composite. Refuses
  (nonzero exit) instead of publishing pixels whose content does not match
  the running window.

.PARAMETER Lang
  Capture language (en|es).
.PARAMETER OutDir
  Folder for tray-menu-<lang>.png (default: test-results\tray-menu).
.PARAMETER SkipBuild
  Skip the dotnet build step for the capture host.
#>
param(
  [ValidateSet('en', 'es')] [string]$Lang = 'en',
  [string]$OutDir = '',
  [switch]$SkipBuild
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
if (-not $OutDir) { $OutDir = Join-Path $root 'test-results\tray-menu' }
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null

$proj = Join-Path $root 'scripts\tray-capture\TrayCapture.csproj'
$exe = Join-Path $root 'scripts\tray-capture\bin\Debug\net10.0-windows\cyberwall-tray-capture.exe'
if (-not $SkipBuild) {
  Write-Host 'Building tray capture host (Debug)...'
  dotnet build $proj -c Debug --nologo -v q | Select-Object -Last 3
  if ($LASTEXITCODE -ne 0) { throw 'capture host build failed' }
}
if (-not (Test-Path $exe)) { throw "capture host exe not found: $exe (build first or drop -SkipBuild)" }

Add-Type -AssemblyName System.Windows.Forms
$screen = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
$anchorX = [int]($screen.Left + $screen.Width * 0.25)
$anchorY = [int]($screen.Top + $screen.Height * 0.45)
$out = Join-Path $OutDir ("tray-menu-{0}.png" -f $Lang)
& $exe $Lang $anchorX $anchorY $out
if ($LASTEXITCODE -ne 0) { throw "capture host failed with exit code $LASTEXITCODE" }
Write-Host "Captured tray-menu-$Lang.png -> $out"

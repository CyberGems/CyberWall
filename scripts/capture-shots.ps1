<#
.SYNOPSIS
  Captures CyberWall's 10 website gallery views (raw PNGs) using the in-process
  WPF capture host (no elevation, no disk settings or firewall changes).
.PARAMETER Langs
  Comma-separated languages (default: en,es).
.PARAMETER OutDir
  Output directory for raw PNGs.
.PARAMETER SkipBuild
  Skip rebuilding CyberWallCapture.csproj.
#>
param(
  [string]$Langs = 'en,es',
  [string]$OutDir = '',
  [switch]$SkipBuild
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
if (-not $OutDir) { $OutDir = Join-Path $root 'test-results\shots' }
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null

$proj = Join-Path $root 'scripts\capture-shots\CyberWallCapture.csproj'
$exe = Join-Path $root 'scripts\capture-shots\bin\Debug\net10.0-windows\cyberwall-capture.exe'
if (-not $SkipBuild) {
  Write-Host 'Building CyberWall capture host (Debug)...'
  dotnet build $proj -c Debug --nologo -v q | Select-Object -Last 5
  if ($LASTEXITCODE -ne 0) { throw "capture host build failed ($LASTEXITCODE)" }
}
if (-not (Test-Path $exe)) { throw "capture host exe not found: $exe" }

$langList = $Langs.Split(',') | ForEach-Object { $_.Trim().ToLower() } | Where-Object { $_ }
foreach ($l in $langList) {
  if ($l -notin @('en', 'es')) { throw "Unsupported lang: $l" }
  Write-Host "Capturing CyberWall ($l)..."
  & $exe $l $OutDir
  if ($LASTEXITCODE -ne 0) { throw "capture host failed for $l with exit code $LASTEXITCODE" }
}
Write-Host "CyberWall raw captures saved to $OutDir"

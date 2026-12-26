# Desktop end-to-end test for CyberWall
#
# Starts the built app over a throwaway profile and drives its real onboarding
# window through UI Automation (FlaUI): it picks the Light theme, finishes the
# guide, closes the main window through its own close button, then proves the
# change reached settings.json and survives a relaunch. On the second launch it
# also picks the Rose accent tint and checks the next launch reloads it in
# Settings, moves and resizes the main window, opens and closes the floating
# traffic widget, the About dialog and the tray menu, changes the widget graph and
# session visibility preferences, drags the widget away from its first spot, leaves
# it open and proves a third launch restores the main window bounds and the widget
# at the dragged position, checks the restored graph and session menu preferences,
# maximizes the main window over the work area, switches the widget always-on-top
# pin off, enables widget compact mode from its More options menu and verifies the
# graph and session entries are disabled, double-clicks the widget to toggle compact
# mode off and on, then switches the interface language to Spanish and proves a
# fourth launch restores the Spanish UI, setting, maximized
# window over the work area, always-on-top pin state and compact mode check with
# graph and session entries disabled, restores the normal bounds when unmaximized
# and shows the floating widget, tray menu and About dialog in Spanish. Finally it
# checks the More > Help submenu and tray Help flyout in every shipped language
# and theme. The isolated profile pauses the firewall and leaves the real
# ProgramData profile untouched.
#
# Run it from an elevated PowerShell session: CyberWall.exe requires Administrator.
#
# Usage: pwsh -File scripts/Test-DesktopE2E.ps1 [-Configuration Debug]
# Requires a prior build of src/CyberWall.UI (the script builds it by default).
param(
    [string]$Configuration = 'Debug',
    [switch]$SkipBuild
)

$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
$project = Join-Path $repo 'tests/CyberWall.Desktop.E2E/CyberWall.Desktop.E2E.csproj'

if (-not $SkipBuild) {
    dotnet build (Join-Path $repo 'src/CyberWall.UI/CyberWall.UI.csproj') -c $Configuration -v m
    if ($LASTEXITCODE -ne 0) { throw 'CyberWall build failed.' }
}

dotnet run --project $project -c $Configuration
if ($LASTEXITCODE -ne 0) { throw 'Desktop E2E failed.' }

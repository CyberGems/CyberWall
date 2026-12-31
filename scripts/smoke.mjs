import { execFileSync } from 'node:child_process';
// Minimal deterministic smoke check for CyberWall.
// Verifies that the repo still has its entry points and the core domain vocabulary.
import fs from 'node:fs';
import path from 'node:path';

// Release workflow hardening (SUITE-SECURITY.md section 6): pinned actions,
// build provenance, SBOM and reusable-workflow pins must stay in place.
execFileSync(process.execPath, ['scripts/check-release-workflow.mjs'], { stdio: 'inherit' });
execFileSync(process.execPath, ['scripts/check-help.mjs'], { stdio: 'inherit' });

const APP = path.basename(process.cwd());
const CHECKS = {
  "CyberClock": {
    "files": [
      "src-tauri/tauri.conf.json",
      "src"
    ],
    "keywords": [
      "clock",
      "timer",
      "calendar"
    ]
  },
  "CyberFeeds": {
    "files": [
      "package.json",
      "src"
    ],
    "keywords": [
      "rss",
      "feed",
      "youtube"
    ]
  },
  "CyberFiles": {
    "files": [
      "src-tauri/tauri.conf.json",
      "src"
    ],
    "keywords": [
      "dual",
      "pane",
      "file"
    ]
  },
  "CyberGo": {
    "files": [
      "package.json",
      "src"
    ],
    "keywords": [
      "reminder",
      "agenda",
      "task"
    ]
  },
  "CyberLauncher": {
    "files": [
      "package.json",
      "src"
    ],
    "keywords": [
      "hotkey",
      "launcher",
      "terminal"
    ]
  },
  "CyberManager": {
    "files": [
      "Directory.Build.props",
      "src"
    ],
    "keywords": [
      "process",
      "task manager",
      "compact"
    ]
  },
  "CyberNotes": {
    "files": [
      "package.json",
      "src"
    ],
    "keywords": [
      "note",
      "folder",
      "floating"
    ]
  },
  "CyberPaste": {
    "files": [
      "src-tauri/tauri.conf.json",
      "frontend"
    ],
    "keywords": [
      "clipboard",
      "history",
      "local"
    ],
    "walk": [
      "frontend",
      "src-tauri",
      "scripts"
    ]
  },
  "CyberSnap": {
    "files": [
      "Directory.Build.props",
      "tests/CyberSnap.ResultTabs.Smoke"
    ],
    "keywords": [
      "capture",
      "annotation",
      "ocr"
    ]
  },
  "CyberTray": {
    "files": [
      "package.json",
      "src"
    ],
    "keywords": [
      "hotspot",
      "tray",
      "shortcut"
    ]
  },
  "CyberViewer": {
    "files": [
      "package.json",
      "main.js"
    ],
    "keywords": [
      "viewer",
      "video",
      "audio"
    ],
    "walk": [
      "."
    ]
  },
  "CyberWall": {
    "files": [
      "Directory.Build.props",
      "src"
    ],
    "keywords": [
      "firewall",
      "mode",
      "connection"
    ]
  }
};
const cfg = CHECKS[APP];
if (!cfg) {
  console.error(`No smoke config for ${APP}`);
  process.exit(1);
}

const problems = [];
for (const rel of cfg.files) {
  if (!fs.existsSync(path.resolve(rel))) problems.push(`missing: ${rel}`);
}

const skip = new Set(['node_modules', 'dist', 'target', 'bin', 'obj', '.git', 'artifacts']);
const exts = new Set(['.ts', '.tsx', '.js', '.jsx', '.mjs', '.cjs', '.cs', '.rs', '.json', '.html', '.css']);
const chunks = [];
function walk(dir, depth = 0) {
  if (depth > 8 || !fs.existsSync(dir)) return;
  for (const entry of fs.readdirSync(dir, { withFileTypes: true })) {
    if (skip.has(entry.name)) continue;
    const full = path.join(dir, entry.name);
    if (entry.isDirectory()) walk(full, depth + 1);
    else if (exts.has(path.extname(entry.name))) {
      try { chunks.push(fs.readFileSync(full, 'utf8')); } catch {}
    }
  }
}
for (const dir of cfg.walk ?? ['src', 'tests', 'src-tauri']) walk(dir);
const corpus = chunks.join('\n').toLowerCase();

for (const kw of cfg.keywords) {
  if (!corpus.includes(kw.toLowerCase())) problems.push(`missing keyword: ${kw}`);
}

if (fs.existsSync('package.json')) {
  try {
    const pkg = JSON.parse(fs.readFileSync('package.json', 'utf8'));
    if (!pkg.scripts?.build && !pkg.scripts?.dev && !pkg.scripts?.start) problems.push('package.json has no build/dev/start script');
  } catch (err) {
    problems.push(`invalid package.json: ${err.message}`);
  }
}

if (fs.existsSync('src-tauri/Cargo.toml')) {
  const cargo = fs.readFileSync('src-tauri/Cargo.toml', 'utf8');
  if (!cargo.includes('[package]')) problems.push('src-tauri/Cargo.toml has no [package] section');
}

if (!fs.existsSync('LICENSE')) problems.push('missing: LICENSE');

if (problems.length) {
  console.error(`SMOKE FAIL ${APP}`);
  for (const problem of problems) console.error(` - ${problem}`);
  process.exit(1);
}
console.log(`SMOKE PASS ${APP} (${cfg.files.length} paths, ${cfg.keywords.length} keywords)`);

const onboardingDialog = fs.readFileSync(path.resolve('src/CyberWall.UI/Dialogs/OnboardingWindow.xaml.cs'), 'utf8');
const mainWindow = fs.readFileSync(path.resolve('src/CyberWall.UI/MainWindow.xaml.cs'), 'utf8');
if (!onboardingDialog.includes('OnboardingWindow') || !mainWindow.includes('OnboardingCompleted')) {
  console.error('SMOKE FAIL CyberWall onboarding integration missing');
  process.exit(1);
}
const onboardingXaml = fs.readFileSync(path.resolve('src/CyberWall.UI/Dialogs/OnboardingWindow.xaml'), 'utf8');
const installerSource = fs.readFileSync(path.resolve('CyberWall.iss'), 'utf8');
const appSettingsSourceForOnboarding = fs.readFileSync(path.resolve('src/CyberWall.Common/Settings/AppSettings.cs'), 'utf8');
const startupHelperSourceForOnboarding = fs.readFileSync(path.resolve('src/CyberWall.UI/Services/StartupHelper.cs'), 'utf8');
const appSourceForOnboarding = fs.readFileSync(path.resolve('src/CyberWall.UI/App.xaml.cs'), 'utf8');
if (!mainWindow.includes('ModalBackdrop.ShowModal(dlg)') ||
    mainWindow.includes('ShowModeless(dlg') ||
    onboardingDialog.includes('StartupCheck') ||
    onboardingXaml.includes('StartupCheck') ||
    !onboardingXaml.includes('x:Name="StepBodyScrollViewer"') ||
    !onboardingXaml.includes('x:Name="LangCardsPanel" Orientation="Horizontal"') ||
    !onboardingDialog.includes('TryCompleteOnboarding') ||
    !onboardingXaml.includes('SaveErrorBanner')) {
  console.error('SMOKE FAIL CyberWall onboarding must be a fixed-height modal without a startup toggle');
  process.exit(1);
}
if (!installerSource.includes('Name: "startup"; Description: "{cm:RunAtStartup}"; GroupDescription: "{cm:OptionsGroup}"; Flags: unchecked') ||
    !installerSource.includes("RegDeleteValue(HKCU, 'Software\\Microsoft\\Windows\\CurrentVersion\\Run', '{#RunValueName}');") ||
    !appSettingsSourceForOnboarding.match(/public bool RunAtStartup \{ get; set; \}/) ||
    !startupHelperSourceForOnboarding.includes('public static bool Reconcile(AppSettings settings') ||
    !appSourceForOnboarding.includes('StartupHelper.Reconcile(Settings)')) {
  console.error('SMOKE FAIL CyberWall startup ownership must stay with the installer and OS reconciliation');
  process.exit(1);
}
console.log('SMOKE PASS CyberWall onboarding modal and startup ownership');

const settingsXaml = fs.readFileSync(path.resolve('src/CyberWall.UI/Views/SettingsView.xaml'), 'utf8');
const settingsCode = fs.readFileSync(path.resolve('src/CyberWall.UI/Views/SettingsView.xaml.cs'), 'utf8');
const settingsSearch = fs.readFileSync(path.resolve('src/CyberWall.Common/Settings/SettingsSearch.cs'), 'utf8');
if (!settingsXaml.includes('x:Name="SearchBox"') ||
    !settingsXaml.includes('controls:TextFieldContextMenu.Enabled="True"') ||
    !settingsXaml.includes('AutomationProperties.LiveSetting="Polite"') ||
    !settingsXaml.includes('x:Name="SearchClearBtn"') ||
    !settingsCode.includes('SettingsSearch.Filter') ||
    !settingsCode.includes('TryHandleEscapeKey') ||
    !settingsCode.includes('CloseRequested') ||
    !mainWindow.includes('SettingsTabContent.FocusSearch()') ||
    !mainWindow.includes('SettingsTabContent.CloseRequested') ||
    !settingsSearch.includes('Normalize(') ||
    !settingsSearch.includes('Tokenize(')) {
  console.error('SMOKE FAIL CyberWall settings search wiring missing');
  process.exit(1);
}
console.log('SMOKE PASS CyberWall settings search wiring');

const accentTintsSource = fs.readFileSync(path.resolve('src/CyberWall.UI/Services/AccentTints.cs'), 'utf8');
const tintSwatchSource = fs.readFileSync(path.resolve('src/CyberWall.UI/Controls/TintSwatchControl.cs'), 'utf8');
const canonicalTints = ['cyan', 'blue', 'violet', 'pink', 'rose', 'red', 'coral', 'amber', 'green', 'silver'];
if (!canonicalTints.every(id => accentTintsSource.includes(`Entry("${id}"`)) ||
    !settingsXaml.includes('x:Name="AppearanceCard"') ||
    !settingsXaml.includes('x:Name="ThemeCardsHost"') ||
    !settingsXaml.includes('x:Name="TintSwatchHost"') ||
    !settingsXaml.includes('x:Name="AppearanceSep"') ||
    !settingsCode.includes('swatch.RefreshLocalization()') ||
    !onboardingXaml.includes('x:Name="AppearanceCard"') ||
    !onboardingXaml.includes('x:Name="ThemeCardsHost"') ||
    !onboardingXaml.includes('x:Name="TintSwatchHost"') ||
    !onboardingDialog.includes('swatch.RefreshLocalization()') ||
    !tintSwatchSource.includes('ToolTip = label;') ||
    !tintSwatchSource.includes('AutomationProperties.SetName(this, label);')) {
  console.error('SMOKE FAIL CyberWall unified appearance picker missing');
  process.exit(1);
}
console.log('SMOKE PASS CyberWall unified appearance picker');

execFileSync(process.execPath, ['scripts/check-github-star.mjs'], { stdio: 'inherit' });

// The desktop E2E runs over a throwaway profile. Every shared data path must go
// through AppDataPaths, the override must stay debug-only, and the machine-wide
// firewall and startup seams must skip a test profile.
const appDataPaths = fs.readFileSync(path.resolve('src/CyberWall.Common/AppDataPaths.cs'), 'utf8');
const appSettingsSource = fs.readFileSync(path.resolve('src/CyberWall.Common/Settings/AppSettings.cs'), 'utf8');
const startupHelperSource = fs.readFileSync(path.resolve('src/CyberWall.UI/Services/StartupHelper.cs'), 'utf8');
const firewallServiceSource = fs.readFileSync(path.resolve('src/CyberWall.Service/Engine/FirewallService.cs'), 'utf8');
const realFirewallSource = fs.readFileSync(path.resolve('src/CyberWall.Service/Wfp/RealFirewall.cs'), 'utf8');
const sharedDataSources = [
  'src/CyberWall.Common/Notifications/NotificationStore.cs',
  'src/CyberWall.Common/Geo/GeoCountry.cs',
  'src/CyberWall.Common/Backups/BackupService.cs',
  'src/CyberWall.Service/Rules/RuleStore.cs',
  'src/CyberWall.Service/Engine/BlockedLog.cs',
  'src/CyberWall.Service/Wfp/PolicyRecovery.cs',
];
const debugIndex = appDataPaths.indexOf('#if DEBUG');
const envIndex = appDataPaths.indexOf('GetEnvironmentVariable');
if (!appDataPaths.includes('CYBERWALL_USER_DATA_DIR') ||
    !appDataPaths.includes('UsesTestProfile') ||
    debugIndex < 0 || envIndex < 0 || debugIndex > envIndex ||
    !appSettingsSource.includes('AppDataPaths.RootDirectory') ||
    sharedDataSources.some(rel => !fs.readFileSync(path.resolve(rel), 'utf8').includes('AppDataPaths.RootDirectory')) ||
    !startupHelperSource.includes('AppDataPaths.UsesTestProfile') ||
    !firewallServiceSource.includes('AppDataPaths.UsesTestProfile') ||
    !realFirewallSource.includes('AppDataPaths.UsesTestProfile')) {
  console.error('SMOKE FAIL CyberWall isolated test profile guards missing');
  process.exit(1);
}
console.log('SMOKE PASS CyberWall isolated test profile guards');

// The desktop E2E opens the tray menu through a debug-only command file hook.
// The hook must stay out of release builds and only start for a test profile.
const testWatcherSource = fs.readFileSync(path.resolve('src/CyberWall.UI/Services/TestCommandWatcher.cs'), 'utf8');
const testAutomationSource = fs.readFileSync(path.resolve('src/CyberWall.UI/MainWindow.TestAutomation.cs'), 'utf8');
const appSource = fs.readFileSync(path.resolve('src/CyberWall.UI/App.xaml.cs'), 'utf8');
const appCommandIndex = appSource.indexOf('TestCommandWatcher.TryStart');
const appDebugIndex = appSource.lastIndexOf('#if DEBUG', appCommandIndex);
if (!testWatcherSource.includes('#if DEBUG') ||
    !testWatcherSource.includes('CYBERWALL_E2E_COMMAND_FILE') ||
    !testWatcherSource.includes('AppDataPaths.UsesTestProfile') ||
    !testAutomationSource.includes('#if DEBUG') ||
    !testAutomationSource.includes('OpenTrayMenuForTest') ||
    !testAutomationSource.includes('ShowContextMenu') ||
    appCommandIndex < 0 || appDebugIndex < 0 ||
    !appSource.includes('open-tray-menu')) {
  console.error('SMOKE FAIL CyberWall debug-only test command hook missing');
  process.exit(1);
}
console.log('SMOKE PASS CyberWall debug-only test command hook');

// Every shell entry point must open About without replacing the current view.
const aboutShell = fs.readFileSync('src/CyberWall.UI/MainWindow.About.cs', 'utf8');
const mainXaml = fs.readFileSync('src/CyberWall.UI/MainWindow.xaml', 'utf8');
const updates = fs.readFileSync('src/CyberWall.UI/MainWindow.Updates.cs', 'utf8');
const modalBackdrop = fs.readFileSync('src/CyberWall.UI/Services/ModalBackdrop.cs', 'utf8');
if (mainXaml.includes('x:Name="AboutTabContent"') ||
    !mainWindow.includes('ShowAboutDialog(checkUpdatesNow)') ||
    !aboutShell.includes('ModalBackdrop.ShowModal(dialog, dialog.Close') ||
    !modalBackdrop.includes('new ModalOutsideClick') ||
    !aboutShell.includes('dialog.Loaded += (_, _) => dialog.AboutContent.CheckUpdatesNow()') ||
    !updates.includes('ShowAboutDialog(result: result)')) {
  console.error('SMOKE FAIL CyberWall modal About navigation or update routing missing');
  process.exit(1);
}
console.log('SMOKE PASS CyberWall modal About, outside dismissal and update routing');

if (!aboutShell.includes('dialog.Activated += (_, _) => _updateNotice?.EnsureAboveAbout()') ||
    !updates.includes('if (_aboutWindow is { IsVisible: true }) _updateNotice.EnsureAboveAbout()')) {
  console.error('SMOKE FAIL CyberWall update notices must remain above About');
  process.exit(1);
}
console.log('SMOKE PASS CyberWall update notice modal layering');

// Update verification: the checksum must come from the asset digest only.
// The release-body fallback accepted a hash from text the same release
// controlled, so a missing digest no longer yields a usable package.
const updateService = fs.readFileSync('src/CyberWall.UI/Services/UpdateService.cs', 'utf8');
if (updateService.includes('ExtractHashFromBody') || !updateService.includes('sha256 = ReadAssetDigest(asset);')) {
  console.error('SMOKE FAIL CyberWall updater must use only the asset digest, with no release-body fallback');
  process.exit(1);
}
console.log('SMOKE PASS CyberWall updater requires the asset digest, no release-body fallback');

// Keep the real enforcement state wired through both background surfaces.
const trayStateSource = fs.readFileSync('src/CyberWall.UI/Services/TrayService.cs', 'utf8');
const widgetStateSource = fs.readFileSync('src/CyberWall.UI/Dialogs/FloatingTrafficWidget.xaml.cs', 'utf8');
if (!mainWindow.includes('SetFirewallState(CurrentProtectionState') ||
    !trayStateSource.includes('_currentState = () => win.CurrentProtectionState') ||
    !trayStateSource.includes('_currentState()') ||
    !trayStateSource.includes('CreateLimitedShieldIcon') ||
    !widgetStateSource.includes('ProtectionState.Limited')) {
  console.error('SMOKE FAIL CyberWall limited protection must reach the tray and widget');
  process.exit(1);
}
console.log('SMOKE PASS CyberWall limited protection propagation');

// The taskbar overlay is the third surface that reports the same protection state.
const protectionStatusSource = fs.readFileSync('src/CyberWall.UI/Controls/ProtectionStatusView.xaml.cs', 'utf8');
const iconHelperSource = fs.readFileSync('src/CyberWall.UI/Services/AppIconHelper.cs', 'utf8');
if (!protectionStatusSource.includes('BrushKeyFor') ||
    !trayStateSource.includes('_updateOverlay = win.UpdateTaskbarOverlay') ||
    !trayStateSource.includes('_updateOverlay(state)') ||
    !mainWindow.includes('TaskbarOverlayBrushKey') ||
    !mainWindow.includes('ApplyTaskbarOverlay(state, ref _taskbarInfo, info => TaskbarItemInfo = info)') ||
    !mainWindow.includes('taskbarInfo.Overlay = null') ||
    !mainWindow.includes('taskbarInfo.Overlay = AppIconHelper.CreateStateBadgeImageSource(brushKey)') ||
    !iconHelperSource.includes('CreateStateBadgeImageSource')) {
  console.error('SMOKE FAIL CyberWall taskbar overlay wiring missing');
  process.exit(1);
}
console.log('SMOKE PASS CyberWall taskbar overlay wiring');

// Keyboard shortcuts sheet: searchable, localized, modal, theme-tokenized and
// reachable from Ctrl+/, More > Help, the tray Help flyout and the widget Help submenu.
const sheetModel = fs.readFileSync('src/CyberWall.UI/Controls/KeyboardShortcutsSheet.cs', 'utf8');
const sheetWindow = fs.readFileSync('src/CyberWall.UI/Dialogs/KeyboardShortcutsWindow.xaml.cs', 'utf8');
const sheetXaml = fs.readFileSync('src/CyberWall.UI/Dialogs/KeyboardShortcutsWindow.xaml', 'utf8');
const mainShortcuts = fs.readFileSync('src/CyberWall.UI/MainWindow.Shortcuts.cs', 'utf8');
const trayXaml = fs.readFileSync('src/CyberWall.UI/Tray/TrayContextMenuWindow.xaml', 'utf8');
const widgetXaml = fs.readFileSync('src/CyberWall.UI/Dialogs/FloatingTrafficWidget.xaml', 'utf8');
if (!sheetModel.includes('KeyboardShortcuts.About') ||
    !sheetModel.includes('settings.GlobalHotkey') ||
    !sheetModel.includes('internal static IReadOnlyList<KeyboardShortcutGroup> Filter(') ||
    !sheetWindow.includes('ClearSearch(focusField: true)') ||
    !sheetXaml.includes('x:Name="SearchBox"') ||
    !sheetXaml.includes('TextFieldContextMenu.Enabled="True"') ||
    !sheetXaml.includes('KeyboardNavigation.TabNavigation="Cycle"') ||
    !sheetXaml.includes('AutomationProperties.AcceleratorKey="Esc"') ||
    !mainXaml.includes('x:Name="MoreShortcutsItem"') ||
    !mainShortcuts.includes('ModalBackdrop.ShowModal(dialog, dialog.Close') ||
    !trayXaml.includes('x:Name="SubShortcutsBtn"') ||
    !widgetXaml.includes('x:Name="WidgetShortcutsItem"') ||
    !mainWindow.includes('case TitleBarShortcutAction.OpenShortcuts:')) {
  console.error('SMOKE FAIL CyberWall - keyboard shortcuts sheet wiring, search or entry points are incomplete');
  process.exit(1);
}
console.log('SMOKE PASS CyberWall keyboard shortcuts sheet');

// Suite search field pattern (CyberTray): one shared container owns the hover
// and focus chrome on every search surface, with the accent underline and the
// icon that lights up on focus. The per-surface accent outline and the emoji
// magnifier stay gone.
const appXaml = fs.readFileSync(path.resolve('src/CyberWall.UI/App.xaml'), 'utf8');
const connectionsXaml = fs.readFileSync(path.resolve('src/CyberWall.UI/Views/ConnectionsLogView.xaml'), 'utf8');
if (!appXaml.includes('TargetType="{x:Type ctrl:SearchField}"') ||
    !appXaml.includes('x:Name="UnderlineTrack"') ||
    !appXaml.includes('x:Key="SearchFieldIconStyle"') ||
    !mainXaml.includes('<ctrl:SearchField x:Name="HeaderSearchBar"') ||
    !settingsXaml.includes('<controls:SearchField') ||
    !sheetXaml.includes('<controls:SearchField') ||
    !connectionsXaml.includes('<ctrl:SearchField') ||
    settingsXaml.includes('SettingsSearchFieldStyle') ||
    connectionsXaml.includes('🔍')) {
  console.error('SMOKE FAIL CyberWall search field pattern is incomplete');
  process.exit(1);
}
console.log('SMOKE PASS CyberWall search field pattern');

// Keyboard Everywhere pilot: the static inventory guard always runs; the
// runtime harness shows real WPF windows offscreen over an isolated profile,
// so it runs only on Windows (see ../SUITE-KEYBOARD.md).
execFileSync(process.execPath, ['scripts/keyboard-inventory.mjs'], { stdio: 'inherit' });
if (process.platform === 'win32') {
  execFileSync('dotnet', ['run', '--project', 'tests/CyberWall.Keyboard.Smoke/CyberWall.Keyboard.Smoke.csproj'], { stdio: 'inherit' });
} else {
  console.log('SMOKE SKIP CyberWall keyboard runtime checks (WPF harness runs on Windows only)');
}

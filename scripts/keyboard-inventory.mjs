#!/usr/bin/env node
/**
 * Static layer of the Keyboard Everywhere pilot (see ../SUITE-KEYBOARD.md).
 *
 * This is an inventory and drift guard, not behavioral evidence. It pins the
 * documented local shortcuts to their dispatch sites, forbids a second
 * modifier on a local chord (reserved by the suite rule for system-wide
 * hotkeys), and enumerates the global hotkey registration wiring.
 *
 * Known limitation: the two-modifier scan is line-local, so a chord split
 * across several lines evades it. It is a guard against new violations, not
 * a proof of behaviour. Runtime evidence lives in tests/CyberWall.Keyboard.Smoke.
 *
 * Usage: node scripts/keyboard-inventory.mjs
 */
import { readdirSync, readFileSync } from 'node:fs';
import path from 'node:path';

const root = path.resolve(import.meta.dirname, '..');
const read = (relative) => readFileSync(path.join(root, relative), 'utf8');

const shortcuts = read('src/CyberWall.UI/Controls/KeyboardShortcuts.cs');
const mainWindow = read('src/CyberWall.UI/MainWindow.xaml.cs');
const mainWindowXaml = read('src/CyberWall.UI/MainWindow.xaml');
const settingsView = read('src/CyberWall.UI/Views/SettingsView.xaml.cs');
const settingsXaml = read('src/CyberWall.UI/Views/SettingsView.xaml');
const globalHotkey = read('src/CyberWall.UI/Services/GlobalHotkeyService.cs');
const appSettings = read('src/CyberWall.Common/Settings/AppSettings.cs');
const aboutWindow = read('src/CyberWall.UI/Dialogs/AboutWindow.xaml.cs');
const onboarding = read('src/CyberWall.UI/Dialogs/OnboardingWindow.xaml.cs');
const updateNotice = read('src/CyberWall.UI/Dialogs/UpdateNoticeWindow.xaml.cs');
const backupDialog = read('src/CyberWall.UI/Dialogs/BackupRestoreDialog.xaml.cs');
const trafficWidget = read('src/CyberWall.UI/Dialogs/FloatingTrafficWidget.xaml.cs');
const trayPinTip = read('src/CyberWall.UI/Dialogs/TrayPinTipWindow.xaml.cs');
const promptStack = read('src/CyberWall.UI/Popup/PromptStackWindow.xaml.cs');
const protectionStatus = read('src/CyberWall.UI/Controls/ProtectionStatusView.xaml.cs');
const trayMenu = read('src/CyberWall.UI/Tray/TrayContextMenuWindow.xaml.cs');
const connectionsLog = read('src/CyberWall.UI/Views/ConnectionsLogView.xaml.cs');
const sheetWindow = read('src/CyberWall.UI/Dialogs/KeyboardShortcutsWindow.xaml.cs');
const sheetXaml = read('src/CyberWall.UI/Dialogs/KeyboardShortcutsWindow.xaml');
const sheetModel = read('src/CyberWall.UI/Controls/KeyboardShortcutsSheet.cs');
const mainShortcuts = read('src/CyberWall.UI/MainWindow.Shortcuts.cs');
const trayXaml = read('src/CyberWall.UI/Tray/TrayContextMenuWindow.xaml');
const widgetXaml = read('src/CyberWall.UI/Dialogs/FloatingTrafficWidget.xaml');

const problems = [];

// Documented local shortcuts, anchored to exact dispatch fragments. When a
// handler is refactored, update its anchor here in the same change: a missing
// anchor means the shortcut moved or disappeared.
const INVENTORY = [
  // Title bar chords: the label constant, the resolver case and the dispatch
  // case must all agree, so a renamed or dropped action fails here.
  { chord: 'F1', scope: 'about dialog', source: shortcuts, anchors: ['internal const string About = "F1";', '(ModifierKeys.None, Key.F1) => TitleBarShortcutAction.ToggleAbout'] },
  { chord: 'Ctrl+1', scope: 'firewall tab', source: shortcuts, anchors: ['internal const string Firewall = "Ctrl+1";', '(ModifierKeys.Control, Key.D1 or Key.NumPad1) => TitleBarShortcutAction.SelectFirewall'] },
  { chord: 'Ctrl+2 / Ctrl+H', scope: 'traffic monitor tab', source: shortcuts, anchors: ['internal const string TrafficMonitor = "Ctrl+2";', '(ModifierKeys.Control, Key.D2 or Key.NumPad2 or Key.H) => TitleBarShortcutAction.SelectTraffic'] },
  { chord: 'Ctrl+3 / Ctrl+L', scope: 'connections log tab', source: shortcuts, anchors: ['internal const string ConnectionsLog = "Ctrl+3";', '(ModifierKeys.Control, Key.D3 or Key.NumPad3 or Key.L) => TitleBarShortcutAction.SelectConnections'] },
  { chord: 'Ctrl+4 / Ctrl+I', scope: 'statistics tab', source: shortcuts, anchors: ['internal const string Statistics = "Ctrl+4";', '(ModifierKeys.Control, Key.D4 or Key.NumPad4 or Key.I) => TitleBarShortcutAction.SelectStatistics'] },
  { chord: 'Ctrl+5 / Ctrl+,', scope: 'settings tab', source: shortcuts, anchors: ['internal const string Settings = "Ctrl+5 / Ctrl+,";', '(ModifierKeys.Control, Key.D5 or Key.NumPad5 or Key.OemComma) => TitleBarShortcutAction.OpenSettings'] },
  { chord: 'Alt+U', scope: 'check or apply update', source: shortcuts, anchors: ['internal const string Update = "Alt+U";', '(ModifierKeys.Alt, Key.U) => TitleBarShortcutAction.CheckOrApplyUpdate'] },
  { chord: 'Alt+N', scope: 'notifications', source: shortcuts, anchors: ['internal const string Notifications = "Alt+N";', '(ModifierKeys.Alt, Key.N) => TitleBarShortcutAction.OpenNotifications'] },
  { chord: 'Alt+W', scope: 'floating widget', source: shortcuts, anchors: ['internal const string Widget = "Alt+W";', '(ModifierKeys.Alt, Key.W) => TitleBarShortcutAction.ToggleWidget'] },
  { chord: 'Alt+M', scope: 'more menu', source: shortcuts, anchors: ['internal const string More = "Alt+M";', '(ModifierKeys.Alt, Key.M) => TitleBarShortcutAction.ToggleMoreMenu'] },
  { chord: 'Ctrl+/', scope: 'keyboard shortcuts sheet', source: shortcuts, anchors: ['internal const string Shortcuts = "Ctrl+/";', '(ModifierKeys.Control, Key.OemQuestion or Key.Divide) => TitleBarShortcutAction.OpenShortcuts'] },
  { chord: 'Ctrl+/', scope: 'keyboard shortcuts sheet dispatch', source: mainWindow, anchors: ['case TitleBarShortcutAction.OpenShortcuts:', 'ShowKeyboardShortcutsDialog();'] },
  { chord: 'Alt+F4', scope: 'close window (Windows-owned chord)', source: shortcuts, anchors: ['internal const string Close = "Alt+F4";', '(ModifierKeys.Alt, Key.F4) => TitleBarShortcutAction.CloseWindow'] },

  // Main window handler.
  { chord: 'wiring', scope: 'main window preview handler', source: mainWindowXaml, anchors: ['PreviewKeyDown="Window_PreviewKeyDown"'] },
  { chord: 'dispatch', scope: 'title bar resolver call', source: mainWindow, anchors: ['private void Window_PreviewKeyDown(', 'if (SettingsTabContent.IsCapturingHotkey) return;', 'var titleBarAction = KeyboardShortcuts.ResolveTitleBarAction(key, modifiers);'] },
  { chord: 'Ctrl+F', scope: 'rule search / settings search focus', source: mainWindow, anchors: ['if (modifiers == ModifierKeys.Control && key == System.Windows.Input.Key.F)', 'if (SettingsTabContent.IsCapturingHotkey) return;', 'OpenSearch();'] },
  { chord: 'F5', scope: 'refresh rules', source: mainWindow, anchors: ['if (modifiers == ModifierKeys.None && key == System.Windows.Input.Key.F5)', 'RefreshRules(SearchBox.Text);'] },
  { chord: 'Ctrl+C / Alt+C', scope: 'copy rule path / executable name', source: mainWindow, anchors: ['key == System.Windows.Input.Key.C && modifiers == ModifierKeys.Control', 'key == System.Windows.Input.Key.C && modifiers == ModifierKeys.Alt', 'TryCopySelectedRuleText(copyExeName: false)', 'TryCopySelectedRuleText(copyExeName: true)'] },
  { chord: 'Home/End', scope: 'first/last rule row', source: mainWindow, anchors: ['if (e.Key == System.Windows.Input.Key.Home)', 'else if (e.Key == System.Windows.Input.Key.End)'] },
  { chord: 'Space/P', scope: 'pause live chart', source: mainWindow, anchors: ['ShouldToggleChartPause(', 'focusedControlOwnsKey: FocusedControlOwnsPauseKey(Keyboard.FocusedElement)'] },
  { chord: 'Space/arrows/Tab', scope: 'rules grid', source: mainWindow, anchors: ['if (e.Key == System.Windows.Input.Key.Space)', 'ToggleRuleAndAdvanceSelection(grid);', 'else if (e.Key == System.Windows.Input.Key.Tab)'] },
  { chord: 'Escape', scope: 'grid closes header search', source: mainWindow, anchors: ['if (e.Key == System.Windows.Input.Key.Escape && HeaderSearchBar?.Visibility == Visibility.Visible)', 'CloseSearch(clearText: true);'] },
  { chord: 'Down/Enter/Tab', scope: 'search moves into the grid', source: mainWindow, anchors: ['if (e.Key == System.Windows.Input.Key.Down || e.Key == System.Windows.Input.Key.Enter || e.Key == System.Windows.Input.Key.Tab)'] },

  // Settings.
  { chord: 'wiring', scope: 'settings preview handler', source: settingsXaml, anchors: ['PreviewKeyDown="SettingsView_PreviewKeyDown"'] },
  { chord: 'Ctrl+F', scope: 'settings search focus (from the main window)', source: settingsView, anchors: ['public bool FocusSearch()', 'SearchBox.Focus();'] },
  { chord: 'Escape', scope: 'layered settings escape', source: settingsView, anchors: ['if (e.Key != Key.Escape) return;', 'if (TryHandleEscapeKey()) e.Handled = true;', 'internal bool TryHandleEscapeKey()', 'CloseRequested?.Invoke(this, EventArgs.Empty);'] },
  { chord: 'Recorder', scope: 'hotkey capture', source: settingsView, anchors: ['private void HotkeyBox_PreviewKeyDown', 'GlobalHotkeyService.IsReservedKey(key)', 'KeyboardShortcuts.IsOwnedByMainWindow(key, modifiers)', 'TryApplyHotkey(box, candidate);'] },
  { chord: 'Enter/Escape', scope: 'backup folder field', source: settingsView, anchors: ['private void BackupFolderBox_KeyDown', 'if (e.Key == Key.Enter)', 'else if (e.Key == Key.Escape)'] },

  // Dialogs and secondary surfaces.
  { chord: 'Escape/F1', scope: 'about dialog close', source: aboutWindow, anchors: ['if (e.Key is not (Key.Escape or Key.F1)) return;'] },
  { chord: 'Escape', scope: 'onboarding close', source: onboarding, anchors: ['if (e.Key == Key.Escape)'] },
  { chord: 'Escape', scope: 'update notice close', source: updateNotice, anchors: ['if (e.Key != Key.Escape) return;'] },
  { chord: 'Escape', scope: 'backup restore cancel', source: backupDialog, anchors: ['if (e.Key == Key.Escape)'] },
  { chord: 'Escape', scope: 'floating widget close', source: trafficWidget, anchors: ['if (e.Key == Key.Escape)'] },
  { chord: 'Escape', scope: 'tray pin tip close', source: trayPinTip, anchors: ['if (e.Key == Key.Escape)'] },
  { chord: 'Escape', scope: 'prompt stack dismiss', source: promptStack, anchors: ['if (e.Key != System.Windows.Input.Key.Escape) return;'] },
  { chord: 'Escape', scope: 'protection details popup close and focus return', source: protectionStatus, anchors: ['if (e.Key != Key.Escape) return;', 'DetailsButton.Focus();'] },
  { chord: 'Escape/Left/Right', scope: 'tray menu and flyouts', source: trayMenu, anchors: ['if (e.Key == Key.Escape)', 'var openKey = _flyoutSide == TrayFlyoutSide.Left ? Key.Left : Key.Right;'] },
  { chord: 'Escape', scope: 'connections log search clear', source: connectionsLog, anchors: ['if (e.Key == System.Windows.Input.Key.Escape && !string.IsNullOrEmpty(SearchBox?.Text))'] },
  { chord: 'Escape (shortcuts sheet)', scope: 'clear search then close', source: sheetWindow, anchors: ['if (!string.IsNullOrEmpty(SearchBox.Text))', 'ClearSearch(focusField: true);', 'Close();'] },
];

for (const entry of INVENTORY) {
  for (const anchor of entry.anchors) {
    if (!entry.source.includes(anchor)) {
      problems.push(`${entry.chord} (${entry.scope}): missing anchor ${JSON.stringify(anchor)}`);
    }
  }
}

// Every resolver action must still have a dispatch case, and the two-modifier
// copy chord must not come back.
const ACTION_ENUM = read('src/CyberWall.UI/Controls/KeyboardShortcuts.cs')
  .match(/public enum TitleBarShortcutAction\s*\{([^}]*)\}/)?.[1] ?? '';
for (const name of ACTION_ENUM.split(',').map((part) => part.trim().split('=')[0].trim())) {
  if (!name || name === 'None') continue;
  if (!mainWindow.includes(`case TitleBarShortcutAction.${name}:`)) {
    problems.push(`TitleBarShortcutAction.${name} has no dispatch case in ExecuteTitleBarShortcut`);
  }
}
if (mainWindow.includes('ModifierKeys.Control | ModifierKeys.Shift')) {
  problems.push('the two-modifier copy chord (Ctrl+Shift+C) is back in MainWindow.xaml.cs');
}

// Keyboard shortcuts sheet: modal, searchable, theme-tokenized, reachable from
// every app menu surface that offers Help.
for (const [label, source, anchor] of [
  ['sheet search field', sheetXaml, 'x:Name="SearchBox"'],
  ['sheet groups container', sheetXaml, 'x:Name="GroupsPanel"'],
  ['sheet empty state', sheetXaml, 'x:Name="EmptyText"'],
  ['sheet focus trap', sheetXaml, 'KeyboardNavigation.TabNavigation="Cycle"'],
  ['sheet Esc badge', sheetXaml, 'AutomationProperties.AcceleratorKey="Esc"'],
  ['sheet dynamic hotkeys', sheetModel, 'settings.GlobalHotkey'],
  ['sheet widget hotkey', sheetModel, 'settings.WidgetHotkey'],
  ['sheet text-field context menu', sheetXaml, 'TextFieldContextMenu.Enabled="True"'],
  ['More > Help shortcuts item', mainWindowXaml, 'x:Name="MoreShortcutsItem"'],
  ['More > Help shortcut gesture', mainWindowXaml, 'InputGestureText="Ctrl+/"'],
  ['sheet modal backdrop', mainShortcuts, 'ModalBackdrop.ShowModal(dialog, dialog.Close'],
  ['tray Help shortcuts item', trayXaml, 'x:Name="SubShortcutsBtn"'],
  ['widget Help shortcuts item', widgetXaml, 'x:Name="WidgetShortcutsItem"'],
]) {
  if (anchor && !source.includes(anchor)) problems.push(`missing ${label}: ${anchor}`);
}
if (/#[0-9A-Fa-f]{6}/.test(sheetXaml)) problems.push('sheet XAML must use theme resources, not literal colors');

// Global hotkey wiring: registration, the two ids, parsing and release on quit.
for (const anchor of [
  'public const int MainHotkeyId = 9101;',
  'public const int WidgetHotkeyId = 9102;',
  'RegisterHotKey(_hwnd, id, modifiers | MOD_NOREPEAT, vk)',
  'UnregisterHotKey(_hwnd, id)',
]) {
  if (!globalHotkey.includes(anchor)) problems.push(`GlobalHotkeyService.cs missing anchor ${JSON.stringify(anchor)}`);
}
if ((mainWindow.match(/_hotkeys\.RegisterBoth\(this, App\.Settings\.GlobalHotkey, App\.Settings\.WidgetHotkey\);/g) ?? []).length < 2) {
  problems.push('MainWindow must register both global hotkeys on startup and on reconfigure');
}
if (!mainWindow.includes('_hotkeys.Dispose();')) {
  problems.push('MainWindow no longer releases the global hotkeys on close');
}
if (!appSettings.includes('GlobalHotkey') || !appSettings.includes('WidgetHotkey')) {
  problems.push('AppSettings no longer declares the global hotkey settings');
}

// Same-line two-modifier scan. Local chords use one modifier; two are reserved
// for the global hotkeys, whose user-configured chord lives outside this scan.
// The exemption list is empty: the Win+Up/Win+Down window gestures use a single
// ModifierKeys value in a tuple, not a two-modifier expression.
const EXEMPTIONS = [];
const sourceFiles = [];
const walk = (dir) => {
  for (const entry of readdirSync(dir, { withFileTypes: true })) {
    if (entry.name === 'obj' || entry.name === 'bin') continue;
    const full = path.join(dir, entry.name);
    if (entry.isDirectory()) walk(full);
    else if (entry.name.endsWith('.cs') || entry.name.endsWith('.xaml')) sourceFiles.push(full);
  }
};
walk(path.join(root, 'src/CyberWall.UI'));

const BITWISE = /ModifierKeys\.(Control|Alt|Shift|Windows)\s*\|\s*ModifierKeys\.(Control|Alt|Shift|Windows)/;
const CONJUNCTION = /ModifierKeys\.(Control|Alt|Shift|Windows)\b[^;]*&&[^;]*ModifierKeys\.(Control|Alt|Shift|Windows)\b/;
for (const file of sourceFiles) {
  const base = path.basename(file);
  const lines = readFileSync(file, 'utf8').split(/\r?\n/);
  lines.forEach((line, index) => {
    const trimmed = line.trim();
    if (trimmed.startsWith('//') || trimmed.startsWith('*') || trimmed.startsWith('<!--')) return;
    const exempt = EXEMPTIONS.some((entry) => entry.file === base && line.includes(entry.snippet));
    if (exempt) return;
    if (BITWISE.test(line)) {
      problems.push(`${path.relative(root, file)}:${index + 1}: two-modifier chord (suite scope rule): ${trimmed}`);
      return;
    }
    const positives = line.replace(/!=\s*ModifierKeys\.\w+/g, '').replace(/ModifierKeys\.None/g, '');
    if (CONJUNCTION.test(positives)) {
      problems.push(`${path.relative(root, file)}:${index + 1}: two-modifier chord (suite scope rule): ${trimmed}`);
    }
  });
  if (base.endsWith('.xaml')) {
    for (const match of readFileSync(file, 'utf8').matchAll(/(?:InputGestureText|Gesture)="([^"]+)"/g)) {
      if (match[1].split('+').length > 2) {
        problems.push(`${path.relative(root, file)}: menu gesture with two modifiers (suite scope rule): ${match[1]}`);
      }
    }
  }
}

if (problems.length) {
  console.error('KEYBOARD INVENTORY FAIL CyberWall');
  for (const problem of problems) console.error(` - ${problem}`);
  process.exit(1);
}
console.log(`KEYBOARD INVENTORY PASS CyberWall (${INVENTORY.length} documented shortcuts, no two-modifier local chords)`);

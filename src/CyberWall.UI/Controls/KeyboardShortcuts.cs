using System.Windows.Input;

namespace CyberWall.UI.Controls;

public enum TitleBarShortcutAction
{
    None = 0,
    ToggleAbout,
    SelectFirewall,
    SelectTraffic,
    SelectConnections,
    SelectStatistics,
    OpenSettings,
    CheckOrApplyUpdate,
    OpenNotifications,
    ToggleWidget,
    ToggleMoreMenu,
    OpenShortcuts,
    RestoreOrMinimizeWindow,
    MaximizeWindow,
    CloseWindow
}

/// <summary>
/// Centralized keyboard shortcut constants and key routing for main-window title bar controls,
/// following the CyberManager suite convention.
/// </summary>
internal static class KeyboardShortcuts
{
    internal const string About = "F1";
    internal const string Firewall = "Ctrl+1";
    internal const string TrafficMonitor = "Ctrl+2";
    internal const string ConnectionsLog = "Ctrl+3";
    internal const string Statistics = "Ctrl+4";
    internal const string Settings = "Ctrl+5 / Ctrl+,";
    internal const string Update = "Alt+U";
    internal const string Notifications = "Alt+N";
    internal const string Widget = "Alt+W";
    internal const string More = "Alt+M";
    internal const string Shortcuts = "Ctrl+/";
    internal const string Search = "Ctrl+F";
    internal const string Refresh = "F5";
    // The Windows gestures, repeated by the app only when the shell does not
    // take them (a frameless window can be left out of Aero Snap). Win+Down
    // restores a maximized window and minimizes a normal one.
    internal const string Minimize = "Win+↓";
    internal const string Restore = "Win+↓";
    internal const string Maximize = "Win+↑";
    internal const string Close = "Alt+F4";

    internal static TitleBarShortcutAction ResolveTitleBarAction(Key key, ModifierKeys modifiers) =>
        (modifiers, key) switch
        {
            (ModifierKeys.None, Key.F1) => TitleBarShortcutAction.ToggleAbout,
            (ModifierKeys.Alt, Key.M) => TitleBarShortcutAction.ToggleMoreMenu,
            (ModifierKeys.Control, Key.OemQuestion or Key.Divide) => TitleBarShortcutAction.OpenShortcuts,
            (ModifierKeys.Alt, Key.N) => TitleBarShortcutAction.OpenNotifications,
            (ModifierKeys.Alt, Key.F4) => TitleBarShortcutAction.CloseWindow,
            (ModifierKeys.Alt, Key.U) => TitleBarShortcutAction.CheckOrApplyUpdate,
            (ModifierKeys.Alt, Key.W) => TitleBarShortcutAction.ToggleWidget,
            // Win+Up and Win+Down are handled by Windows: the key only arrives
            // here when the shell did not consume it, so this is the fallback.
            // Win+Down restores a maximized window instead of minimizing it.
            (ModifierKeys.Windows, Key.Up) => TitleBarShortcutAction.MaximizeWindow,
            (ModifierKeys.Windows, Key.Down) => TitleBarShortcutAction.RestoreOrMinimizeWindow,
            (ModifierKeys.Control, Key.D1 or Key.NumPad1) => TitleBarShortcutAction.SelectFirewall,
            (ModifierKeys.Control, Key.D2 or Key.NumPad2 or Key.H) => TitleBarShortcutAction.SelectTraffic,
            (ModifierKeys.Control, Key.D3 or Key.NumPad3 or Key.L) => TitleBarShortcutAction.SelectConnections,
            (ModifierKeys.Control, Key.D4 or Key.NumPad4 or Key.I) => TitleBarShortcutAction.SelectStatistics,
            (ModifierKeys.Control, Key.D5 or Key.NumPad5 or Key.OemComma) => TitleBarShortcutAction.OpenSettings,
            _ => TitleBarShortcutAction.None
        };

    // Chords the main window handles outside the title-bar resolver: search,
    // refresh, the two copy actions, pause and the first/last row. They are the
    // display form GlobalHotkeyService.FormatHotkey produces, so they read as
    // labels (which they are) and not as a second handler of the same keys.
    private const string SearchChord = "Ctrl + F";
    private const string RefreshChord = "F5";
    private const string CopyPathChord = "Ctrl + C";
    private const string CopyExeNameChord = "Alt + C";
    private const string PauseChord = "P";
    private const string FirstRowChord = "Home";
    private const string LastRowChord = "End";

    /// <summary>
    /// True when the main window handles this chord itself before any focused
    /// control sees it. Settings refuses these as global hotkeys: registering
    /// one would silently kill the window shortcut.
    /// </summary>
    internal static bool IsOwnedByMainWindow(Key key, ModifierKeys modifiers) =>
        ResolveTitleBarAction(key, modifiers) != TitleBarShortcutAction.None
        || Services.GlobalHotkeyService.FormatHotkey(modifiers, key) is
            SearchChord or RefreshChord or CopyPathChord or CopyExeNameChord
            or PauseChord or FirstRowChord or LastRowChord;
}


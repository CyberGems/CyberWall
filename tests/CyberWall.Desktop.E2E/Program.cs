using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using CyberWall.Common.I18n;
using CyberWall.Common.Settings;
using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using FlaUI.Core.Input;
using FlaUI.Core.WindowsAPI;
using FlaUI.UIA3;

namespace CyberWall.Desktop.E2E;

/// <summary>
/// Desktop end-to-end test for CyberWall.
///
/// It starts the real built application over a throwaway profile
/// (<c>CYBERWALL_USER_DATA_DIR</c>), walks the first-run onboarding window through
/// UI Automation (FlaUI), picks the Light theme and finishes the guide. It then
/// closes the main window through its own close button, reads settings.json to
/// prove the theme and the onboarding flag reached disk, and relaunches over the
/// same profile to prove the theme is restored and onboarding does not appear again.
/// On the second launch it also picks a non-default accent tint in Settings,
/// moves and resizes the main window, opens and closes the About dialog, the tray
/// context menu and the floating traffic widget, drags the widget away from its
/// first spot, changes its graph and session visibility preferences and leaves it
/// open so a third launch proves the accent tint and the main window position and
/// size are restored and the widget comes back visible at the dragged position.
/// On that third launch it checks the restored graph and session preferences, fills
/// the work area with the custom maximize action, turns off the widget
/// always-on-top pin, turns on the widget compact mode from its More options menu,
/// verifies the graph and session entries are disabled while compact mode is active,
/// double-clicks the widget to switch compact mode off and back on and switches the
/// interface language to Spanish; a fourth launch proves the translated UI and
/// setting, the Spanish floating widget labels, tray menu and About dialog, the
/// restored maximized window, always-on-top pin state and compact mode preference
/// checked in the widget menu with graph and session entries disabled. Finally it
/// walks every shipped language and theme, proving the More > Help submenu and the
/// tray Help flyout keep their standard labels and row order in each one.
///
/// The test profile also switches off the firewall, the global hotkeys, the
/// startup task and automatic backups, and the app's test-profile guards skip
/// the machine-wide firewall and startup side effects. The real ProgramData
/// profile is snapshotted before the run and compared afterwards, so a leak in
/// that isolation seam fails the test instead of touching the user's settings.
/// </summary>
internal static class Program
{
    private const string UserDataVariable = "CYBERWALL_USER_DATA_DIR";
    private const string CommandFileVariable = "CYBERWALL_E2E_COMMAND_FILE";
    private const int StartupTimeoutMs = 60_000;
    private const string OnboardingTitle = "Welcome to CyberWall";
    private const string MainTitle = "CyberWall";
    private const string CloseApplicationName = "Close application";
    private const string TrayMenuTitle = "CyberWall Menu";
    private const string ToggleWidgetName = "Network widget...";
    private const string CloseWidgetName = "Close widget";
    private const string SpanishNativeName = "Español";
    private const string SpanishCloseApplicationName = "Cerrar aplicación";
    private const string SpanishSettingsButtonName = "Configuración";
    private const string SpanishSettingsTitle = "Ajustes";
    private const string SpanishLanguageLabel = "Idioma de la interfaz";
    private const string SpanishRoseName = "Rosa";
    private const string SpanishToggleWidgetName = "Widget de red...";
    private const string SpanishCloseWidgetName = "Cerrar widget";
    private const string SpanishMoreOptionsName = "Más opciones";
    private const string SpanishHelpName = "Ayuda";
    private const string SpanishDownloadLabel = "Descarga";
    private const string SpanishTrayMenuTitle = "Menú de CyberWall";
    private const string SpanishHideCyberWallName = "Ocultar CyberWall";
    private const string SpanishCloseName = "Cerrar";
    private const string SpanishAboutMenuItemName = "Acerca de CyberWall...";
    private const string SpanishAboutWindowTitle = "Acerca de";
    private const string SpanishAboutUpdatesLabel = "Actualizaciones y Mantenimiento";
    private const string PinWidgetName = "Always on top";
    private const string SpanishPinWidgetName = "Siempre encima";
    private const string MoreOptionsName = "More options";
    private const string CompactModeMenuItemName = "Compact mode";
    private const string WidgetViewMenuName = "Widget view";
    private const string WidgetViewFullName = "Full";
    private const string WidgetGraphMenuItemName = "Show live graph";
    private const string WidgetSessionMenuItemName = "Show session totals";
    private const string SpanishCompactModeName = "Modo compacto";
    private const string SpanishWidgetViewMenuName = "Vista del widget";
    private const string SpanishWidgetViewFullName = "Completa";
    private const string SpanishWidgetGraphMenuItemName = "Mostrar gráfico en vivo";
    private const string SpanishWidgetSessionMenuItemName = "Mostrar totales de sesión";
    private const string MaximizeWindowName = "Maximize";
    private const string RestoreWindowName = "Restore";
    private const string SpanishRestoreWindowName = "Restaurar";
    private const uint MouseEventLeftDown = 0x0002;
    private const uint MouseEventLeftUp = 0x0004;
    private const uint SwpNoZOrder = 0x0004;
    private const uint SwpNoActivate = 0x0010;
    private const int WidgetDragHorizontal = -160;
    private const int WidgetDragVertical = -120;

    private static readonly JsonSerializerOptions WriteOptions = new() { WriteIndented = true };

    private static readonly string[] HelpTrayKeys =
    [
        "ShortcutsSheetTitle", "OnlineDocs", "Faq", "Changelog", "ReportIssue", "CopyDiagInfo",
        "GitHubStar", "Website", "Donate", "TrayMenuPinTip", "CheckForUpdates", "AboutCyberWall",
    ];

    private static readonly string[] HelpMoreKeys =
    [
        "ShortcutsSheetTitle", "OnlineDocs", "Faq", "Changelog", "ReportIssue", "CopyDiagInfo",
        "GitHubStar", "Website", "TrayMenuPinTip", "CheckForUpdates", "AboutCyberWall",
    ];

    /// <summary>DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2, as the app itself declares.</summary>
    private static readonly IntPtr DpiAwarenessContextPerMonitorV2 = new(-4);

    [DllImport("user32.dll")]
    private static extern IntPtr SetThreadDpiAwarenessContext(IntPtr context);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool SetCursorPos(int x, int y);

    [DllImport("user32.dll")]
    private static extern int GetSystemMetrics(int index);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hWnd, out WindowRect rect);

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter,
        int x, int y, int cx, int cy, uint flags);

    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr hWnd, uint flags);

    [DllImport("user32.dll")]
    private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MonitorInfo lpmi);

    [DllImport("user32.dll")]
    private static extern void mouse_event(uint flags, uint dx, uint dy, uint data, UIntPtr extraInfo);

    [StructLayout(LayoutKind.Sequential)]
    private struct WindowRect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo
    {
        public uint Size;
        public WindowRect Monitor;
        public WindowRect Work;
        public uint Flags;
    }

    private static int Main()
    {
        // FlaUI turns an element's bounding rectangle into a screen point, so the
        // host must agree with the app on the DPI scale. Without this an unscaled
        // click lands off the control and is silently swallowed.
        SetThreadDpiAwarenessContext(DpiAwarenessContextPerMonitorV2);

        var repoRoot = ResolveRepoRoot();
        var exePath = Path.Combine(repoRoot, "src", "CyberWall.UI", "bin", "Debug",
            "net10.0-windows", "CyberWall.exe");
        if (!File.Exists(exePath))
        {
            Fail($"CyberWall.exe not found at {exePath}. Build src/CyberWall.UI first.");
            return 1;
        }

        var profile = Path.Combine(Path.GetTempPath(), "cyberwall-desktop-e2e-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(profile);
        var realProfileBefore = SnapshotRealProfile();
        try
        {
            RunScenario(exePath, profile);
            AssertRealProfileUntouched(realProfileBefore);
            Console.WriteLine("E2E PASS: isolated profile, onboarding walked in the real app, Light theme and onboarding written to settings.json, theme restored after a relaunch, accent tint, main window bounds, dragged widget position, widget graph and session visibility preferences, widget compact mode toggled from the menu and by double-click, widget always-on-top preference changed and restored across the next launches, disabled widget graph and session entries in compact mode, maximized main window restored in the final launch, interface language changed to Spanish and restored with the floating widget, tray menu and About dialog translated after the final launch, About, tray menu and floating widget opened and closed, Help menus verified in six languages and three themes, real profile untouched");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("E2E FAIL: " + ex);
            return 1;
        }
        finally
        {
            TryDelete(profile);
        }
    }

    private static void RunScenario(string exePath, string profile)
    {
        // A profile that has not completed onboarding, starts in English on the
        // signature theme and keeps every machine-wide integration off. The
        // firewall is paused so the UI test never touches the WFP policy, the
        // hotkeys are empty so it never steals the user's shortcuts, and closing
        // the window exits instead of hiding to the tray.
        WriteSeedSettings(profile);

        using (var app = Launch(exePath, profile))
        using (var automation = new UIA3Automation())
        {
            try
            {
                var onboarding = WaitForWindow(automation, app, TimeSpan.FromMilliseconds(StartupTimeoutMs),
                    OnboardingTitle);
                Console.WriteLine("Opened: " + onboarding.Title);

                // Real input: pick Light on a theme card, then walk the two
                // remaining steps to finish the guide.
                AutomationElement? ResolveOnboarding() =>
                    WindowByTitle(automation, app.ProcessId, OnboardingTitle);
                var light = WaitForElement(automation, ResolveOnboarding, "Light",
                    TimeSpan.FromSeconds(30), ControlType.RadioButton);
                var onboardingRoot = ResolveOnboarding()
                    ?? throw new InvalidOperationException("The onboarding window disappeared.");
                ClickCard(onboardingRoot, light);
                WaitForSelected(automation, ResolveOnboarding, "Light", TimeSpan.FromSeconds(10));

                var afterLightClick = WaitForSettings(profile,
                    root => root.GetProperty("OnboardingCompleted").GetBoolean() == false
                        && root.GetProperty("Theme").GetInt32() == 2,
                    "Theme=2 with onboarding still open", TimeSpan.FromSeconds(10));
                Assert(afterLightClick.GetProperty("OnboardingCompleted").GetBoolean() == false,
                    "Onboarding should still be unfinished after only picking the theme.");

                Click(WaitForElement(automation, ResolveOnboarding, "Next",
                    TimeSpan.FromSeconds(10), ControlType.Button));
                WaitForElement(automation, ResolveOnboarding, "Protection and behavior",
                    TimeSpan.FromSeconds(10), ControlType.Text);

                Click(WaitForElement(automation, ResolveOnboarding, "Next",
                    TimeSpan.FromSeconds(10), ControlType.Button));
                WaitForElement(automation, ResolveOnboarding, "Get started",
                    TimeSpan.FromSeconds(10), ControlType.Button);

                Click(WaitForElement(automation, ResolveOnboarding, "Get started",
                    TimeSpan.FromSeconds(10), ControlType.Button));
                WaitForWindowGone(app.ProcessId, OnboardingTitle, TimeSpan.FromSeconds(15));

                WaitForSettings(profile,
                    root => root.GetProperty("OnboardingCompleted").GetBoolean(),
                    "OnboardingCompleted=true", TimeSpan.FromSeconds(15));

                // Close through the real title-bar button. MinimizeToTrayOnClose is
                // false in the seeded profile, so the app exits and flushes settings.
                AutomationElement? ResolveMain() =>
                    WindowByTitle(automation, app.ProcessId, MainTitle, exact: true);
                Click(WaitForElement(automation, ResolveMain, CloseApplicationName,
                    TimeSpan.FromSeconds(15), ControlType.Button));
                WaitForExit(app, TimeSpan.FromSeconds(20));
            }
            finally
            {
                if (!app.HasExited)
                    app.Kill();
            }
        }

        // Provenance: the values must be in settings.json, not only in the UI.
        var saved = ReadSettings(profile);
        Assert(saved.GetProperty("Theme").GetInt32() == 2,
            $"settings.json should store Light (2) but stores {saved.GetProperty("Theme").GetInt32()}");
        Assert(saved.GetProperty("OnboardingCompleted").GetBoolean(),
            "settings.json should store OnboardingCompleted=true");
        Assert(saved.GetProperty("FirewallEnabled").GetBoolean() == false,
            "settings.json should keep FirewallEnabled=false in the test profile");
        Assert(saved.GetProperty("MainWindowBoundsSaved").GetBoolean(),
            "settings.json should store MainWindowBoundsSaved=true after closing the main window");
        var initialMainLeft = saved.GetProperty("MainWindowLeft").GetDouble();
        var initialMainTop = saved.GetProperty("MainWindowTop").GetDouble();
        var initialMainWidth = saved.GetProperty("MainWindowWidth").GetDouble();
        var initialMainHeight = saved.GetProperty("MainWindowHeight").GetDouble();

        // Relaunch over the same profile: the main window must come up without
        // onboarding and with the Light card selected in Settings, which can only
        // happen if Theme was read back from disk.
        double initialWidgetLeft = 0;
        double initialWidgetTop = 0;
        using (var second = Launch(exePath, profile))
        using (var automation2 = new UIA3Automation())
        {
            try
            {
                var mainHandle = WaitForMainWindowHandle(automation2, second,
                    TimeSpan.FromMilliseconds(StartupTimeoutMs));
                Console.WriteLine("Opened: " + ReadWindowTitle(mainHandle));

                AutomationElement? ResolveMain() => WindowByHandle(automation2, mainHandle);
                var settingsButton = WaitForElement(automation2, ResolveMain, "Settings",
                    TimeSpan.FromSeconds(30), ControlType.Button);
                // Give the dispatcher time to honor the pending onboarding request,
                // so a regression cannot slip past this check.
                Thread.Sleep(1500);
                AssertNoWindow(second.ProcessId, OnboardingTitle);
                Click(settingsButton);

                WaitForElement(automation2, ResolveMain, "Light",
                    TimeSpan.FromSeconds(20), ControlType.RadioButton);
                WaitForSelected(automation2, ResolveMain, "Light", TimeSpan.FromSeconds(10));

                // Pick a non-default accent tint in Settings and prove it reaches disk.
                var rose = WaitForElement(automation2, ResolveMain, "Rose",
                    TimeSpan.FromSeconds(10), ControlType.RadioButton);
                var settingsRoot = ResolveMain()
                    ?? throw new InvalidOperationException("The main window disappeared.");
                ClickCard(settingsRoot, rose);
                WaitForSelected(automation2, ResolveMain, "Rose", TimeSpan.FromSeconds(10));
                WaitForSettings(profile,
                    root => root.GetProperty("AccentTint").GetString() == "rose",
                    "AccentTint=rose", TimeSpan.FromSeconds(10));

                OpenAndCloseTrafficWidget(automation2, second, ResolveMain, profile);
                var initialWidget = WaitForSettings(profile,
                    root => root.GetProperty("TrafficWidgetBoundsSaved").GetBoolean(),
                    "TrafficWidgetBoundsSaved=true before the drag", TimeSpan.FromSeconds(10));
                initialWidgetLeft = initialWidget.GetProperty("TrafficWidgetLeft").GetDouble();
                initialWidgetTop = initialWidget.GetProperty("TrafficWidgetTop").GetDouble();
                OpenAndCloseAbout(automation2, second, ResolveMain);
                OpenAndCloseTrayMenu(automation2, second, profile);

                // Drag the widget away from its first spot, leave it open while
                // closing the app, so the next launch has to restore it at the
                // dragged position.
                OpenTrafficWidget(automation2, second, ResolveMain, profile);
                var secondWidgetHandle = WaitForWidgetWindowHandle(automation2, second.ProcessId,
                    mainHandle, TimeSpan.FromSeconds(10));
                OpenWidgetMenu(automation2, secondWidgetHandle, MoreOptionsName);
                var graphItem = WaitForElementInProcessWindows(automation2, second.ProcessId,
                    WidgetGraphMenuItemName, TimeSpan.FromSeconds(10), ControlType.MenuItem);
                WaitForToggleState(graphItem, true, "Widget graph 'Show live graph'",
                    TimeSpan.FromSeconds(5));
                WaitForEnabledState(graphItem, true, "Widget graph menu item", TimeSpan.FromSeconds(5));
                var sessionItem = WaitForElementInProcessWindows(automation2, second.ProcessId,
                    WidgetSessionMenuItemName, TimeSpan.FromSeconds(10), ControlType.MenuItem);
                WaitForToggleState(sessionItem, false, "Widget session 'Show session totals'",
                    TimeSpan.FromSeconds(5));
                WaitForEnabledState(sessionItem, true, "Widget session menu item", TimeSpan.FromSeconds(5));
                Click(graphItem);
                WaitForSettings(profile,
                    root => root.GetProperty("TrafficWidgetShowGraph").GetBoolean() == false,
                    "TrafficWidgetShowGraph=false", TimeSpan.FromSeconds(10));
                WaitForElementGoneInProcessWindows(automation2, second.ProcessId,
                    WidgetGraphMenuItemName, ControlType.MenuItem, TimeSpan.FromSeconds(5));
                OpenWidgetMenu(automation2, secondWidgetHandle, MoreOptionsName);
                sessionItem = WaitForElementInProcessWindows(automation2, second.ProcessId,
                    WidgetSessionMenuItemName, TimeSpan.FromSeconds(10), ControlType.MenuItem);
                WaitForToggleState(sessionItem, false, "Widget session 'Show session totals'",
                    TimeSpan.FromSeconds(5));
                Click(sessionItem);
                WaitForSettings(profile,
                    root => root.GetProperty("TrafficWidgetShowSession").GetBoolean(),
                    "TrafficWidgetShowSession=true", TimeSpan.FromSeconds(10));
                WaitForElementGoneInProcessWindows(automation2, second.ProcessId,
                    WidgetSessionMenuItemName, ControlType.MenuItem, TimeSpan.FromSeconds(5));
                Console.WriteLine("Changed: floating traffic widget graph off and session totals on");
                DragTrafficWidget(automation2, second.ProcessId, mainHandle);
                MoveAndResizeMainWindow(mainHandle);
                Click(WaitForElement(automation2, ResolveMain, CloseApplicationName,
                    TimeSpan.FromSeconds(10), ControlType.Button));
                WaitForExit(second, TimeSpan.FromSeconds(20));
            }
            finally
            {
                if (!second.HasExited)
                    second.Kill();
            }
        }

        var afterSecondExit = ReadSettings(profile);
        Assert(afterSecondExit.GetProperty("AccentTint").GetString() == "rose",
            "settings.json should store AccentTint=rose");
        Assert(afterSecondExit.GetProperty("TrafficWidgetVisible").GetBoolean(),
            "settings.json should keep TrafficWidgetVisible=true while the widget stays open");
        Assert(afterSecondExit.GetProperty("TrafficWidgetShowGraph").GetBoolean() == false,
            "settings.json should store TrafficWidgetShowGraph=false");
        Assert(afterSecondExit.GetProperty("TrafficWidgetShowSession").GetBoolean(),
            "settings.json should store TrafficWidgetShowSession=true");
        Assert(afterSecondExit.GetProperty("TrafficWidgetBoundsSaved").GetBoolean(),
            "settings.json should store the widget position when the app closes with the widget open");
        var savedLeft = afterSecondExit.GetProperty("TrafficWidgetLeft").GetDouble();
        var savedTop = afterSecondExit.GetProperty("TrafficWidgetTop").GetDouble();
        Assert(Math.Abs(savedLeft - initialWidgetLeft) >= 20 || Math.Abs(savedTop - initialWidgetTop) >= 20,
            $"The dragged widget should persist a new position (initial {initialWidgetLeft},{initialWidgetTop}, saved {savedLeft},{savedTop}).");
        Assert(afterSecondExit.GetProperty("MainWindowBoundsSaved").GetBoolean(),
            "settings.json should store MainWindowBoundsSaved=true after the resize");
        Assert(afterSecondExit.GetProperty("MainWindowMaximized").GetBoolean() == false,
            "settings.json should keep MainWindowMaximized=false after the resize");
        var savedMainLeft = afterSecondExit.GetProperty("MainWindowLeft").GetDouble();
        var savedMainTop = afterSecondExit.GetProperty("MainWindowTop").GetDouble();
        var savedMainWidth = afterSecondExit.GetProperty("MainWindowWidth").GetDouble();
        var savedMainHeight = afterSecondExit.GetProperty("MainWindowHeight").GetDouble();
        Assert(Math.Abs(savedMainWidth - initialMainWidth) >= 40 &&
               Math.Abs(savedMainHeight - initialMainHeight) >= 40,
            $"The resized main window should persist new width and height (initial {initialMainWidth}x{initialMainHeight}, saved {savedMainWidth}x{savedMainHeight}).");
        Assert(Math.Abs(savedMainLeft - initialMainLeft) >= 10 ||
               Math.Abs(savedMainTop - initialMainTop) >= 10,
            $"The moved main window should persist a new position (initial {initialMainLeft},{initialMainTop}, saved {savedMainLeft},{savedMainTop}).");

        // Relaunch with the widget left open: it must come back visible at the
        // saved position, and closing it must persist false again.
        using (var third = Launch(exePath, profile))
        using (var automation3 = new UIA3Automation())
        {
            try
            {
                var mainHandle = WaitForMainWindowHandle(automation3, third,
                    TimeSpan.FromMilliseconds(StartupTimeoutMs));
                Console.WriteLine("Opened: " + ReadWindowTitle(mainHandle));
                WaitForRestoredWindowBounds(mainHandle,
                    savedMainLeft, savedMainTop, savedMainWidth, savedMainHeight,
                    TimeSpan.FromSeconds(10));
                Console.WriteLine("Restored: main window position and size");
                AutomationElement? ResolveMain() => WindowByHandle(automation3, mainHandle);

                // Maximize through the custom work-area fill so the fourth launch
                // must restore both MainWindowMaximized and the normal bounds.
                Click(WaitForElement(automation3, ResolveMain, MaximizeWindowName,
                    TimeSpan.FromSeconds(10), ControlType.Button));
                WaitForWorkAreaFilled(mainHandle, TimeSpan.FromSeconds(10));
                WaitForElement(automation3, ResolveMain, RestoreWindowName,
                    TimeSpan.FromSeconds(10), ControlType.Button);
                Console.WriteLine("Maximized: main window fills the work area");

                WaitForVisibleWindowCount(third.ProcessId, MainTitle, exact: true, expected: 2,
                    TimeSpan.FromSeconds(15));
                var closeWidget = WaitForElementInProcessWindows(automation3, third.ProcessId,
                    CloseWidgetName, TimeSpan.FromSeconds(15), ControlType.Button);
                Console.WriteLine("Restored: floating traffic widget");
                Assert(ReadSettings(profile).GetProperty("TrafficWidgetVisible").GetBoolean(),
                    "settings.json should still report TrafficWidgetVisible=true after the relaunch");

                // Turn off Always on top so the fourth launch must restore the pin
                // state and the saved preference.
                var pin = WaitForElementInProcessWindows(automation3, third.ProcessId, PinWidgetName,
                    TimeSpan.FromSeconds(10), ControlType.Button);
                WaitForToggleState(pin, true, "Widget pin 'Always on top'",
                    TimeSpan.FromSeconds(5));
                var widgetHandle = WaitForWidgetWindowHandle(automation3, third.ProcessId, mainHandle,
                    TimeSpan.FromSeconds(10));
                SetForegroundWindow(widgetHandle);
                Thread.Sleep(250);
                pin.Click();
                WaitForSettings(profile,
                    root => root.GetProperty("TrafficWidgetAlwaysOnTop").GetBoolean() == false,
                    "TrafficWidgetAlwaysOnTop=false", TimeSpan.FromSeconds(10));
                Console.WriteLine("Changed: floating traffic widget always-on-top off");

                // The graph and session visibility preferences changed on the
                // previous launch must be restored in the widget menu.
                AutomationElement? ResolveWidget() => WindowByHandle(automation3, widgetHandle);
                OpenWidgetMenu(automation3, widgetHandle, MoreOptionsName);
                var widgetGraphItem = WaitForElementInProcessWindows(automation3, third.ProcessId,
                    WidgetGraphMenuItemName, TimeSpan.FromSeconds(10), ControlType.MenuItem);
                WaitForToggleState(widgetGraphItem, false, "Widget graph 'Show live graph'",
                    TimeSpan.FromSeconds(5));
                WaitForEnabledState(widgetGraphItem, true, "Widget graph menu item",
                    TimeSpan.FromSeconds(5));
                var widgetSessionItem = WaitForElementInProcessWindows(automation3, third.ProcessId,
                    WidgetSessionMenuItemName, TimeSpan.FromSeconds(10), ControlType.MenuItem);
                WaitForToggleState(widgetSessionItem, true, "Widget session 'Show session totals'",
                    TimeSpan.FromSeconds(5));
                WaitForEnabledState(widgetSessionItem, true, "Widget session menu item",
                    TimeSpan.FromSeconds(5));
                Console.WriteLine("Restored: floating traffic widget graph and session preferences");

                // Turn on compact mode from the widget's own More options menu (the
                // view submenu) and prove it reaches disk, so the fourth launch must
                // restore it.
                SelectWidgetView(automation3, third.ProcessId, WidgetViewMenuName, CompactModeMenuItemName);
                WaitForSettings(profile,
                    root => root.GetProperty("TrafficWidgetCompactMode").GetBoolean(),
                    "TrafficWidgetCompactMode=true", TimeSpan.FromSeconds(10));
                WaitForElementGoneInProcessWindows(automation3, third.ProcessId,
                    CompactModeMenuItemName, ControlType.MenuItem, TimeSpan.FromSeconds(5));
                Console.WriteLine("Changed: floating traffic widget compact mode on");

                // Compact mode disables the graph and session entries without
                // changing their saved checked states.
                OpenWidgetMenu(automation3, widgetHandle, MoreOptionsName);
                widgetGraphItem = WaitForElementInProcessWindows(automation3, third.ProcessId,
                    WidgetGraphMenuItemName, TimeSpan.FromSeconds(10), ControlType.MenuItem);
                WaitForToggleState(widgetGraphItem, false, "Widget graph 'Show live graph'",
                    TimeSpan.FromSeconds(5));
                WaitForEnabledState(widgetGraphItem, false, "Widget graph menu item in compact mode",
                    TimeSpan.FromSeconds(5));
                widgetSessionItem = WaitForElementInProcessWindows(automation3, third.ProcessId,
                    WidgetSessionMenuItemName, TimeSpan.FromSeconds(10), ControlType.MenuItem);
                WaitForToggleState(widgetSessionItem, true, "Widget session 'Show session totals'",
                    TimeSpan.FromSeconds(5));
                WaitForEnabledState(widgetSessionItem, false, "Widget session menu item in compact mode",
                    TimeSpan.FromSeconds(5));
                var viewMenuItem = WaitForElementInProcessWindows(automation3, third.ProcessId,
                    WidgetViewMenuName, TimeSpan.FromSeconds(10), ControlType.MenuItem);
                Expand(viewMenuItem);
                var compactMenuItem = WaitForElementInProcessWindows(automation3, third.ProcessId,
                    CompactModeMenuItemName, TimeSpan.FromSeconds(10), ControlType.MenuItem);
                WaitForToggleState(compactMenuItem, true, "Widget compact mode 'Compact mode'",
                    TimeSpan.FromSeconds(5));
                Console.WriteLine("Disabled: widget graph and session menu entries in compact mode");
                var widgetMore = WaitForElement(automation3, ResolveWidget, MoreOptionsName,
                    TimeSpan.FromSeconds(10), ControlType.Button);
                widgetMore.Click();
                WaitForElementGoneInProcessWindows(automation3, third.ProcessId,
                    CompactModeMenuItemName, ControlType.MenuItem, TimeSpan.FromSeconds(5));

                // Double-clicking the widget body cycles the three views: compact
                // (on now) -> mini -> full -> compact, persisting each state.
                ToggleWidgetViewByDoubleClick(profile, widgetHandle, compact: false, mini: true);
                ToggleWidgetViewByDoubleClick(profile, widgetHandle, compact: false, mini: false);
                ToggleWidgetViewByDoubleClick(profile, widgetHandle, compact: true, mini: false);
                Console.WriteLine("Toggled: floating traffic widget views compact, mini, full, compact by double-click");

                Click(closeWidget);
                WaitForSettings(profile,
                    root => root.GetProperty("TrafficWidgetVisible").GetBoolean() == false,
                    "TrafficWidgetVisible=false", TimeSpan.FromSeconds(10));
                WaitForVisibleWindowCount(third.ProcessId, MainTitle, exact: true, expected: 1,
                    TimeSpan.FromSeconds(15));

                var restored = WaitForSettings(profile,
                    root => root.GetProperty("TrafficWidgetBoundsSaved").GetBoolean(),
                    "TrafficWidgetBoundsSaved=true", TimeSpan.FromSeconds(10));
                var restoredLeft = restored.GetProperty("TrafficWidgetLeft").GetDouble();
                var restoredTop = restored.GetProperty("TrafficWidgetTop").GetDouble();
                Assert(Math.Abs(restoredLeft - savedLeft) <= 2.0 && Math.Abs(restoredTop - savedTop) <= 2.0,
                    $"The restored widget should keep its saved position (saved {savedLeft},{savedTop}, restored {restoredLeft},{restoredTop}).");
                Assert(Math.Abs(restoredLeft - initialWidgetLeft) >= 20 || Math.Abs(restoredTop - initialWidgetTop) >= 20,
                    $"The restored widget should keep the dragged position, not its initial one (initial {initialWidgetLeft},{initialWidgetTop}, restored {restoredLeft},{restoredTop}).");

                // The accent tint picked on the previous launch must be selected
                // in Settings, which can only happen if it was read back from disk.
                Click(WaitForElement(automation3, ResolveMain, "Settings",
                    TimeSpan.FromSeconds(10), ControlType.Button));
                WaitForElement(automation3, ResolveMain, "Rose",
                    TimeSpan.FromSeconds(20), ControlType.RadioButton);
                WaitForSelected(automation3, ResolveMain, "Rose", TimeSpan.FromSeconds(10));
                Console.WriteLine("Restored: accent tint Rose");

                // Switch the interface language from the Settings picker and prove
                // the UI translates immediately while the choice reaches disk.
                SelectLanguage(automation3, third.ProcessId, ResolveMain, profile);
                WaitForElement(automation3, ResolveMain, SpanishCloseApplicationName,
                    TimeSpan.FromSeconds(10), ControlType.Button);
                WaitForElement(automation3, ResolveMain, SpanishSettingsButtonName,
                    TimeSpan.FromSeconds(10), ControlType.Button);
                WaitForElement(automation3, ResolveMain, SpanishSettingsTitle,
                    TimeSpan.FromSeconds(10), ControlType.Text);
                Console.WriteLine("Changed: interface language to Español");

                Click(WaitForElement(automation3, ResolveMain, SpanishCloseApplicationName,
                    TimeSpan.FromSeconds(10), ControlType.Button));
                WaitForExit(third, TimeSpan.FromSeconds(20));
            }
            finally
            {
                if (!third.HasExited)
                    third.Kill();
            }
        }

        var afterThirdExit = ReadSettings(profile);
        Assert(afterThirdExit.GetProperty("TrafficWidgetCompactMode").GetBoolean(),
            "settings.json should store TrafficWidgetCompactMode=true when compact mode was enabled");
        Assert(afterThirdExit.GetProperty("MainWindowMaximized").GetBoolean(),
            "settings.json should store MainWindowMaximized=true when the app closes filled");
        Assert(Math.Abs(afterThirdExit.GetProperty("MainWindowLeft").GetDouble() - savedMainLeft) <= 2 &&
               Math.Abs(afterThirdExit.GetProperty("MainWindowTop").GetDouble() - savedMainTop) <= 2 &&
               Math.Abs(afterThirdExit.GetProperty("MainWindowWidth").GetDouble() - savedMainWidth) <= 2 &&
               Math.Abs(afterThirdExit.GetProperty("MainWindowHeight").GetDouble() - savedMainHeight) <= 2,
            "Maximizing should keep the saved normal bounds available for restoring");

        // Relaunch once more: the Spanish UI and Language=es must come back from
        // disk, while the accent tint picked earlier remains selected.
        using (var fourth = Launch(exePath, profile))
        using (var automation4 = new UIA3Automation())
        {
            try
            {
                var mainHandle = WaitForMainWindowHandle(automation4, fourth,
                    TimeSpan.FromMilliseconds(StartupTimeoutMs), SpanishCloseApplicationName);
                Console.WriteLine("Opened: " + ReadWindowTitle(mainHandle));
                WaitForWorkAreaFilled(mainHandle, TimeSpan.FromSeconds(10));
                AutomationElement? ResolveMain() => WindowByHandle(automation4, mainHandle);
                WaitForElement(automation4, ResolveMain, SpanishRestoreWindowName,
                    TimeSpan.FromSeconds(15), ControlType.Button);
                Console.WriteLine("Restored: main window maximized filling the work area");

                Click(WaitForElement(automation4, ResolveMain, SpanishRestoreWindowName,
                    TimeSpan.FromSeconds(10), ControlType.Button));
                WaitForRestoredWindowBounds(mainHandle,
                    savedMainLeft, savedMainTop, savedMainWidth, savedMainHeight,
                    TimeSpan.FromSeconds(10));
                Console.WriteLine("Restored: main window normal bounds after unmaximizing");

                WaitForElement(automation4, ResolveMain, SpanishCloseApplicationName,
                    TimeSpan.FromSeconds(15), ControlType.Button);
                Click(WaitForElement(automation4, ResolveMain, SpanishSettingsButtonName,
                    TimeSpan.FromSeconds(10), ControlType.Button));
                WaitForElement(automation4, ResolveMain, SpanishSettingsTitle,
                    TimeSpan.FromSeconds(20), ControlType.Text);
                WaitForElement(automation4, ResolveMain, SpanishLanguageLabel,
                    TimeSpan.FromSeconds(10), ControlType.Text);
                WaitForComboBoxSelection(automation4, ResolveMain, SpanishLanguageLabel,
                    SpanishNativeName, TimeSpan.FromSeconds(10));
                WaitForSelected(automation4, ResolveMain, SpanishRoseName, TimeSpan.FromSeconds(10));
                Assert(ReadSettings(profile).GetProperty("Language").GetString() == "es",
                    "settings.json should still report Language=es after the relaunch");
                Console.WriteLine("Restored: interface language Español");

                // The floating widget must come up with Spanish labels too.
                Click(WaitForElement(automation4, ResolveMain, SpanishToggleWidgetName,
                    TimeSpan.FromSeconds(10), ControlType.Button));
                WaitForVisibleWindowCount(fourth.ProcessId, MainTitle, exact: true, expected: 2,
                    TimeSpan.FromSeconds(15));
                WaitForElementInProcessWindows(automation4, fourth.ProcessId, SpanishCloseWidgetName,
                    TimeSpan.FromSeconds(15), ControlType.Button);
                WaitForElementInProcessWindows(automation4, fourth.ProcessId, SpanishMoreOptionsName,
                    TimeSpan.FromSeconds(10), ControlType.Button);
                WaitForElementInProcessWindows(automation4, fourth.ProcessId, SpanishDownloadLabel,
                    TimeSpan.FromSeconds(10), ControlType.Text);
                var spanishPin = WaitForElementInProcessWindows(automation4, fourth.ProcessId, SpanishPinWidgetName,
                    TimeSpan.FromSeconds(10), ControlType.Button);
                WaitForToggleState(spanishPin, false, "Widget pin 'Siempre encima'",
                    TimeSpan.FromSeconds(10));
                Assert(ReadSettings(profile).GetProperty("TrafficWidgetAlwaysOnTop").GetBoolean() == false,
                    "settings.json should still report TrafficWidgetAlwaysOnTop=false after the relaunch");
                Console.WriteLine("Restored: floating traffic widget in Spanish with always-on-top off");

                // Compact mode enabled on the previous launch must be checked in the
                // widget menu again, which only happens when it was read from disk.
                Assert(ReadSettings(profile).GetProperty("TrafficWidgetCompactMode").GetBoolean(),
                    "settings.json should still report TrafficWidgetCompactMode=true after the relaunch");
                var spanishWidgetHandle = WaitForWidgetWindowHandle(automation4, fourth.ProcessId,
                    mainHandle, TimeSpan.FromSeconds(10), SpanishCloseWidgetName);
                AutomationElement? ResolveWidget() => WindowByHandle(automation4, spanishWidgetHandle);
                OpenWidgetMenu(automation4, spanishWidgetHandle, SpanishMoreOptionsName);
                var spanishViewMenu = WaitForElementInProcessWindows(automation4, fourth.ProcessId,
                    SpanishWidgetViewMenuName, TimeSpan.FromSeconds(10), ControlType.MenuItem);
                Expand(spanishViewMenu);
                var spanishCompact = WaitForElementInProcessWindows(automation4, fourth.ProcessId,
                    SpanishCompactModeName, TimeSpan.FromSeconds(10), ControlType.MenuItem);
                WaitForToggleState(spanishCompact, true, "Widget compact mode 'Modo compacto'",
                    TimeSpan.FromSeconds(10));
                var spanishGraph = WaitForElementInProcessWindows(automation4, fourth.ProcessId,
                    SpanishWidgetGraphMenuItemName, TimeSpan.FromSeconds(10), ControlType.MenuItem);
                WaitForToggleState(spanishGraph, false, "Widget graph 'Mostrar gráfico en vivo'",
                    TimeSpan.FromSeconds(10));
                WaitForEnabledState(spanishGraph, false, "Widget graph menu item in compact mode",
                    TimeSpan.FromSeconds(5));
                var spanishSession = WaitForElementInProcessWindows(automation4, fourth.ProcessId,
                    SpanishWidgetSessionMenuItemName, TimeSpan.FromSeconds(10), ControlType.MenuItem);
                WaitForToggleState(spanishSession, true, "Widget session 'Mostrar totales de sesión'",
                    TimeSpan.FromSeconds(10));
                WaitForEnabledState(spanishSession, false, "Widget session menu item in compact mode",
                    TimeSpan.FromSeconds(5));
                Console.WriteLine("Restored: floating traffic widget compact mode on");
                Console.WriteLine("Disabled: widget graph and session menu entries in compact mode");
                var spanishMore = WaitForElement(automation4, ResolveWidget, SpanishMoreOptionsName,
                    TimeSpan.FromSeconds(10), ControlType.Button);
                spanishMore.Click();
                WaitForElementGoneInProcessWindows(automation4, fourth.ProcessId,
                    SpanishCompactModeName, ControlType.MenuItem, TimeSpan.FromSeconds(5));

                WaitForSettings(profile,
                    root => root.GetProperty("TrafficWidgetVisible").GetBoolean(),
                    "TrafficWidgetVisible=true in the final launch", TimeSpan.FromSeconds(10));

                Click(WaitForElementInProcessWindows(automation4, fourth.ProcessId, SpanishCloseWidgetName,
                    TimeSpan.FromSeconds(10), ControlType.Button));
                WaitForSettings(profile,
                    root => root.GetProperty("TrafficWidgetVisible").GetBoolean() == false,
                    "TrafficWidgetVisible=false after closing the Spanish widget", TimeSpan.FromSeconds(10));
                WaitForVisibleWindowCount(fourth.ProcessId, MainTitle, exact: true, expected: 1,
                    TimeSpan.FromSeconds(15));

                // The tray menu action row must be translated as well.
                OpenAndCloseTrayMenu(automation4, fourth, profile,
                    SpanishTrayMenuTitle, SpanishHideCyberWallName, SpanishCloseName);
                Console.WriteLine("Restored: tray menu in Spanish");

                // The About dialog is a modal surface and must translate too.
                OpenAndCloseAbout(automation4, fourth, ResolveMain,
                    SpanishMoreOptionsName, SpanishAboutMenuItemName,
                    SpanishAboutWindowTitle, SpanishCloseName, SpanishAboutUpdatesLabel,
                    SpanishHelpName);
                Console.WriteLine("Restored: About dialog in Spanish");

                Click(WaitForElement(automation4, ResolveMain, SpanishCloseApplicationName,
                    TimeSpan.FromSeconds(10), ControlType.Button));
                WaitForExit(fourth, TimeSpan.FromSeconds(20));
            }
            finally
            {
                if (!fourth.HasExited)
                    fourth.Kill();
            }
        }

        Assert(ReadSettings(profile).GetProperty("TrafficWidgetVisible").GetBoolean() == false,
            "settings.json should keep TrafficWidgetVisible=false after closing the restored widget");
        Assert(ReadSettings(profile).GetProperty("AccentTint").GetString() == "rose",
            "settings.json should keep AccentTint=rose after the final launch");
        Assert(ReadSettings(profile).GetProperty("Language").GetString() == "es",
            "settings.json should keep Language=es after the final launch");
        Assert(ReadSettings(profile).GetProperty("TrafficWidgetAlwaysOnTop").GetBoolean() == false,
            "settings.json should keep TrafficWidgetAlwaysOnTop=false after the final launch");
        Assert(ReadSettings(profile).GetProperty("TrafficWidgetCompactMode").GetBoolean(),
            "settings.json should keep TrafficWidgetCompactMode=true after the final launch");
        Assert(ReadSettings(profile).GetProperty("TrafficWidgetShowGraph").GetBoolean() == false,
            "settings.json should keep TrafficWidgetShowGraph=false after the final launch");
        Assert(ReadSettings(profile).GetProperty("TrafficWidgetShowSession").GetBoolean(),
            "settings.json should keep TrafficWidgetShowSession=true after the final launch");

        CheckHelpMatrix(exePath, profile);
    }

    private static Application Launch(string exePath, string profile)
    {
        var startInfo = new ProcessStartInfo(exePath)
        {
            UseShellExecute = false,
            WorkingDirectory = Path.GetDirectoryName(exePath)!,
        };
        startInfo.Environment[UserDataVariable] = profile;
        startInfo.Environment[CommandFileVariable] = CommandFile(profile);
        return Application.Launch(startInfo);
    }

    private static string CommandFile(string profile) => Path.Combine(profile, "e2e-command.txt");

    private static void OpenTrafficWidget(UIA3Automation automation, Application app,
        Func<AutomationElement?> resolveMain, string profile)
    {
        // Open the widget from the title-bar button; it carries the same "CyberWall"
        // title as the main window, so the second visible top-level window proves it
        // appeared and the close button proves its own UI is live.
        Click(WaitForElement(automation, resolveMain, ToggleWidgetName,
            TimeSpan.FromSeconds(10), ControlType.Button));
        WaitForVisibleWindowCount(app.ProcessId, MainTitle, exact: true, expected: 2,
            TimeSpan.FromSeconds(15));
        WaitForElementInProcessWindows(automation, app.ProcessId, CloseWidgetName,
            TimeSpan.FromSeconds(15), ControlType.Button);
        Console.WriteLine("Opened: floating traffic widget");
        WaitForSettings(profile,
            root => root.GetProperty("TrafficWidgetVisible").GetBoolean(),
            "TrafficWidgetVisible=true", TimeSpan.FromSeconds(10));
    }

    private static void OpenWidgetMenu(UIA3Automation automation, IntPtr widgetHandle,
        string moreOptionsName)
    {
        SetForegroundWindow(widgetHandle);
        Thread.Sleep(250);
        AutomationElement? ResolveWidget() => WindowByHandle(automation, widgetHandle);
        WaitForElement(automation, ResolveWidget, moreOptionsName,
            TimeSpan.FromSeconds(10), ControlType.Button).Click();
    }

    /// <summary>Opens the widget menu and picks one entry of the view submenu.</summary>
    private static void SelectWidgetView(UIA3Automation automation, int processId,
        string viewMenuName, string itemName)
    {
        var viewMenu = WaitForElementInProcessWindows(automation, processId,
            viewMenuName, TimeSpan.FromSeconds(10), ControlType.MenuItem);
        Expand(viewMenu);
        var item = WaitForElementInProcessWindows(automation, processId,
            itemName, TimeSpan.FromSeconds(10), ControlType.MenuItem);
        Click(item);
    }

    /// <summary>Opens a submenu through its ExpandCollapse pattern.</summary>
    private static void Expand(AutomationElement element)
    {
        if (element.Patterns.ExpandCollapse.PatternOrDefault is not { } expand)
            throw new InvalidOperationException("The menu entry does not support ExpandCollapse.");
        expand.Expand();
    }

    private static void ToggleWidgetViewByDoubleClick(string profile, IntPtr widgetHandle, bool compact, bool mini)
    {
        for (var attempt = 1; attempt <= 3; attempt++)
        {
            DoubleClickWidgetBody(widgetHandle);
            try
            {
                WaitForSettings(profile,
                    root => root.GetProperty("TrafficWidgetCompactMode").GetBoolean() == compact &&
                            root.GetProperty("TrafficWidgetMiniMode").GetBoolean() == mini,
                    $"TrafficWidgetCompactMode={compact.ToString().ToLowerInvariant()}, TrafficWidgetMiniMode={mini.ToString().ToLowerInvariant()} after double-click",
                    TimeSpan.FromSeconds(3));
                return;
            }
            catch (TimeoutException) when (attempt < 3)
            {
                // The widget ignores toggles inside a 250 ms guard, and a busy
                // runner can swallow a synthetic double-click. Let it settle.
                Console.WriteLine("Retrying: widget double-click view cycle");
                Thread.Sleep(400);
            }
        }
        throw new TimeoutException(
            $"Widget double-click did not reach compact={compact}, mini={mini}.");
    }

    private static void DoubleClickWidgetBody(IntPtr widgetHandle)
    {
        SetForegroundWindow(widgetHandle);
        Thread.Sleep(250);
        Assert(GetWindowRect(widgetHandle, out var rect), "Could not read the floating widget bounds.");
        var dpi = GetDpiForWindow(widgetHandle);
        var scale = dpi <= 0 ? 1.0 : dpi / 96.0;
        var x = rect.Left + (int)Math.Round(80 * scale);
        var y = rect.Top + (int)Math.Round(18 * scale);
        SetCursorPos(x, y);
        Thread.Sleep(120);
        mouse_event(MouseEventLeftDown, 0, 0, 0, UIntPtr.Zero);
        mouse_event(MouseEventLeftUp, 0, 0, 0, UIntPtr.Zero);
        Thread.Sleep(80);
        mouse_event(MouseEventLeftDown, 0, 0, 0, UIntPtr.Zero);
        mouse_event(MouseEventLeftUp, 0, 0, 0, UIntPtr.Zero);
    }

    private static void WaitForWorkAreaFilled(IntPtr mainHandle, TimeSpan timeout)
    {
        var monitor = MonitorFromWindow(mainHandle, 2 /* MONITOR_DEFAULTTONEAREST */);
        var info = new MonitorInfo { Size = (uint)Marshal.SizeOf<MonitorInfo>() };
        Assert(monitor != IntPtr.Zero && GetMonitorInfo(monitor, ref info),
            "Could not read the monitor work area.");
        var work = info.Work;
        var deadline = DateTime.UtcNow + timeout;
        WindowRect actual = default;
        while (DateTime.UtcNow < deadline)
        {
            if (GetWindowRect(mainHandle, out actual) &&
                Math.Abs(actual.Left - work.Left) <= 4 &&
                Math.Abs(actual.Top - work.Top) <= 4 &&
                Math.Abs(actual.Right - work.Right) <= 4 &&
                Math.Abs(actual.Bottom - work.Bottom) <= 4)
            {
                Console.WriteLine(
                    $"Filled: main window covers work area {work.Left},{work.Top} {work.Right - work.Left}x{work.Bottom - work.Top}");
                return;
            }
            Thread.Sleep(150);
        }
        throw new TimeoutException(
            "The main window should fill the monitor work area "
            + $"(work {work.Left},{work.Top} {work.Right - work.Left}x{work.Bottom - work.Top}, "
            + $"got {actual.Left},{actual.Top} {actual.Right - actual.Left}x{actual.Bottom - actual.Top}).");
    }

    private static void WaitForToggleState(AutomationElement element, bool expectedOn,
        string description, TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;
        bool? last = null;
        while (DateTime.UtcNow < deadline)
        {
            try
            {
                if (element.Patterns.Toggle.PatternOrDefault is { } toggle)
                    last = toggle.ToggleState.Value == ToggleState.On;
                else if (element.Patterns.SelectionItem.PatternOrDefault is { } item)
                    last = item.IsSelected.Value;
                if (last is { } state && state == expectedOn)
                    return;
            }
            catch (COMException)
            {
                // Re-query on the next pass while the control settles.
            }
            Thread.Sleep(200);
        }
        throw new TimeoutException(
            $"{description} should be {(expectedOn ? "on" : "off")} but was {(last is null ? "unknown" : last.Value ? "on" : "off")}.");
    }

    private static void WaitForEnabledState(AutomationElement element, bool expectedEnabled,
        string description, TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;
        bool? last = null;
        while (DateTime.UtcNow < deadline)
        {
            try
            {
                last = element.IsEnabled;
                if (last == expectedEnabled)
                    return;
            }
            catch (COMException)
            {
                // Re-query on the next pass while the menu settles.
            }
            Thread.Sleep(200);
        }
        throw new TimeoutException(
            $"{description} should be {(expectedEnabled ? "enabled" : "disabled")} but was {(last is null ? "unknown" : last.Value ? "enabled" : "disabled")}.");
    }

    private static void MoveAndResizeMainWindow(IntPtr mainHandle)
    {
        Assert(GetWindowRect(mainHandle, out var before),
            "Could not read the main window bounds.");
        var targetWidth = Math.Max(820, (before.Right - before.Left) - 120);
        var targetHeight = Math.Max(560, (before.Bottom - before.Top) - 80);
        var targetLeft = before.Left + 40;
        var targetTop = before.Top + 30;
        Assert(SetWindowPos(mainHandle, IntPtr.Zero, targetLeft, targetTop, targetWidth, targetHeight,
                SwpNoZOrder | SwpNoActivate),
            "Could not move or resize the main window.");

        var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(5);
        WindowRect after = default;
        while (DateTime.UtcNow < deadline)
        {
            if (GetWindowRect(mainHandle, out after) &&
                Math.Abs(after.Left - targetLeft) <= 2 &&
                Math.Abs(after.Top - targetTop) <= 2 &&
                Math.Abs((after.Right - after.Left) - targetWidth) <= 2 &&
                Math.Abs((after.Bottom - after.Top) - targetHeight) <= 2)
            {
                Console.WriteLine(
                    $"Moved: main window to {targetLeft},{targetTop} {targetWidth}x{targetHeight}");
                return;
            }
            Thread.Sleep(100);
        }
        throw new InvalidOperationException(
            "The main window did not reach the target bounds "
            + $"(expected {targetLeft},{targetTop} {targetWidth}x{targetHeight}, "
            + $"got {after.Left},{after.Top} {after.Right - after.Left}x{after.Bottom - after.Top}).");
    }

    private static void WaitForRestoredWindowBounds(IntPtr mainHandle, double left, double top,
        double width, double height, TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;
        var actual = "<none>";
        while (DateTime.UtcNow < deadline)
        {
            if (GetWindowRect(mainHandle, out var rect))
            {
                var dpi = GetDpiForWindow(mainHandle);
                var scale = dpi > 0 ? dpi / 96.0 : 1.0;
                var actualLeft = rect.Left / scale;
                var actualTop = rect.Top / scale;
                var actualWidth = (rect.Right - rect.Left) / scale;
                var actualHeight = (rect.Bottom - rect.Top) / scale;
                actual = $"{actualLeft:0.##},{actualTop:0.##} {actualWidth:0.##}x{actualHeight:0.##}";
                if (Math.Abs(actualLeft - left) <= 6 &&
                    Math.Abs(actualTop - top) <= 6 &&
                    Math.Abs(actualWidth - width) <= 6 &&
                    Math.Abs(actualHeight - height) <= 6)
                    return;
            }
            Thread.Sleep(150);
        }
        throw new TimeoutException(
            "The main window should restore its saved bounds "
            + $"(saved {left},{top} {width}x{height}, actual {actual}).");
    }

    private static void DragTrafficWidget(UIA3Automation automation, int processId, IntPtr mainHandle)
    {
        var widgetHandle = WaitForWidgetWindowHandle(automation, processId, mainHandle,
            TimeSpan.FromSeconds(10));
        Assert(GetWindowRect(widgetHandle, out var before),
            "Could not read the floating widget window bounds.");
        var startX = before.Left + 40;
        var startY = before.Top + 28;
        SetForegroundWindow(widgetHandle);
        Thread.Sleep(250);
        Assert(SetCursorPos(startX, startY),
            "Could not move the cursor over the floating traffic widget.");
        mouse_event(MouseEventLeftDown, 0, 0, 0, UIntPtr.Zero);
        Thread.Sleep(150);

        const int steps = 10;
        for (var step = 1; step <= steps; step++)
        {
            Assert(SetCursorPos(
                    startX + WidgetDragHorizontal * step / steps,
                    startY + WidgetDragVertical * step / steps),
                "Could not move the cursor while dragging the floating traffic widget.");
            Thread.Sleep(25);
        }
        mouse_event(MouseEventLeftUp, 0, 0, 0, UIntPtr.Zero);

        var expectedLeft = before.Left + WidgetDragHorizontal;
        var expectedTop = before.Top + WidgetDragVertical;
        var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(10);
        WindowRect after = default;
        while (DateTime.UtcNow < deadline)
        {
            if (GetWindowRect(widgetHandle, out after) &&
                Math.Abs(after.Left - expectedLeft) <= 12 &&
                Math.Abs(after.Top - expectedTop) <= 12)
            {
                Console.WriteLine(
                    $"Moved: floating traffic widget from {before.Left},{before.Top} to {after.Left},{after.Top}");
                return;
            }
            Thread.Sleep(100);
        }
        throw new InvalidOperationException(
            $"The floating widget did not follow the drag (expected {expectedLeft},{expectedTop}, got {after.Left},{after.Top}).");
    }

    private static IntPtr WaitForWidgetWindowHandle(UIA3Automation automation, int processId,
        IntPtr mainHandle, TimeSpan timeout, string closeButtonName = CloseWidgetName)
    {
        var deadline = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < deadline)
        {
            foreach (var handle in VisibleWindowHandles(processId, MainTitle, exact: true))
            {
                if (handle == mainHandle)
                    continue;
                try
                {
                    var root = automation.FromHandle(handle);
                    if (root is null)
                        continue;
                    foreach (var match in root.FindAllDescendants(cf => cf.ByName(closeButtonName)))
                    {
                        if (match.ControlType == ControlType.Button)
                            return handle;
                    }
                }
                catch (Exception)
                {
                    // The window may still be settling.
                }
            }
            Thread.Sleep(200);
        }
        throw new TimeoutException("The floating widget window did not appear.");
    }

    private static void WaitForComboBoxSelection(UIA3Automation automation,
        Func<AutomationElement?> resolveMain, string comboName, string expectedItem, TimeSpan timeout)
    {
        var combo = WaitForElement(automation, resolveMain, comboName,
            TimeSpan.FromSeconds(10), ControlType.ComboBox);
        var box = combo.AsComboBox();
        var deadline = DateTime.UtcNow + timeout;
        string? selected = null;
        while (DateTime.UtcNow < deadline)
        {
            try
            {
                selected = box.SelectedItem?.Name;
                if (string.Equals(selected, expectedItem, StringComparison.Ordinal))
                    return;
            }
            catch (COMException)
            {
                // Re-query on the next pass while the picker settles.
            }
            Thread.Sleep(200);
        }
        throw new TimeoutException(
            $"ComboBox '{comboName}' should select '{expectedItem}' but selects '{selected ?? "<none>"}'.");
    }

    private static void SelectLanguage(UIA3Automation automation, int processId,
        Func<AutomationElement?> resolveMain, string profile)
    {
        for (var attempt = 1; attempt <= 3; attempt++)
        {
            var combo = WaitForElement(automation, resolveMain, "Interface language",
                TimeSpan.FromSeconds(10), ControlType.ComboBox);
            if (combo.Patterns.ExpandCollapse.PatternOrDefault is not { } expand)
                throw new InvalidOperationException("The language picker does not support ExpandCollapse.");
            try { expand.Collapse(); } catch { }
            Thread.Sleep(150);
            expand.Expand();
            Thread.Sleep(250);

            var item = WaitForVisibleListItem(automation, processId, SpanishNativeName,
                TimeSpan.FromSeconds(5));
            if (item.Patterns.SelectionItem.PatternOrDefault is { } selection)
                selection.Select();
            else
                item.Click();

            try
            {
                WaitForSettings(profile,
                    root => root.GetProperty("Language").GetString() == "es",
                    "Language=es", TimeSpan.FromSeconds(3));
                return;
            }
            catch (TimeoutException) when (attempt < 3)
            {
                Console.WriteLine("Retrying: interface language picker selection");
            }
        }
        throw new TimeoutException("Language did not switch to Español.");
    }

    private static AutomationElement WaitForVisibleListItem(UIA3Automation automation,
        int processId, string name, TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < deadline)
        {
            foreach (var window in automation.GetDesktop().FindAllChildren())
            {
                try
                {
                    var handle = window.Properties.NativeWindowHandle.ValueOrDefault;
                    _ = GetWindowThreadProcessId(handle, out var owner);
                    if (owner != (uint)processId)
                        continue;
                    if (handle != IntPtr.Zero && !IsWindowVisible(handle))
                        continue;
                    foreach (var match in window.FindAllDescendants(cf => cf.ByName(name)))
                    {
                        try
                        {
                            if (match.ControlType != ControlType.ListItem || match.IsOffscreen)
                                continue;
                            var bounds = match.BoundingRectangle;
                            if (bounds.Width <= 0 || bounds.Height <= 0)
                                continue;
                            return match;
                        }
                        catch (COMException)
                        {
                            // A stale element can be rebuilt on the next pass.
                        }
                    }
                }
                catch (Exception)
                {
                    // A window that closed mid-enumeration is simply skipped.
                }
            }
            Thread.Sleep(200);
        }
        throw new TimeoutException($"No visible ListItem named '{name}' appeared in the process.");
    }

    private static void OpenAndCloseTrafficWidget(UIA3Automation automation, Application app,
        Func<AutomationElement?> resolveMain, string profile)
    {
        OpenTrafficWidget(automation, app, resolveMain, profile);

        Click(WaitForElementInProcessWindows(automation, app.ProcessId, CloseWidgetName,
            TimeSpan.FromSeconds(10), ControlType.Button));
        WaitForSettings(profile,
            root => root.GetProperty("TrafficWidgetVisible").GetBoolean() == false,
            "TrafficWidgetVisible=false", TimeSpan.FromSeconds(10));
        WaitForVisibleWindowCount(app.ProcessId, MainTitle, exact: true, expected: 1,
            TimeSpan.FromSeconds(15));
        Console.WriteLine("Closed: floating traffic widget");
    }

    private static void OpenAndCloseAbout(UIA3Automation automation, Application app,
        Func<AutomationElement?> resolveMain,
        string moreOptionsName = "More options",
        string aboutItemName = "About CyberWall...",
        string windowTitle = "About",
        string closeLabel = "Close",
        string? expectedTextLabel = null,
        string helpItemName = "Help")
    {
        // Open About from the title-bar More menu, the same path a user takes:
        // More > Help submenu > About CyberWall...
        //
        // A ContextMenu is dismissed when the foreground leaves it, so the
        // Automation click that toggles More can leave the popup closed (the
        // first pass opens and closes it in the same call). Each attempt opens
        // More again only while the menu is not up, so a retry never closes a
        // menu that a previous attempt left open.
        var aboutItem = TryOpenHelpMenuItem(automation, app, resolveMain,
            moreOptionsName, helpItemName, aboutItemName)
            ?? throw new TimeoutException(
                $"The More > {helpItemName} > {aboutItemName} path did not open the About entry.");
        ClickModal(aboutItem);

        var about = WaitForWindow(automation, app, TimeSpan.FromSeconds(20), windowTitle);
        Console.WriteLine("Opened: " + about.Title);
        AutomationElement? ResolveAbout() =>
            WindowByTitle(automation, app.ProcessId, windowTitle);
        WaitForElement(automation, ResolveAbout, closeLabel,
            TimeSpan.FromSeconds(15), ControlType.Button);
        if (expectedTextLabel is not null)
            WaitForElement(automation, ResolveAbout, expectedTextLabel,
                TimeSpan.FromSeconds(10), ControlType.Text);
        Click(WaitForElement(automation, ResolveAbout, closeLabel,
            TimeSpan.FromSeconds(10), ControlType.Button));
        WaitForWindowGone(app.ProcessId, windowTitle, TimeSpan.FromSeconds(15));
    }

    /// <summary>
    /// Opens More > Help and returns the requested row, or null after the last
    /// attempt. More is only reopened while its popup is absent, so a retry
    /// cannot toggle an open menu closed.
    /// </summary>
    private static AutomationElement? TryOpenHelpMenuItem(UIA3Automation automation, Application app,
        Func<AutomationElement?> resolveMain, string moreOptionsName,
        string helpItemName, string aboutItemName, int attempts = 4)
    {
        const string moreMenuTitle = "More options";
        for (var attempt = 1; attempt <= attempts; attempt++)
        {
            var menuIsUp = MenuWindowIsOpen(app.ProcessId, moreMenuTitle)
                || FindMenuItemInProcessWindows(automation, app.ProcessId, helpItemName) is not null;
            if (!menuIsUp)
            {
                var moreButton = WaitForElement(automation, resolveMain, moreOptionsName,
                    TimeSpan.FromSeconds(10), ControlType.Button);
                Click(moreButton);
                Thread.Sleep(400);
            }

            if (FindMenuItemInProcessWindows(automation, app.ProcessId, helpItemName) is { } helpItem)
            {
                if (helpItem.Patterns.ExpandCollapse.PatternOrDefault is { } expand)
                    expand.Expand();
                else
                    Click(helpItem);
                Thread.Sleep(300);
            }

            for (var poll = 0; poll < 10; poll++)
            {
                if (FindMenuItemInProcessWindows(automation, app.ProcessId, aboutItemName) is { } item)
                    return item;
                Thread.Sleep(200);
            }

            // The popup closed on its own: let it settle and retry from scratch.
            Console.WriteLine($"Retrying: More > {helpItemName} (attempt {attempt} of {attempts})");
            Thread.Sleep(300);
        }
        return null;
    }

    /// <summary>Finds a menu item by name without waiting; null means it is not up.</summary>
    private static AutomationElement? FindMenuItemInProcessWindows(UIA3Automation automation,
        int processId, string name)
    {
        foreach (var window in automation.GetDesktop().FindAllChildren())
        {
            try
            {
                var handle = window.Properties.NativeWindowHandle.ValueOrDefault;
                _ = GetWindowThreadProcessId(handle, out var owner);
                if (owner != (uint)processId)
                    continue;
                if (handle != IntPtr.Zero && !IsWindowVisible(handle))
                    continue;
                foreach (var match in window.FindAllDescendants(cf => cf.ByName(name)))
                {
                    try
                    {
                        if (match.ControlType == ControlType.MenuItem)
                            return match;
                    }
                    catch (COMException)
                    {
                        // A stale element is rebuilt on the next pass.
                    }
                }
            }
            catch (Exception)
            {
                // A window that closed mid-enumeration is simply skipped.
            }
        }
        return null;
    }

    private static bool MenuWindowIsOpen(int processId, string title)
        => FindWindowHandle(processId, title, exact: false) != IntPtr.Zero;

    private static void OpenAndCloseTrayMenu(UIA3Automation automation, Application app, string profile,
        string menuTitle = TrayMenuTitle, string actionLabel = "Hide CyberWall", string closeLabel = "Close")
    {
        // The shell notification icon is not reliable to click on an automated
        // desktop, so the test asks the debug hook to open the same tray menu the
        // icon's right-click opens at the current cursor position.
        SetCursorToScreenCenter();
        SendTestCommand(CommandFile(profile), "open-tray-menu");

        var menu = WaitForWindow(automation, app, TimeSpan.FromSeconds(20), menuTitle);
        Console.WriteLine("Opened: " + menu.Title);
        AutomationElement? ResolveMenu() =>
            WindowByTitle(automation, app.ProcessId, menuTitle);
        // With the main window visible the tray row offers Hide CyberWall; it
        // flips to Show CyberWall when the window is hidden.
        WaitForElement(automation, ResolveMenu, actionLabel,
            TimeSpan.FromSeconds(10), ControlType.Text);
        Click(WaitForElement(automation, ResolveMenu, closeLabel,
            TimeSpan.FromSeconds(10), ControlType.Button));
        WaitForWindowGone(app.ProcessId, menuTitle, TimeSpan.FromSeconds(15));
    }

    private readonly record struct ElementBounds(
        string Name, double Left, double Top, double Right, double Bottom, bool Offscreen);

    private static void CheckHelpMatrix(string exePath, string profile)
    {
        foreach (var language in Languages.All)
        {
            foreach (var theme in Enum.GetValues<AppTheme>())
            {
                RunHelpCombo(exePath, profile, language, theme);
                Console.WriteLine($"Help menus {language.Code}/{theme}: More and tray match");
            }
        }
    }

    private static void RunHelpCombo(string exePath, string profile, Lang language, AppTheme theme)
    {
        UpdateSettingsForHelpCombo(profile, language.Code, (int)theme);
        using var app = Launch(exePath, profile);
        using var automation = new UIA3Automation();
        try
        {
            var closeLabel = RequiredString("CloseApp", language);
            var mainHandle = WaitForMainWindowHandle(automation, app,
                TimeSpan.FromMilliseconds(StartupTimeoutMs), closeLabel);
            AutomationElement? ResolveMain() => WindowByHandle(automation, mainHandle);

            // Confirm the requested theme reached the UI before checking its Help surfaces.
            Click(WaitForElement(automation, ResolveMain, RequiredString("Settings", language),
                TimeSpan.FromSeconds(30), ControlType.Button));
            var themeLabel = theme switch
            {
                AppTheme.Gray => RequiredString("ThemeGray", language),
                AppTheme.Light => RequiredString("ThemeLight", language),
                _ => "CyberWall",
            };
            WaitForSelected(automation, ResolveMain, themeLabel, TimeSpan.FromSeconds(20));

            CheckMoreHelpMenu(automation, app, ResolveMain, mainHandle, language);
            CheckTrayHelpMenu(automation, app, profile, language);

            Click(WaitForElement(automation, ResolveMain, closeLabel,
                TimeSpan.FromSeconds(10), ControlType.Button));
            WaitForExit(app, TimeSpan.FromSeconds(20));
        }
        finally
        {
            if (!app.HasExited)
                app.Kill();
        }
    }

    private static void UpdateSettingsForHelpCombo(string directory, string languageCode, int theme)
    {
        var path = Path.Combine(directory, "settings.json");
        if (JsonNode.Parse(File.ReadAllText(path)) is not JsonObject settings)
            throw new InvalidOperationException("settings.json is not a JSON object.");
        settings["Language"] = languageCode;
        settings["Theme"] = theme;
        settings["OnboardingCompleted"] = true;
        settings["MinimizeToTrayOnClose"] = false;
        settings["StartMinimized"] = false;
        settings["MainWindowMaximized"] = false;
        settings["HasSeenTrayPinTip"] = true;
        settings["ShowAppRecommendations"] = false;
        settings["TrafficWidgetVisible"] = false;
        File.WriteAllText(path, settings.ToJsonString(WriteOptions));
    }

    private static string RequiredString(string key, Lang language) =>
        Strings.Get(key, language)
        ?? throw new InvalidOperationException($"Catalog '{language.Code}' is missing '{key}'.");

    private static void CheckMoreHelpMenu(UIA3Automation automation, Application app,
        Func<AutomationElement?> resolveMain, IntPtr mainHandle, Lang language)
    {
        var moreLabel = RequiredString("MoreOptions", language);
        var helpLabel = RequiredString("Help", language);
        var expected = HelpMoreKeys.Select(key => RequiredString(key, language)).ToArray();

        SetForegroundWindow(mainHandle);
        Thread.Sleep(200);
        var aboutItem = TryOpenHelpMenuItem(automation, app, resolveMain, moreLabel, helpLabel, expected[^1]);
        if (aboutItem is null)
            throw new TimeoutException(
                $"The More > {helpLabel} > {expected[^1]} path did not open for {language.Code}.");

        var items = WaitForNamedMenuItems(automation, app.ProcessId, expected, TimeSpan.FromSeconds(5));
        AssertSequence($"More Help ({language.Code})", expected, items);
        DismissMoreMenus(automation, app, resolveMain, moreLabel, helpLabel, expected[0]);
    }

    private static List<ElementBounds> WaitForNamedMenuItems(UIA3Automation automation, int processId,
        IReadOnlyList<string> expected, TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;
        List<ElementBounds> found = [];
        while (DateTime.UtcNow < deadline)
        {
            found = NamedMenuItems(automation, processId, expected);
            if (expected.All(name => found.Any(item => string.Equals(item.Name, name, StringComparison.Ordinal))))
                return found;
            Thread.Sleep(150);
        }
        return found;
    }

    private static List<ElementBounds> NamedMenuItems(UIA3Automation automation, int processId,
        IReadOnlyCollection<string> expected)
    {
        var wanted = new HashSet<string>(expected, StringComparer.Ordinal);
        var found = new List<ElementBounds>();
        foreach (var window in automation.GetDesktop().FindAllChildren())
        {
            try
            {
                var handle = window.Properties.NativeWindowHandle.ValueOrDefault;
                _ = GetWindowThreadProcessId(handle, out var owner);
                if (owner != (uint)processId)
                    continue;
                if (handle != IntPtr.Zero && !IsWindowVisible(handle))
                    continue;
                foreach (var match in window.FindAllDescendants(cf => cf.ByControlType(ControlType.MenuItem)))
                {
                    try
                    {
                        var name = match.Name;
                        if (!wanted.Contains(name) || match.IsOffscreen)
                            continue;
                        var bounds = match.BoundingRectangle;
                        if (bounds.Width <= 0 || bounds.Height <= 0)
                            continue;
                        found.Add(new ElementBounds(name, bounds.Left, bounds.Top,
                            bounds.Right, bounds.Bottom, false));
                    }
                    catch (COMException)
                    {
                        // A stale menu item is rebuilt on the next pass.
                    }
                }
            }
            catch (Exception)
            {
                // A window that closed mid-enumeration is simply skipped.
            }
        }
        // WPF exposes the same context-menu row through more than one UIA host;
        // collapse copies at the same position before checking the visible order.
        return found
            .GroupBy(item => (item.Name, Top: Math.Round(item.Top)))
            .Select(group => group.First())
            .OrderBy(item => item.Top)
            .ThenBy(item => item.Left)
            .ToList();
    }

    private static void DismissMoreMenus(UIA3Automation automation, Application app,
        Func<AutomationElement?> resolveMain, string moreLabel, string helpLabel, string firstItemLabel)
    {
        bool Open() =>
            FindMenuItemInProcessWindows(automation, app.ProcessId, helpLabel) is not null
            || FindMenuItemInProcessWindows(automation, app.ProcessId, firstItemLabel) is not null;

        for (var attempt = 0; attempt < 4 && Open(); attempt++)
        {
            Keyboard.Press(VirtualKeyShort.ESCAPE);
            Thread.Sleep(250);
        }
        if (Open())
        {
            var moreButton = WaitForElement(automation, resolveMain, moreLabel,
                TimeSpan.FromSeconds(10), ControlType.Button);
            Click(moreButton);
            Thread.Sleep(300);
        }
        Assert(!Open(), $"The More menu did not close after checking {firstItemLabel}.");
    }

    private static void CheckTrayHelpMenu(UIA3Automation automation, Application app, string profile, Lang language)
    {
        var menuTitle = RequiredString("WindowTrayMenu", language);
        var closeLabel = RequiredString("Close", language);
        var helpLabel = RequiredString("Help", language);
        var expected = HelpTrayKeys.Select(key => RequiredString(key, language)).ToArray();

        SetCursorToScreenCenter();
        SendTestCommand(CommandFile(profile), "open-tray-menu");
        var menu = WaitForWindow(automation, app, TimeSpan.FromSeconds(20), menuTitle);
        AutomationElement? ResolveMenu() => WindowByTitle(automation, app.ProcessId, menuTitle);
        var helpButton = WaitForElement(automation, ResolveMenu, helpLabel,
            TimeSpan.FromSeconds(10), ControlType.Button);
        Click(helpButton);

        var items = WaitForTrayHelpLabels(ResolveMenu, expected, TimeSpan.FromSeconds(5));
        AssertSequence($"tray Help ({language.Code})", expected, items);

        // Opening the flyout can grow the size-to-content tray window; read its
        // settled bounds before checking that every row stays inside.
        Thread.Sleep(250);
        var windowRect = (ResolveMenu() ?? menu).BoundingRectangle;
        foreach (var item in items)
        {
            Assert(!item.Offscreen && item.Left >= windowRect.Left - 1 && item.Right <= windowRect.Right + 1
                && item.Top >= windowRect.Top - 1 && item.Bottom <= windowRect.Bottom + 1,
                $"tray Help row '{item.Name}' ({item.Left},{item.Top})-({item.Right},{item.Bottom}) leaves its window ({windowRect.Left},{windowRect.Top})-({windowRect.Right},{windowRect.Bottom}) in {language.Code}.");
        }

        Click(WaitForElement(automation, ResolveMenu, closeLabel,
            TimeSpan.FromSeconds(10), ControlType.Button));
        WaitForWindowGone(app.ProcessId, menuTitle, TimeSpan.FromSeconds(15));
    }

    private static List<ElementBounds> WaitForTrayHelpLabels(Func<AutomationElement?> resolveMenu,
        IReadOnlyList<string> expected, TimeSpan timeout)
    {
        var wanted = new HashSet<string>(expected, StringComparer.Ordinal);
        var deadline = DateTime.UtcNow + timeout;
        var found = new List<ElementBounds>();
        while (DateTime.UtcNow < deadline)
        {
            found.Clear();
            var root = resolveMenu();
            if (root is not null)
            {
                foreach (var match in root.FindAllDescendants(cf => cf.ByControlType(ControlType.Text)))
                {
                    try
                    {
                        var name = match.Name;
                        if (!wanted.Contains(name) || match.IsOffscreen)
                            continue;
                        var bounds = match.BoundingRectangle;
                        if (bounds.Width <= 0 || bounds.Height <= 0)
                            continue;
                        found.Add(new ElementBounds(name, bounds.Left, bounds.Top,
                            bounds.Right, bounds.Bottom, false));
                    }
                    catch (COMException)
                    {
                        // A stale label is rebuilt on the next pass.
                    }
                }
            }
            if (expected.All(name => found.Any(item => string.Equals(item.Name, name, StringComparison.Ordinal))))
                break;
            Thread.Sleep(150);
        }
        return found
            .OrderBy(item => item.Top)
            .ThenBy(item => item.Left)
            .ToList();
    }

    private static void AssertSequence(string label, IReadOnlyList<string> expected, IReadOnlyList<ElementBounds> found)
    {
        var actual = found.Select(item => item.Name).ToArray();
        Assert(expected.SequenceEqual(actual, StringComparer.Ordinal),
            $"{label} row order differs: expected [{string.Join(" | ", expected)}], got [{string.Join(" | ", actual)}].");
    }

    private static void SetCursorToScreenCenter()
    {
        var width = GetSystemMetrics(0);  // SM_CXSCREEN
        var height = GetSystemMetrics(1); // SM_CYSCREEN
        if (width > 0 && height > 0)
            SetCursorPos(width / 2, height / 2);
    }

    private static void SendTestCommand(string commandFile, string command)
    {
        var temp = commandFile + ".tmp";
        File.WriteAllText(temp, command);
        File.Move(temp, commandFile, overwrite: true);
    }

    private static void WriteSeedSettings(string directory)
    {
        var settings = new Dictionary<string, object?>
        {
            ["Language"] = "en",
            ["Theme"] = 0,
            ["AccentTint"] = "cyan",
            ["FirewallEnabled"] = false,
            ["FirewallMode"] = "Ask",
            ["AutoCheckForUpdates"] = false,
            ["RunAtStartup"] = false,
            ["StartMinimized"] = false,
            ["MinimizeToTrayOnClose"] = false,
            ["PlaySoundOnPrompt"] = false,
            ["GlobalHotkey"] = "",
            ["WidgetHotkey"] = "",
            ["TrafficWidgetShowGraph"] = true,
            ["TrafficWidgetShowSession"] = false,
            ["PopupAutoBlockEnabled"] = false,
            ["ManualBlockDefaultApplied"] = true,
            ["ToastAppInfoEnabled"] = false,
            ["ToastInternetEventsEnabled"] = false,
            ["ToastProtectionEventsEnabled"] = false,
            ["ToastAutoBlockEnabled"] = false,
            ["HasSeenTrayPinTip"] = true,
            ["AutoBackupEnabled"] = false,
            ["ShowAppRecommendations"] = false,
            ["OnboardingCompleted"] = false,
            ["AllowedRulesExpanded"] = false,
            ["BlockedRulesExpanded"] = false,
        };
        File.WriteAllText(Path.Combine(directory, "settings.json"),
            JsonSerializer.Serialize(settings, WriteOptions));
    }

    private static JsonElement ReadSettings(string directory)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(directory, "settings.json")));
        return document.RootElement.Clone();
    }

    private static JsonElement WaitForSettings(string directory, Func<JsonElement, bool> predicate,
        string description, TimeSpan timeout)
    {
        var path = Path.Combine(directory, "settings.json");
        var deadline = DateTime.UtcNow + timeout;
        string? lastError = null;
        while (DateTime.UtcNow < deadline)
        {
            try
            {
                if (File.Exists(path))
                {
                    var root = ReadSettings(directory);
                    if (predicate(root))
                        return root;
                }
            }
            catch (Exception ex) when (ex is IOException or JsonException)
            {
                // The app may be midway through an atomic replace.
                lastError = ex.Message;
            }
            Thread.Sleep(200);
        }
        throw new TimeoutException($"settings.json did not reach {description}."
            + (lastError is null ? "" : $" Last error: {lastError}"));
    }

    private static bool IsSelected(AutomationElement element)
    {
        if (element.Patterns.SelectionItem.PatternOrDefault is { } item)
            return item.IsSelected.Value;
        return element.Patterns.Toggle.PatternOrDefault is { } toggle
            && toggle.ToggleState.Value == ToggleState.On;
    }

    private static void Click(AutomationElement element)
    {
        if (element.Patterns.Invoke.PatternOrDefault is { } invoke)
        {
            invoke.Invoke();
            return;
        }
        if (element.Patterns.Toggle.PatternOrDefault is { } toggle)
        {
            toggle.Toggle();
            return;
        }
        element.Click();
    }

    /// <summary>
    /// Invokes an element whose handler opens a modal window. The UI Automation
    /// call blocks while the modal loop runs, so it is issued from a worker thread
    /// and the test closes the dialog from the main thread.
    /// </summary>
    private static void ClickModal(AutomationElement element)
    {
        if (element.Patterns.Invoke.PatternOrDefault is { } invoke)
        {
            _ = Task.Run(() =>
            {
                try { invoke.Invoke(); } catch { }
            });
            return;
        }
        element.Click();
    }

    /// <summary>
    /// The theme cards are RadioButtons whose template is a bare ContentPresenter, so
    /// a real mouse click is the faithful input for the Checked handler. The click
    /// lands at a screen point, so the owning window has to be foreground first.
    /// </summary>
    private static void ClickCard(AutomationElement windowRoot, AutomationElement card)
    {
        var handle = windowRoot.Properties.NativeWindowHandle.ValueOrDefault;
        if (handle != IntPtr.Zero)
            SetForegroundWindow(handle);
        Thread.Sleep(250);
        card.Click();
    }

    private static Window WaitForWindow(UIA3Automation automation, Application app, TimeSpan timeout,
        string title, bool exact = false)
    {
        var deadline = DateTime.UtcNow + timeout;
        string? lastError = null;
        while (DateTime.UtcNow < deadline)
        {
            if (app.HasExited)
                throw new InvalidOperationException("The app exited before its window appeared.");

            try
            {
                var handle = FindWindowHandle(app.ProcessId, title, exact);
                if (handle == IntPtr.Zero)
                {
                    Thread.Sleep(300);
                    continue;
                }
                var element = automation.FromHandle(handle);
                if (element is not null)
                {
                    var window = element.AsWindow();
                    window.WaitUntilClickable(TimeSpan.FromSeconds(10));
                    return window;
                }
            }
            catch (Exception ex)
            {
                // The window may exist but not be ready for automation yet.
                lastError = ex.Message;
            }
            Thread.Sleep(300);
        }
        throw new TimeoutException(
            $"Window '{title}' did not appear." + (lastError is null ? "" : $" Last error: {lastError}"));
    }

    private static void WaitForWindowGone(int processId, string title, TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < deadline)
        {
            if (FindWindowHandle(processId, title, exact: false) == IntPtr.Zero)
                return;
            Thread.Sleep(200);
        }
        throw new TimeoutException($"Window '{title}' did not close.");
    }

    private static void WaitForVisibleWindowCount(int processId, string title, bool exact,
        int expected, TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < deadline)
        {
            if (CountVisibleWindows(processId, title, exact) == expected)
                return;
            Thread.Sleep(200);
        }
        var actual = CountVisibleWindows(processId, title, exact);
        throw new TimeoutException(
            $"Expected {expected} visible '{title}' window(s), found {actual}.");
    }

    private static void AssertNoWindow(int processId, string title)
    {
        Assert(FindWindowHandle(processId, title, exact: false) == IntPtr.Zero,
            $"Window '{title}' should not appear after onboarding completed.");
    }

    private static AutomationElement? WindowByTitle(UIA3Automation automation, int processId, string title,
        bool exact = false)
    {
        var handle = FindWindowHandle(processId, title, exact);
        if (handle == IntPtr.Zero)
            return null;
        try
        {
            return automation.FromHandle(handle);
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static AutomationElement? WindowByHandle(UIA3Automation automation, IntPtr handle)
    {
        if (handle == IntPtr.Zero || !IsWindowVisible(handle))
            return null;
        try
        {
            return automation.FromHandle(handle);
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>
    /// Waits for the main window by looking for its close button, because the widget
    /// shares the same "CyberWall" caption and can sit above it in Z-order.
    /// </summary>
    private static IntPtr WaitForMainWindowHandle(UIA3Automation automation, Application app, TimeSpan timeout,
        string closeName = CloseApplicationName)
    {
        var deadline = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < deadline)
        {
            if (app.HasExited)
                throw new InvalidOperationException("The app exited before its main window appeared.");

            foreach (var handle in VisibleWindowHandles(app.ProcessId, MainTitle, exact: true))
            {
                try
                {
                    var root = automation.FromHandle(handle);
                    if (root is null)
                        continue;
                    foreach (var match in root.FindAllDescendants(cf => cf.ByName(closeName)))
                    {
                        try
                        {
                            if (match.ControlType == ControlType.Button)
                                return handle;
                        }
                        catch (COMException)
                        {
                            // A stale element is rebuilt on the next pass.
                        }
                    }
                }
                catch (Exception)
                {
                    // The window may still be settling.
                }
            }
            Thread.Sleep(300);
        }
        throw new TimeoutException("The main CyberWall window did not appear.");
    }

    private static AutomationElement WaitForElement(UIA3Automation automation,
        Func<AutomationElement?> resolve, string name, TimeSpan timeout, ControlType? controlType = null)
    {
        var deadline = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < deadline)
        {
            try
            {
                var root = resolve();
                if (root is not null)
                {
                    foreach (var match in root.FindAllDescendants(cf => cf.ByName(name)))
                    {
                        try
                        {
                            if (controlType is null || match.ControlType == controlType.Value)
                                return match;
                        }
                        catch (COMException)
                        {
                            // A stale element can be rebuilt on the next pass.
                        }
                    }
                }
            }
            catch (COMException)
            {
                // The window is still settling; retry on the next pass.
            }
            Thread.Sleep(300);
        }

        var seen = new List<string>();
        try
        {
            var root = resolve();
            if (root is not null)
            {
                seen = root.FindAllDescendants()
                    .Select(e => e.Name)
                    .Where(n => !string.IsNullOrWhiteSpace(n))
                    .Distinct()
                    .Take(40)
                    .ToList();
            }
        }
        catch (Exception)
        {
            // Diagnostics must not mask the real timeout.
        }
        throw new TimeoutException($"Element '{name}' not found. Visible names: {string.Join(", ", seen)}");
    }

    /// <summary>
    /// Polls every top-level window of the process for a descendant with the given
    /// accessible name. Menus and dialogs live in their own popup windows, so a
    /// search scoped to the main window would never see them.
    /// </summary>
    private static AutomationElement WaitForElementInProcessWindows(UIA3Automation automation,
        int processId, string name, TimeSpan timeout, ControlType? controlType = null)
    {
        var deadline = DateTime.UtcNow + timeout;
        // A failure here has to say what the windows do expose: an element with
        // another name, or no popup at all, are different defects.
        var seen = new List<string>();
        while (DateTime.UtcNow < deadline)
        {
            seen.Clear();
            foreach (var window in automation.GetDesktop().FindAllChildren())
            {
                try
                {
                    var handle = window.Properties.NativeWindowHandle.ValueOrDefault;
                    _ = GetWindowThreadProcessId(handle, out var owner);
                    if (owner != (uint)processId)
                        continue;
                    if (handle != IntPtr.Zero && !IsWindowVisible(handle))
                        continue;
                    foreach (var match in window.FindAllDescendants(cf => cf.ByName(name)))
                    {
                        try
                        {
                            if (controlType is null || match.ControlType == controlType.Value)
                                return match;
                        }
                        catch (COMException)
                        {
                            // A stale element is rebuilt on the next pass.
                        }
                    }
                    var title = string.Empty;
                    try { title = window.Name; } catch (COMException) { }
                    foreach (var candidate in window.FindAllDescendants(cf => cf.ByControlType(controlType ?? ControlType.MenuItem)))
                    {
                        try
                        {
                            seen.Add($"{candidate.Name} [{candidate.ControlType}] in '{title}'");
                        }
                        catch (COMException)
                        {
                            // A stale element is rebuilt on the next pass.
                        }
                    }
                }
                catch (Exception)
                {
                    // A window that closed mid-enumeration is simply skipped.
                }
            }
            Thread.Sleep(300);
        }
        var visible = seen.Distinct().Take(30).ToList();
        throw new TimeoutException($"No window of process {processId} exposes '{name}'. "
            + (visible.Count == 0 ? "No visible menu entries were found." : "Visible: " + string.Join("; ", visible)));
    }

    private static void WaitForElementGoneInProcessWindows(UIA3Automation automation,
        int processId, string name, ControlType? controlType, TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < deadline)
        {
            var found = false;
            foreach (var window in automation.GetDesktop().FindAllChildren())
            {
                try
                {
                    var handle = window.Properties.NativeWindowHandle.ValueOrDefault;
                    _ = GetWindowThreadProcessId(handle, out var owner);
                    if (owner != (uint)processId)
                        continue;
                    if (handle != IntPtr.Zero && !IsWindowVisible(handle))
                        continue;
                    foreach (var match in window.FindAllDescendants(cf => cf.ByName(name)))
                    {
                        try
                        {
                            if (controlType is null || match.ControlType == controlType.Value)
                            {
                                found = true;
                                break;
                            }
                        }
                        catch (COMException)
                        {
                            // A stale element is rebuilt on the next pass.
                        }
                    }
                }
                catch (Exception)
                {
                    // A window that closed mid-enumeration is simply skipped.
                }
                if (found)
                    break;
            }
            if (!found)
                return;
            Thread.Sleep(150);
        }
        throw new TimeoutException($"Process {processId} still exposes '{name}'.");
    }

    private static void WaitForSelected(UIA3Automation automation, Func<AutomationElement?> resolve,
        string name, TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < deadline)
        {
            try
            {
                var root = resolve();
                if (root is not null)
                {
                    foreach (var match in root.FindAllDescendants(cf => cf.ByName(name)))
                    {
                        try
                        {
                            if (match.ControlType == ControlType.RadioButton && IsSelected(match))
                                return;
                        }
                        catch (COMException)
                        {
                            // Re-resolve on the next pass.
                        }
                    }
                }
            }
            catch (COMException)
            {
                // The window is still settling; retry on the next pass.
            }
            Thread.Sleep(200);
        }
        throw new TimeoutException($"Radio button '{name}' did not become selected.");
    }

    private static void WaitForExit(Application app, TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < deadline)
        {
            if (app.HasExited)
                return;
            Thread.Sleep(200);
        }
        throw new TimeoutException("The app did not exit after Close.");
    }

    /// <summary>Snapshot of the real ProgramData profile, used to prove the test never touches it.</summary>
    private static Dictionary<string, string> SnapshotRealProfile()
    {
        var root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "CyberWall");
        var snapshot = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (!Directory.Exists(root))
            return snapshot;

        foreach (var file in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
        {
            try
            {
                var info = new FileInfo(file);
                using var stream = new FileStream(file, FileMode.Open, FileAccess.Read,
                    FileShare.ReadWrite | FileShare.Delete);
                var hash = Convert.ToHexString(SHA256.HashData(stream));
                snapshot[Path.GetRelativePath(root, file)] =
                    $"{info.Length}:{info.LastWriteTimeUtc.Ticks}:{hash}";
            }
            catch (Exception)
            {
                // A locked file still counts as present; record it without a hash.
                snapshot[Path.GetRelativePath(root, file)] = "present";
            }
        }
        return snapshot;
    }

    private static void AssertRealProfileUntouched(Dictionary<string, string> before)
    {
        var after = SnapshotRealProfile();
        var added = after.Keys.Except(before.Keys, StringComparer.OrdinalIgnoreCase).ToList();
        var removed = before.Keys.Except(after.Keys, StringComparer.OrdinalIgnoreCase).ToList();
        var changed = before.Keys
            .Intersect(after.Keys, StringComparer.OrdinalIgnoreCase)
            .Where(key => !string.Equals(before[key], after[key], StringComparison.Ordinal))
            .ToList();
        Assert(added.Count == 0 && removed.Count == 0 && changed.Count == 0,
            "The isolated profile changed the real ProgramData profile. "
            + $"Added: [{string.Join(", ", added)}], removed: [{string.Join(", ", removed)}], "
            + $"changed: [{string.Join(", ", changed)}]");
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr hWnd, [Out] char[] text, int count);

    [DllImport("user32.dll")]
    private static extern int GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr lParam);

    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    /// <summary>Top-level visible window of the process whose caption matches the title or contains it.</summary>
    private static IntPtr FindWindowHandle(int processId, string title, bool exact)
    {
        var handles = VisibleWindowHandles(processId, title, exact);
        return handles.Count > 0 ? handles[0] : IntPtr.Zero;
    }

    private static List<IntPtr> VisibleWindowHandles(int processId, string title, bool exact)
    {
        var handles = new List<IntPtr>();
        EnumWindows((hWnd, _) =>
        {
            if (MatchesVisibleWindow(hWnd, processId, title, exact))
                handles.Add(hWnd);
            return true;
        }, IntPtr.Zero);
        return handles;
    }

    private static int CountVisibleWindows(int processId, string title, bool exact) =>
        VisibleWindowHandles(processId, title, exact).Count;

    private static string ReadWindowTitle(IntPtr hWnd)
    {
        var caption = new char[512];
        var length = GetWindowText(hWnd, caption, caption.Length);
        return length > 0 ? new string(caption, 0, length) : string.Empty;
    }

    private static bool MatchesVisibleWindow(IntPtr hWnd, int processId, string title, bool exact)
    {
        _ = GetWindowThreadProcessId(hWnd, out var owner);
        if (owner != processId)
            return false;
        if (!IsWindowVisible(hWnd))
            return false;

        var text = ReadWindowTitle(hWnd);
        if (text.Length == 0)
            return false;
        return exact
            ? string.Equals(text, title, StringComparison.OrdinalIgnoreCase)
            : text.Contains(title, StringComparison.OrdinalIgnoreCase);
    }

    private static string ResolveRepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (Directory.Exists(Path.Combine(directory.FullName, ".git")) ||
                File.Exists(Path.Combine(directory.FullName, "CyberWall.slnx")))
                return directory.FullName;
            directory = directory.Parent;
        }
        throw new InvalidOperationException("Could not locate the repository root from " + AppContext.BaseDirectory);
    }

    private static void TryDelete(string directory)
    {
        var deadline = DateTime.UtcNow.AddSeconds(15);
        while (DateTime.UtcNow < deadline)
        {
            try
            {
                if (Directory.Exists(directory))
                    Directory.Delete(directory, recursive: true);
                return;
            }
            catch (IOException)
            {
                Thread.Sleep(250);
            }
            catch (UnauthorizedAccessException)
            {
                Thread.Sleep(250);
            }
        }
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private static void Fail(string message) => Console.Error.WriteLine("E2E FAIL: " + message);
}

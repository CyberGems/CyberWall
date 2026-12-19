using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using CyberWall.Common;
using CyberWall.Common.I18n;
using CyberWall.Common.Settings;
using CyberWall.UI;
using CyberWall.UI.Dialogs;
using CyberWall.UI.Views;

namespace CyberWall.KeyboardSmoke;

// Suite Keyboard Everywhere runtime layer for CyberWall (WPF), following the
// CyberManager/CyberSnap in-process harness pattern: the shipped Application
// resources are loaded, real windows are shown offscreen and keyboard events
// are raised through their real routed handlers, asserting the final state
// (window closed, dialog result, settings view event) instead of DOM or
// handler presence.
//
// It runs in its own process on purpose. Creating a WPF Application inside
// CyberWall.Tests would leak process-wide singletons (Strings.Current,
// Application.Current) into the language and view tests that share the host.
//
// The main window is not constructed here: it starts the tray, the firewall
// service and the traffic trackers. Its key routing is pinned by the static
// inventory (scripts/keyboard-inventory.mjs) and by the pure decisions in
// CyberWall.Tests.
internal static class Program
{
    private static int _failures;
    private static int _checks;
    private static string _profile = "";

    [STAThread]
    private static int Main()
    {
        // Isolated profile: a Debug build honours CYBERWALL_USER_DATA_DIR and
        // skips the machine-wide firewall and startup side effects. A Release
        // run would fall back to the real ProgramData profile, so it refuses.
        _profile = Path.Combine(Path.GetTempPath(), "CyberWall-Keyboard-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_profile);
        Environment.SetEnvironmentVariable("CYBERWALL_USER_DATA_DIR", _profile);

        var app = new App();
        app.InitializeComponent();
        app.ShutdownMode = ShutdownMode.OnExplicitShutdown;

        if (!AppDataPaths.UsesTestProfile)
        {
            Console.WriteLine("KEYBOARD FAIL CyberWall: the runtime checks need a Debug build so the isolated test profile is honoured (run without -c Release)");
            return 1;
        }

        Strings.Current = Languages.English;
        var settings = AppSettings.Load();
        SetAppSettings(settings);

        try
        {
            Check("About: Escape closes", About_Escape_Closes);
            Check("About: F1 closes", About_F1_Closes);
            Check("Onboarding: Escape closes and counts as completed", Onboarding_Escape_Closes);
            Check("Backup restore: Escape cancels", BackupRestore_Escape_Cancels);
            Check("Settings: Escape closes when the search is empty", Settings_Escape_Closes_When_Search_Empty);
            Check("Settings: Escape clears a non-empty search first", Settings_Escape_Clears_Search_First);
            Check("Settings: the search field accepts focus while no recorder is active", Settings_Search_Accepts_Focus);
            Check("Keyboard shortcuts: Escape clears the search and then closes", KeyboardShortcuts_Escape_Clears_Then_Closes);
        }
        finally
        {
            Application.Current.Shutdown();
            try { Directory.Delete(_profile, recursive: true); } catch { }
        }

        Console.WriteLine(_failures == 0
            ? $"KEYBOARD PASS CyberWall ({_checks} runtime checks)"
            : $"KEYBOARD FAIL CyberWall ({_failures} of {_checks} check(s) failed)");
        return _failures == 0 ? 0 : 1;
    }

    private static void Check(string name, Action body)
    {
        _checks++;
        try
        {
            body();
            Console.WriteLine($"[PASS] {name}");
        }
        catch (Exception ex)
        {
            _failures++;
            Console.WriteLine($"[FAIL] {name}: {ex.GetType().Name}: {ex.Message}");
        }
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private static void SetAppSettings(AppSettings settings)
    {
        var property = typeof(App).GetProperty(nameof(App.Settings), BindingFlags.Public | BindingFlags.Static)!;
        property.SetValue(null, settings);
    }

    private static T ShowOffscreen<T>(T window) where T : Window
    {
        window.WindowStartupLocation = WindowStartupLocation.Manual;
        window.Left = -10000;
        window.Top = -10000;
        window.Show();
        Drain();
        return window;
    }

    private static KeyEventArgs RaisePreviewKey(Window window, UIElement source, Key key)
    {
        var args = new KeyEventArgs(
            Keyboard.PrimaryDevice,
            PresentationSource.FromVisual(window),
            0,
            key)
        {
            RoutedEvent = UIElement.PreviewKeyDownEvent,
            Source = source,
        };
        source.RaiseEvent(args);
        return args;
    }

    private static void CloseIfOpen(Window window)
    {
        if (window.IsLoaded) window.Close();
        Drain();
    }

    private static void Drain()
    {
        var frame = new DispatcherFrame();
        Dispatcher.CurrentDispatcher.BeginInvoke(
            DispatcherPriority.ContextIdle, new Action(() => frame.Continue = false));
        Dispatcher.PushFrame(frame);
    }

    private static void About_Escape_Closes()
    {
        var window = ShowOffscreen(new AboutWindow());
        try
        {
            Assert(RaisePreviewKey(window, window, Key.Escape).Handled, "Escape should be handled");
            Drain();
            Assert(!window.IsLoaded, "the About window should close after Escape");
        }
        finally { CloseIfOpen(window); }
    }

    private static void About_F1_Closes()
    {
        var window = ShowOffscreen(new AboutWindow());
        try
        {
            Assert(RaisePreviewKey(window, window, Key.F1).Handled, "F1 should be handled");
            Drain();
            Assert(!window.IsLoaded, "the About window should close after F1");
        }
        finally { CloseIfOpen(window); }
    }

    private static void Onboarding_Escape_Closes()
    {
        var window = ShowOffscreen(new OnboardingWindow(settings: App.Settings, persist: false));
        try
        {
            Assert(RaisePreviewKey(window, window, Key.Escape).Handled, "Escape should be handled");
            Drain();
            Assert(!window.IsLoaded, "the onboarding window should close after Escape");
            Assert(window.CompletedNormally, "Escape on onboarding counts as completing (skipping) it");
        }
        finally { CloseIfOpen(window); }
    }

    private static void BackupRestore_Escape_Cancels()
    {
        var window = new BackupRestoreDialog(App.Settings)
        {
            WindowStartupLocation = WindowStartupLocation.Manual,
            Left = -10000,
            Top = -10000,
        };
        // The dialog sets DialogResult, which only a modal window accepts:
        // queue the key press and let ShowDialog run it.
        window.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() =>
            RaisePreviewKey(window, window, Key.Escape)));
        var result = window.ShowDialog();
        Assert(result == false, $"expected a cancelled dialog result, got {result?.ToString() ?? "null"}");
    }

    private static void Settings_Escape_Closes_When_Search_Empty()
    {
        WithSettingsView((view, _) =>
        {
            var closeRequested = false;
            view.CloseRequested += (_, _) => closeRequested = true;
            Assert(RaisePreviewKey(Window.GetWindow(view)!, view, Key.Escape).Handled, "Escape should be handled");
            Assert(closeRequested, "Escape with an empty search should ask the host to leave Settings");
        });
    }

    private static void Settings_Escape_Clears_Search_First()
    {
        WithSettingsView((view, _) =>
        {
            var closeRequested = false;
            view.CloseRequested += (_, _) => closeRequested = true;
            var search = (TextBox)view.FindName("SearchBox");
            search.Text = "firewall";
            Drain();
            Assert(RaisePreviewKey(Window.GetWindow(view)!, view, Key.Escape).Handled, "Escape should be handled");
            Assert(!closeRequested, "Escape with a non-empty search must not leave Settings");
            Assert(search.Text.Length == 0, "Escape should clear the search query first");
        });
    }

    private static void Settings_Search_Accepts_Focus()
    {
        WithSettingsView((view, _) =>
        {
            Assert(view.FocusSearch(), "FocusSearch should succeed while no recorder owns the keyboard");
        });
    }

    private static void KeyboardShortcuts_Escape_Clears_Then_Closes()
    {
        var window = ShowOffscreen(new KeyboardShortcutsWindow(App.Settings));
        try
        {
            var search = (TextBox)window.FindName("SearchBox");
            search.Text = "Ctrl+1";
            Drain();
            Assert(search.Text == "Ctrl+1", $"expected the query to stay in the field, got '{search.Text}'");

            Assert(RaisePreviewKey(window, search, Key.Escape).Handled, "first Escape should be handled");
            Drain();
            Assert(window.IsLoaded, "first Escape should keep the sheet open after clearing the query");
            Assert(search.Text == string.Empty, "first Escape should clear the query");

            Assert(RaisePreviewKey(window, search, Key.Escape).Handled, "second Escape should be handled");
            Drain();
            Assert(!window.IsLoaded, "second Escape should close the sheet");
        }
        finally { CloseIfOpen(window); }
    }

    private static void WithSettingsView(Action<SettingsView, Window> body)
    {
        var view = new SettingsView();
        var host = new Window
        {
            Content = view,
            Width = 1100,
            Height = 800,
        };
        ShowOffscreen(host);
        try
        {
            body(view, host);
        }
        finally
        {
            host.Content = null;
            CloseIfOpen(host);
        }
    }
}

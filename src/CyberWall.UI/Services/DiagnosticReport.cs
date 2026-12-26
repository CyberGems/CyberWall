using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using CyberWall.Common.I18n;
using CyberWall.Common.Settings;

namespace CyberWall.UI.Services;

/// <summary>
/// Builds the diagnostic clipboard text shared by the About footer, the tray
/// Help flyout and the in-window More Help submenu.
/// </summary>
public static class DiagnosticReport
{
    public static string Build(Window? ownerWindow, AppSettings settings)
    {
        var displayLine = "Unknown";
        try
        {
            if (ownerWindow != null)
            {
                var hwnd = new WindowInteropHelper(ownerWindow).Handle;
                if (hwnd != IntPtr.Zero)
                {
                    var screen = System.Windows.Forms.Screen.FromHandle(hwnd);
                    var dpi = VisualTreeHelper.GetDpi(ownerWindow);
                    displayLine = $"{screen.Bounds.Width}x{screen.Bounds.Height} at ({screen.Bounds.X}, {screen.Bounds.Y}), DPI {dpi.PixelsPerInchX:0} ({dpi.DpiScaleX * 100:0}%)";
                }
            }
        }
        catch { }

        return string.Join(Environment.NewLine,
            "CyberWall diagnostic report",
            "",
            $"- Version: {UpdateService.GetCurrentVersionLabel()}",
            $"- OS: {RuntimeInformation.OSDescription}",
            $"- Display: {displayLine}",
            $"- Language: {settings.Language} (resolved {Strings.Current})",
            $"- Theme: {settings.Theme}",
            $"- Firewall enabled: {(settings.FirewallEnabled ? "On" : "Off")} ({settings.FirewallMode})",
            $"- Run at startup: {(settings.RunAtStartup ? "On" : "Off")} (minimized: {(settings.StartMinimized ? "On" : "Off")})",
            $"- Auto-backups: {(settings.AutoBackupEnabled ? "On" : "Off")} ({settings.AutoBackupFrequency}, keep {settings.BackupRetentionCount})",
            $"- Check for updates on startup: {(settings.AutoCheckForUpdates ? "On" : "Off")}",
            $"- Runtime: {RuntimeInformation.FrameworkDescription}",
            $"- Local time: {DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss zzz} ({TimeZoneInfo.Local.DisplayName})");
    }

    public static bool TryCopyToClipboard(Window? ownerWindow, AppSettings settings)
    {
        try
        {
            System.Windows.Clipboard.SetText(Build(ownerWindow, settings));
            return true;
        }
        catch
        {
            return false;
        }
    }
}

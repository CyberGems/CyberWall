#if DEBUG
using System.Reflection;
using CyberWall.UI.Services;

namespace CyberWall.UI;

public partial class MainWindow
{
    /// <summary>
    /// Opens the real tray context menu for the desktop E2E. The shell
    /// notification icon cannot be clicked reliably from an automated desktop, so
    /// the test command calls the same entry point the icon's right-click uses.
    /// Debug builds only.
    /// </summary>
    internal void OpenTrayMenuForTest()
    {
        var show = typeof(TrayService).GetMethod(
            "ShowContextMenu",
            BindingFlags.Instance | BindingFlags.NonPublic);
        if (show is null || _tray is null)
            throw new InvalidOperationException("TrayService.ShowContextMenu is not available.");
        show.Invoke(_tray, null);
    }
}
#endif

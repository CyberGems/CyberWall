using System.Windows;
using System.Windows.Input;
using CyberWall.UI.Dialogs;
using CyberWall.UI.Services;

namespace CyberWall.UI;

public partial class MainWindow
{
    private AboutWindow? _aboutWindow;

    private void ShowAboutDialog(bool checkUpdatesNow = false, UpdateCheckResult? result = null)
    {
        if (_aboutWindow is not null)
        {
            if (result is not null) _aboutWindow.AboutContent.ApplyCheckResult(result);
            if (checkUpdatesNow) _aboutWindow.AboutContent.CheckUpdatesNow();
            _aboutWindow.Activate();
            return;
        }

        var focus = Keyboard.FocusedElement;
        var area = WorkAreaMaximize.GetWorkAreaDip(this);
        var dialog = new AboutWindow(App.Settings)
        {
            Owner = this,
            Width = Math.Min(560, Math.Max(1, area.Width - 32)),
            MaxHeight = Math.Max(1, area.Height - 32)
        };
        dialog.Activated += (_, _) => _updateNotice?.EnsureAboveAbout();
        dialog.Loaded += (_, _) =>
        {
            _updateNotice?.EnsureAboveAbout();
            dialog.Left = Math.Clamp(dialog.Left, area.Left + 16, area.Right - dialog.ActualWidth - 16);
            dialog.Top = Math.Clamp(dialog.Top, area.Top + 16, area.Bottom - dialog.ActualHeight - 16);
        };
        dialog.AboutContent.CheckForUpdates = CheckForUpdateFromAboutAsync;
        if (result is not null) dialog.AboutContent.ApplyCheckResult(result);
        if (checkUpdatesNow) dialog.Loaded += (_, _) => dialog.AboutContent.CheckUpdatesNow();
        _aboutWindow = dialog;
        try
        {
            ModalBackdrop.ShowModal(dialog, dialog.Close, suppressBeep: true);
        }
        finally
        {
            _aboutWindow = null;
            if (focus is not null) Keyboard.Focus(focus);
        }
    }
}

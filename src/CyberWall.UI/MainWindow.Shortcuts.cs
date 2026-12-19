using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using CyberWall.UI.Dialogs;
using CyberWall.UI.Services;

namespace CyberWall.UI;

public partial class MainWindow
{
    private KeyboardShortcutsWindow? _keyboardShortcutsWindow;

    /// <summary>Shows the window from the tray or widget and opens the shortcuts sheet.</summary>
    public void OpenKeyboardShortcuts()
    {
        ShowMainWindow();
        ShowKeyboardShortcutsDialog();
    }

    /// <summary>
    /// Opens the keyboard shortcuts sheet over the shared modal backdrop. The More
    /// menu closes first; focus falls back to its persistent trigger so the sheet
    /// returns focus there when it closes.
    /// </summary>
    internal void ShowKeyboardShortcutsDialog()
    {
        if (_keyboardShortcutsWindow is not null)
        {
            _keyboardShortcutsWindow.Activate();
            return;
        }

        var restore = Keyboard.FocusedElement as UIElement;
        if (MoreOptionsMenu?.IsKeyboardFocusWithin == true || restore is null)
        {
            restore = MoreBtn;
        }
        if (MoreOptionsMenu?.IsOpen == true) MoreOptionsMenu.IsOpen = false;

        if (!IsVisible) Show();
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        Activate();

        var dialog = new KeyboardShortcutsWindow(App.Settings) { Owner = this };
        _keyboardShortcutsWindow = dialog;
        try
        {
            ModalBackdrop.ShowModal(dialog, dialog.Close, suppressBeep: true);
        }
        finally
        {
            _keyboardShortcutsWindow = null;
            if (restore is FrameworkElement { IsLoaded: true, IsVisible: true }) Keyboard.Focus(restore);
            else if (MoreBtn.IsVisible) MoreBtn.Focus();
        }
    }

    private void MoreShortcuts_Click(object sender, RoutedEventArgs e) => ShowKeyboardShortcutsDialog();
}

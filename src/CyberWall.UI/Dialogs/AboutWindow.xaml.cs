using System.Windows;
using System.Windows.Input;
using CyberWall.Common.I18n;
using CyberWall.Common.Settings;
using CyberWall.UI.Services;

namespace CyberWall.UI.Dialogs;

public partial class AboutWindow : Window
{
    public AboutWindow() : this(App.Settings ?? new AppSettings()) { }

    internal AboutWindow(AppSettings settings)
    {
        InitializeComponent();
        // The content has the same settings instance as its owner, including recommendations.
        AboutContent.Settings = settings;
        RefreshLanguage();
        Loaded += (_, _) => AboutContent.Activate();
        Closed += (_, _) => AboutContent.Deactivate();
    }

    public void RefreshLanguage()
    {
        Title = Strings.T("AboutTitle");
        AboutContent.RefreshLanguage();
    }

    private void AboutContent_CloseRequested(object? sender, EventArgs e) => Close();

    private void Window_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        // Alt+U is the suite's check-for-updates chord; the button carries the badge.
        if (e.Key == Key.U && Keyboard.Modifiers == ModifierKeys.Alt)
        {
            e.Handled = true;
            AboutContent.CheckUpdatesNow();
            return;
        }
        if (e.Key is not (Key.Escape or Key.F1)) return;
        e.Handled = true;
        Close();
    }
}

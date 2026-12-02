using System.Diagnostics;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Input;
using CyberWall.Common.I18n;
using CyberWall.Common.Settings;
using CyberWall.UI.Services;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;

namespace CyberWall.UI.Dialogs;

/// <summary>
/// Non-intrusive tip reminding the user how to keep CyberWall's tray icon visible.
/// </summary>
public partial class TrayPinTipWindow : Window
{
    private readonly bool _automatic;
    private bool _persisted;

    public TrayPinTipWindow(bool automatic)
    {
        _automatic = automatic;
        InitializeComponent();

        var shield = AppIconHelper.CreateShieldImageSource(32);
        Icon = shield;
        HeaderIcon.Source = shield;
        PinAnim.AppIconSource = AppIconHelper.CreateShieldImageSource(24);

        RefreshLocalization();

        DontShowAgainCheck.Visibility = automatic ? Visibility.Visible : Visibility.Collapsed;
        DontShowAgainCheck.IsChecked = automatic;

        SizeChanged += (_, _) => PositionAtTrayCorner();
    }

    internal void RefreshLocalization()
    {
        Title = Strings.T("TrayPinTitle");
        TitleText.Text = Strings.T("TrayPinTitle");
        BodyPrefixRun.Text = Strings.T("TrayPinBodyPrefix") + " ";
        BodySuffixRun.Text = Strings.T("TrayPinBodySuffix");
        DontShowAgainCheck.Content = Strings.T("TrayPinDontShow");
        GotItButton.Content = Strings.T("TrayPinGotIt");
        OpenSettingsButton.Content = Strings.T("TrayPinOpenSettings");
        AutomationProperties.SetName(DismissButton, Strings.T("TrayPinGotIt"));
    }

    internal void Present(bool activate)
    {
        if (!IsVisible)
        {
            Opacity = 0;
            PositionAtTrayCorner();
            Show();
        }
        UpdateLayout();
        PositionAtTrayCorner();
        Opacity = 1;
        if (activate)
        {
            Activate();
        }
    }

    private void PositionAtTrayCorner()
    {
        if (!IsVisible) return;
        PopupWindowHelper.PositionWindow(this, PopupPosition.BottomRight, monitorIndex: 0, explicitStackIndex: 0);
    }

    private void PersistChoiceIfRequested()
    {
        if (_persisted || !_automatic || DontShowAgainCheck.IsChecked != true) return;
        _persisted = true;
        if (!App.Settings.HasSeenTrayPinTip)
        {
            App.Settings.HasSeenTrayPinTip = true;
            App.Settings.Save();
        }
    }

    private void GotIt_Click(object sender, RoutedEventArgs e)
    {
        PersistChoiceIfRequested();
        Close();
    }

    private void OpenSettings_Click(object sender, RoutedEventArgs e)
    {
        PersistChoiceIfRequested();
        try
        {
            Process.Start(new ProcessStartInfo("ms-settings:taskbar") { UseShellExecute = true });
        }
        catch { }
        Close();
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            e.Handled = true;
            PersistChoiceIfRequested();
            Close();
        }
    }
}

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
    private static readonly System.Windows.Media.Color FallbackPinAccent =
        System.Windows.Media.Color.FromRgb(0x0E, 0x74, 0x90);

    private readonly bool _automatic;
    private bool _persisted;
    private int _monitorIndex;

    public TrayPinTipWindow(bool automatic)
    {
        _automatic = automatic;
        InitializeComponent();

        var shield = AppIconHelper.CreateShieldImageSource(32);
        Icon = shield;
        PinAnim.AppIconSource = AppIconHelper.CreateShieldImageSource(24);

        RefreshLocalization();
        RefreshPinPrimaryFill();
        ThemeManager.TintChanged += OnTintChanged;
        Closed += OnWindowClosed;

        DontShowAgainCheck.Visibility = automatic ? Visibility.Visible : Visibility.Collapsed;
        DontShowAgainCheck.IsChecked = automatic;

        SizeChanged += (_, _) => PositionAtTrayCorner();
    }

    internal static System.Windows.Media.Color WithReadableWhiteText(System.Windows.Media.Color color)
    {
        static double Linearize(byte channel)
        {
            var v = channel / 255.0;
            return v <= 0.04045 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4);
        }

        for (var step = 100; step >= 0; step--)
        {
            var r = (byte)Math.Round(color.R * step / 100.0, MidpointRounding.AwayFromZero);
            var g = (byte)Math.Round(color.G * step / 100.0, MidpointRounding.AwayFromZero);
            var b = (byte)Math.Round(color.B * step / 100.0, MidpointRounding.AwayFromZero);
            var luminance = 0.2126 * Linearize(r) + 0.7152 * Linearize(g) + 0.0722 * Linearize(b);
            if (1.05 / (luminance + 0.05) >= 4.5)
            {
                return System.Windows.Media.Color.FromRgb(r, g, b);
            }
        }

        return System.Windows.Media.Colors.Black;
    }

    private void RefreshPinPrimaryFill()
    {
        var accent = (System.Windows.Application.Current?.Resources["AccentBrush"] as System.Windows.Media.SolidColorBrush)?.Color
            ?? FallbackPinAccent;
        var brush = new System.Windows.Media.SolidColorBrush(WithReadableWhiteText(accent));
        brush.Freeze();
        Resources["PinPrimaryFillBrush"] = brush;
    }

    private void OnTintChanged()
    {
        if (Dispatcher.CheckAccess())
        {
            RefreshPinPrimaryFill();
        }
        else
        {
            Dispatcher.Invoke(RefreshPinPrimaryFill);
        }
    }

    private void OnWindowClosed(object? sender, EventArgs e)
    {
        ThemeManager.TintChanged -= OnTintChanged;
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
        AutomationProperties.SetName(DismissButton, Strings.T("TrayPinClose"));
    }

    internal void Present(bool activate, System.Drawing.Rectangle? trayIconRect = null)
    {
        _monitorIndex = ResolveMonitorIndex(trayIconRect);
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

    /// <summary>
    /// Monitor that owns the tray icon, falling back to the cursor's monitor and then to the
    /// primary monitor.
    /// </summary>
    private static int ResolveMonitorIndex(System.Drawing.Rectangle? trayIconRect)
    {
        if (trayIconRect is { Width: > 0, Height: > 0 } anchor)
        {
            return PopupWindowHelper.GetMonitorIndexForPoint(new System.Drawing.Point(
                anchor.Left + anchor.Width / 2,
                anchor.Top + anchor.Height / 2));
        }
        try
        {
            return PopupWindowHelper.GetMonitorIndexForPoint(System.Windows.Forms.Cursor.Position);
        }
        catch
        {
            return 0;
        }
    }

    private void PositionAtTrayCorner()
    {
        if (!IsVisible) return;
        PopupWindowHelper.PositionWindow(this, PopupPosition.BottomRight, monitorIndex: _monitorIndex, explicitStackIndex: 0);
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
        WindowsNotificationArea.OpenIconSettings();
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

using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using CyberWall.Common.I18n;
using CyberWall.UI.Converters;
using CyberWall.UI.Services;

namespace CyberWall.UI.Dialogs;

public enum ConfirmIconType
{
    /// <summary>Neutral prompt: the warning triangle.</summary>
    Default,
    Trash,
    Warning,
    Check,
    Info
}

public partial class ConfirmDialog : Window, IModalAttentionWindow
{
    private static readonly PathToIconConverter IconConv = new();
    private DateTime _lastAttentionTime = DateTime.MinValue;

    /// <summary>
    /// Pulses the dialog when the user clicks the dimmed owner behind it, so the
    /// click reads as "answer me first" instead of doing nothing.
    /// </summary>
    public void TriggerAttention() =>
        ModalAttentionHelper.Trigger(this, OuterBorder, WindowScale, WindowGlow, ref _lastAttentionTime);

    public ConfirmDialog(string appName, string appPath)
    {
        InitializeComponent();
        CyberWallWindowChrome.Apply(this, 12);
        Icon = AppIconHelper.CreateShieldImageSource(64);
        Title = Strings.T("WindowConfirm");

        AppTitleLbl.Text = string.IsNullOrWhiteSpace(appName) ? System.IO.Path.GetFileNameWithoutExtension(appPath) : appName;
        MessageLbl.Text = Strings.T("RemoveRuleConfirm");
        OkTextLbl.Text = Strings.T("Ok");
        CancelTextLbl.Text = Strings.T("Cancel");

        var icon = IconConv.Convert(appPath, typeof(ImageSource), null!, null!) as ImageSource;
        if (icon != null)
        {
            AppIconImg.Source = icon;
            AppIconImg.Visibility = Visibility.Visible;
            TrashPath.Visibility = Visibility.Collapsed;
            AlertPath.Visibility = Visibility.Collapsed;
            CheckPath.Visibility = Visibility.Collapsed;
        }
        else
        {
            AppIconImg.Visibility = Visibility.Collapsed;
            TrashPath.Visibility = Visibility.Visible;
            AlertPath.Visibility = Visibility.Collapsed;
            CheckPath.Visibility = Visibility.Collapsed;
        }
    }

    public ConfirmDialog(string title, string message, string okText = "", string? cancelText = null, ConfirmIconType iconType = ConfirmIconType.Default)
    {
        InitializeComponent();
        CyberWallWindowChrome.Apply(this, 12);
        Icon = AppIconHelper.CreateShieldImageSource(64);
        Title = Strings.T("WindowConfirm");

        AppTitleLbl.Text = title;
        MessageLbl.Text = message;
        OkTextLbl.Text = string.IsNullOrWhiteSpace(okText) ? Strings.T("Ok") : okText;

        if (string.IsNullOrWhiteSpace(cancelText))
        {
            CancelBtn.Visibility = Visibility.Collapsed;
            // A single-button notice has nothing to dismiss to, so the corner X
            // would only offer a second way to press OK.
            CloseBtn.Visibility = Visibility.Collapsed;
        }
        else
        {
            CancelTextLbl.Text = cancelText;
            CancelBtn.Visibility = Visibility.Visible;
        }

        AppIconImg.Visibility = Visibility.Collapsed;
        TrashPath.Visibility = Visibility.Collapsed;
        AlertPath.Visibility = Visibility.Collapsed;
        CheckPath.Visibility = Visibility.Collapsed;
        InfoPath.Visibility = Visibility.Collapsed;

        switch (ResolveIcon(iconType))
        {
            case ConfirmIconType.Check:
                CheckPath.Visibility = Visibility.Visible;
                break;
            case ConfirmIconType.Trash:
                TrashPath.Visibility = Visibility.Visible;
                break;
            case ConfirmIconType.Info:
                InfoPath.Visibility = Visibility.Visible;
                break;
            default:
                AlertPath.Visibility = Visibility.Visible;
                break;
        }
    }

    /// <summary>
    /// The caller names the glyph. The dialog used to guess it from the wording
    /// in two languages ("Clear", "Limpiar", "success", "up to date"), so the
    /// same action showed a trash can in English and a warning triangle in
    /// German. Wording never decides which icon ships: a neutral prompt is a
    /// warning, and anything else has to say so explicitly.
    /// </summary>
    internal static ConfirmIconType ResolveIcon(ConfirmIconType requested) => requested switch
    {
        ConfirmIconType.Check => ConfirmIconType.Check,
        ConfirmIconType.Trash => ConfirmIconType.Trash,
        ConfirmIconType.Info => ConfirmIconType.Info,
        _ => ConfirmIconType.Warning,
    };

    public static bool Show(Window? owner, string title, string message, string okText, string? cancelText = null, ConfirmIconType iconType = ConfirmIconType.Default)
    {
        var dlg = new ConfirmDialog(title, message, okText, cancelText, iconType);
        if (owner != null) dlg.Owner = owner;
        return ModalBackdrop.ShowModal(dlg, dlg.TriggerAttention, suppressBeep: false) == true;
    }

    private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        // A press on the close button must not start a drag.
        if (e.OriginalSource is DependencyObject source && FindVisualParent<System.Windows.Controls.Primitives.ButtonBase>(source) != null)
            return;
        if (e.ButtonState == MouseButtonState.Pressed)
        {
            DragMove();
        }
    }

    private static T? FindVisualParent<T>(DependencyObject? source) where T : DependencyObject
    {
        while (source != null)
        {
            if (source is T match) return match;
            source = VisualTreeHelper.GetParent(source);
        }
        return null;
    }

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}

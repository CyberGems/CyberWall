using System.Windows;
using System.Windows.Automation;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using CyberWall.Common.I18n;

namespace CyberWall.UI.Controls;

/// <summary>
/// Titlebar notice announcing an available update, the same control CyberManager carries.
/// It stays collapsed until a check reports a newer version, then shows a single down-arrow
/// icon button that matches the neighbouring titlebar controls in size and radius. The version
/// lives in the tooltip and the accessible name; the control never expands a label, so it
/// cannot push its neighbours around on hover.
/// </summary>
public partial class UpdateAvailableButton : System.Windows.Controls.UserControl
{
    private static readonly Duration ZoomDuration = new(TimeSpan.FromMilliseconds(200));

    private string? _versionLabel;

    public static readonly DependencyProperty ButtonSizeProperty =
        DependencyProperty.Register(
            nameof(ButtonSize),
            typeof(double),
            typeof(UpdateAvailableButton),
            new PropertyMetadata(36.0, OnButtonSizeChanged));

    /// <summary>Raised when the user asks to act on the available update.</summary>
    public event EventHandler? UpdateRequested;

    public UpdateAvailableButton()
    {
        InitializeComponent();
        ApplyMetrics();
    }

    /// <summary>
    /// Size of the square button. Each host passes the size of its own icon buttons instead of
    /// the control picking one, which is how it can serve a full titlebar and a compact bar.
    /// </summary>
    public double ButtonSize
    {
        get => (double)GetValue(ButtonSizeProperty);
        set => SetValue(ButtonSizeProperty, value);
    }

    private static void OnButtonSizeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is UpdateAvailableButton button) button.ApplyMetrics();
    }

    private void ApplyMetrics()
    {
        if (IconButton is null) return;

        var size = Math.Max(20.0, ButtonSize);
        IconButton.Width = size;
        IconButton.Height = size;
    }

    internal void SetUpdate(string? version)
    {
        _versionLabel = version;
        ApplyLabel();
    }

    /// <summary>Re-applies the localised label and tooltip after a language switch.</summary>
    public void ApplyLanguage() => ApplyLabel();

    private void ApplyLabel()
    {
        if (string.IsNullOrEmpty(_versionLabel))
        {
            Visibility = Visibility.Collapsed;
            ToolTip = null;
            ResetVisuals();
            return;
        }

        // One catalog key renders the whole sentence, and the same string is the tooltip,
        // the accessible name and the shortcut chip, so the three can never drift apart.
        var announcement = Strings.T("UpdateAvailableTitleBar", _versionLabel);
        ToolTip = HotkeyToolTipContent.WithShortcut(announcement, KeyboardShortcuts.Update);
        AutomationProperties.SetName(IconButton, announcement);
        AutomationProperties.SetAcceleratorKey(IconButton, KeyboardShortcuts.Update);
        Visibility = Visibility.Visible;
    }

    /// <summary>Returns the icon to its resting state so a reappearing notice starts unzoomed.</summary>
    private void ResetVisuals() => AnimateZoom(1.0);

    private void IconButton_MouseEnter(object sender, System.Windows.Input.MouseEventArgs e) => AnimateZoom(1.1);

    private void IconButton_MouseLeave(object sender, System.Windows.Input.MouseEventArgs e) => AnimateZoom(1.0);

    /// <summary>
    /// The whole hover answer is a small zoom on the glyph, the suite's language for this
    /// control. Animating the ScaleTransform instead of the layout keeps the button's box and
    /// its neighbours exactly where they were.
    /// </summary>
    private void AnimateZoom(double scale)
    {
        if (IconButton.Template?.FindName("ArrowIcon", IconButton) is not Path arrow) return;
        if (arrow.RenderTransform is not ScaleTransform transform) return;

        if (!SystemParameters.ClientAreaAnimation)
        {
            transform.ScaleX = scale;
            transform.ScaleY = scale;
            return;
        }

        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        transform.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(scale, ZoomDuration) { EasingFunction = ease });
        transform.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(scale, ZoomDuration) { EasingFunction = ease });
    }

    private void IconButton_Click(object sender, RoutedEventArgs e) =>
        UpdateRequested?.Invoke(this, EventArgs.Empty);
}

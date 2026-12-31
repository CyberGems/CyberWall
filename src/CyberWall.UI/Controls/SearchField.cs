using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace CyberWall.UI.Controls;

/// <summary>
/// Container chrome for search fields, following the suite pattern that
/// CyberTray introduced. The container owns the focus state: on hover and on
/// focus its border and surface tint toward the accent, focus adds a 1px inset
/// highlight along the top and a 2px gradient underline that opens from the
/// centre. The TextBox inside stays transparent and draws no outline of its
/// own, so the underline is the visible focus indicator and keyboard focus
/// stays readable.
/// </summary>
/// <remarks>
/// The template lives in <c>App.xaml</c>. Every tint is a separate layer whose
/// opacity is animated here, so the colours follow the live theme and accent
/// tint through DynamicResource while the 300 ms ease-out transition matches
/// the suite. When the system asks for reduced motion
/// (<see cref="SystemParameters.ClientAreaAnimation"/> is off) the states swap
/// without animating.
/// </remarks>
public class SearchField : ContentControl
{
    private static readonly TimeSpan Transition = TimeSpan.FromMilliseconds(300);

    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(SearchField),
            new FrameworkPropertyMetadata(new CornerRadius(10)));

    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    private Border? _hoverBorder;
    private Border? _hoverSurface;
    private Border? _focusBorder;
    private Border? _focusSurface;
    private Border? _topHighlight;
    private FrameworkElement? _underline;
    private ScaleTransform? _underlineScale;

    public SearchField()
    {
        MouseEnter += OnPointerChanged;
        MouseLeave += OnPointerChanged;
        IsKeyboardFocusWithinChanged += OnFocusChanged;
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _hoverBorder = GetTemplateChild("HoverBorder") as Border;
        _hoverSurface = GetTemplateChild("HoverSurface") as Border;
        _focusBorder = GetTemplateChild("FocusBorder") as Border;
        _focusSurface = GetTemplateChild("FocusSurface") as Border;
        _topHighlight = GetTemplateChild("TopHighlight") as Border;
        _underline = GetTemplateChild("UnderlineTrack") as FrameworkElement;
        // The transform declared in XAML would be frozen, and a frozen one
        // cannot be animated; the code-owned instance scales from the centre
        // (RenderTransformOrigin lives in the template).
        _underlineScale = _underline is null ? null : new ScaleTransform(0, 1);
        if (_underline is not null) _underline.RenderTransform = _underlineScale;
        UpdateState(animate: false);
    }

    private void OnPointerChanged(object sender, System.Windows.Input.MouseEventArgs e) => UpdateState(animate: true);

    private void OnFocusChanged(object sender, DependencyPropertyChangedEventArgs e) => UpdateState(animate: true);

    private void UpdateState(bool animate)
    {
        var focused = IsKeyboardFocusWithin;
        // Focus owns the field while it is active, so the hover veil steps
        // aside instead of stacking on top of the focus veil.
        var hovered = IsMouseOver && !focused;
        var duration = animate && SystemParameters.ClientAreaAnimation ? Transition : TimeSpan.Zero;

        Fade(_hoverBorder, hovered ? 0.30 : 0, duration);
        Fade(_hoverSurface, hovered ? 0.04 : 0, duration);
        Fade(_focusBorder, focused ? 0.42 : 0, duration);
        Fade(_focusSurface, focused ? 0.06 : 0, duration);
        Fade(_topHighlight, focused ? 0.14 : 0, duration);
        Fade(_underline, focused ? 1 : 0, duration);
        if (_underlineScale is not null)
            Scale(_underlineScale, focused ? 1 : 0, duration);
    }

    private static void Fade(UIElement? element, double target, TimeSpan duration)
    {
        if (element is null) return;
        if (duration == TimeSpan.Zero)
        {
            element.BeginAnimation(OpacityProperty, null);
            element.Opacity = target;
            return;
        }
        element.BeginAnimation(OpacityProperty, new DoubleAnimation(target, duration)
        {
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut },
        });
    }

    private static void Scale(ScaleTransform transform, double target, TimeSpan duration)
    {
        if (duration == TimeSpan.Zero)
        {
            transform.BeginAnimation(ScaleTransform.ScaleXProperty, null);
            transform.ScaleX = target;
            return;
        }
        transform.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(target, duration)
        {
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut },
        });
    }
}

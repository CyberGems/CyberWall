using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using CyberWall.UI.Services;
using Application = System.Windows.Application;
using MouseEventArgs = System.Windows.Input.MouseEventArgs;
using MouseEventHandler = System.Windows.Input.MouseEventHandler;
using ToolTip = System.Windows.Controls.ToolTip;

namespace CyberWall.UI.Controls;

/// <summary>
/// The app's single tooltip driver, installed once at startup by <see cref="Install"/>.
///
/// WPF's ToolTipService keeps the previous tooltip open while the pointer moves
/// inside the convex hull of its owner and the tooltip, restarting a short
/// promotion timer on every move, so hopping from one control to the next kept
/// showing the previous control's tooltip until the pointer stopped. That
/// heuristic lives in private WPF code and has no opt-out, so this class
/// suppresses the native tooltips and drives one shared <see cref="ToolTip"/>
/// straight from mouse enter and leave instead:
///
/// - the tooltip hides the instant the pointer leaves the owner;
/// - landing on another owner while a tooltip is showing, or within a short
///   handover window after one hid, opens the new tooltip immediately;
/// - arriving from elsewhere waits <see cref="InitialShowDelayMs"/> so a
///   tooltip does not flash when the pointer merely passes over a control;
/// - tooltips stay while the pointer rests on the owner and disappear when it
///   leaves, so no duration timer is involved.
///
/// Content comes from the element's <see cref="FrameworkElement.ToolTip"/> (the
/// same property ToolTipService reads), or from <see cref="TextProperty"/> when
/// a control sets its tooltip text in code. Both existing XAML attributes and
/// code assignments keep working unchanged.
/// </summary>
public static class HoverTip
{
    /// <summary>
    /// Tooltip text for owners that set it in code. Equivalent to
    /// <see cref="FrameworkElement.ToolTip"/> for plain strings, kept as its own
    /// property so XAML can bind it (for example to AutomationProperties.Name).
    /// </summary>
    public static readonly DependencyProperty TextProperty = DependencyProperty.RegisterAttached(
        "Text", typeof(string), typeof(HoverTip), new PropertyMetadata(null, OnTextChanged));

    public static string? GetText(DependencyObject element) => (string?)element.GetValue(TextProperty);
    public static void SetText(DependencyObject element, string? value) => element.SetValue(TextProperty, value);

    private const int InitialShowDelayMs = 200;

    /// <summary>
    /// Leaving one owner and landing on the next within this window counts as
    /// a handover: the next tooltip opens immediately instead of waiting out
    /// the initial delay, which keeps a hop across neighbouring controls
    /// seamless without making tooltips flash when the pointer merely passes
    /// over something.
    /// </summary>
    private const int HandoverWindowMs = 600;

    private const double Gap = 4;

    private static bool _installed;
    private static ToolTip? _tip;
    private static DispatcherTimer? _showTimer;
    private static FrameworkElement? _pending;
    private static FrameworkElement? _shown;
    private static FrameworkElement? _hookedOwner;
    private static Window? _hookedWindow;
    private static long _lastHiddenTick;

    /// <summary>
    /// Hooks tooltips for the whole process: every mouse enter and leave, and
    /// the native ToolTipOpening event so WPF's own tooltip service never shows
    /// a second tooltip. Safe to call more than once.
    /// </summary>
    public static void Install()
    {
        if (_installed) return;
        _installed = true;

        EventManager.RegisterClassHandler(typeof(UIElement), Mouse.MouseEnterEvent,
            new MouseEventHandler(OnAnyMouseEnter), true);
        EventManager.RegisterClassHandler(typeof(UIElement), Mouse.MouseLeaveEvent,
            new MouseEventHandler(OnAnyMouseLeave), true);

        // PopupControlService opens its tooltip only when ToolTipOpening is left
        // unhandled, so marking it handled retires the native tooltip for every
        // owner without touching each one.
        EventManager.RegisterClassHandler(typeof(FrameworkElement), ToolTipService.ToolTipOpeningEvent,
            new ToolTipEventHandler(OnAnyToolTipOpening), true);
    }

    private static void OnAnyToolTipOpening(object sender, ToolTipEventArgs e) => e.Handled = true;

    private static void OnTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not FrameworkElement element) return;
        if (!ReferenceEquals(_shown, element)) return;

        var text = e.NewValue as string;
        if (string.IsNullOrEmpty(text)) Hide();
        else if (_tip != null) _tip.Content = text;
    }

    private static void OnAnyMouseEnter(object sender, MouseEventArgs e)
    {
        if (sender is not UIElement element || element is ToolTip) return;
        if (Resolve(element) is not { } hit) return;
        var (owner, content) = hit;

        if (ReferenceEquals(owner, _shown)) return;

        // Entering an ancestor of the tooltip's current owner (mouse moved from
        // a child with its own tooltip back onto the parent) keeps the more
        // specific tooltip; the leave path hands over when the child is left.
        if (_shown != null && IsDescendantOf(_shown, owner)) return;
        if (_pending != null && IsDescendantOf(_pending, owner)) return;

        // A new owner always wins: drop any pending show for another element.
        CancelPending();

        if (_shown != null || Environment.TickCount64 - _lastHiddenTick <= HandoverWindowMs)
        {
            Show(owner, content);
            return;
        }

        _pending = owner;
        _showTimer = new DispatcherTimer(DispatcherPriority.Normal)
        {
            Interval = TimeSpan.FromMilliseconds(InitialShowDelayMs)
        };
        _showTimer.Tick += OnShowTimerTick;
        _showTimer.Start();
    }

    private static void OnShowTimerTick(object? sender, EventArgs e)
    {
        var owner = _pending;
        CancelPending();
        if (owner == null || !owner.IsMouseOver || !owner.IsVisible) return;
        if (Resolve(owner) is { } hit && ReferenceEquals(hit.Owner, owner))
            Show(owner, hit.Content);
    }

    private static void OnAnyMouseLeave(object sender, MouseEventArgs e)
    {
        if (sender is not FrameworkElement element) return;

        if (ReferenceEquals(_pending, element)) CancelPending();
        if (!ReferenceEquals(_shown, element)) return;
        if (element.IsMouseOver) return;

        Hide();

        // Moving from a child with its own tooltip back onto its parent does
        // not raise a fresh enter on the parent, so resolve whatever is under
        // the pointer now and hand over to it immediately.
        if (Mouse.DirectlyOver is DependencyObject over && !ReferenceEquals(over, element))
        {
            if (Resolve(over) is { } next && !ReferenceEquals(next.Owner, element) && next.Owner.IsMouseOver)
                Show(next.Owner, next.Content);
        }
    }

    private static void OnShownOwnerUnloaded(object sender, RoutedEventArgs e) => Hide();

    private static void OnShownOwnerVisibilityChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (sender is UIElement { IsVisible: false }) Hide();
    }

    private static void OnWindowDeactivated(object? sender, EventArgs e) => Hide();

    private static void CancelPending()
    {
        _showTimer?.Stop();
        _showTimer = null;
        _pending = null;
    }

    private static void Show(FrameworkElement owner, object content)
    {
        CancelPending();
        if (!owner.IsVisible || PresentationSource.FromVisual(owner) == null) return;

        var tip = EnsureTip();
        var ownerChanged = !ReferenceEquals(_shown, owner);
        if (tip.IsOpen && ownerChanged) tip.IsOpen = false;

        if (ownerChanged)
        {
            UnhookOwner();
            _shown = owner;
            _hookedOwner = owner;
            owner.Unloaded += OnShownOwnerUnloaded;
            owner.IsVisibleChanged += OnShownOwnerVisibilityChanged;
        }

        tip.Content = content;
        tip.PlacementTarget = owner;
        tip.Placement = PlacementMode.Bottom;
        tip.HorizontalOffset = 0;
        tip.VerticalOffset = Gap;
        if (!tip.IsOpen) tip.IsOpen = true;

        HookWindow(Window.GetWindow(owner));
    }

    private static void Hide()
    {
        CancelPending();
        if (_shown == null) return;

        _lastHiddenTick = Environment.TickCount64;
        _shown = null;
        if (_tip != null) _tip.IsOpen = false;
        UnhookOwner();
        UnhookWindow();
    }

    private static ToolTip EnsureTip()
    {
        if (_tip != null) return _tip;

        _tip = new ToolTip();
        // The shared instance is created in code, outside any resource scope,
        // so pick up the app's implicit ToolTip style explicitly.
        if (Application.Current?.TryFindResource(typeof(ToolTip)) is Style style)
            _tip.Style = style;
        return _tip;
    }

    private static void HookWindow(Window? window)
    {
        if (ReferenceEquals(_hookedWindow, window)) return;
        UnhookWindow();
        _hookedWindow = window;
        if (_hookedWindow != null)
            _hookedWindow.Deactivated += OnWindowDeactivated;
    }

    private static void UnhookWindow()
    {
        if (_hookedWindow == null) return;
        _hookedWindow.Deactivated -= OnWindowDeactivated;
        _hookedWindow = null;
    }

    private static void UnhookOwner()
    {
        if (_hookedOwner == null) return;
        _hookedOwner.Unloaded -= OnShownOwnerUnloaded;
        _hookedOwner.IsVisibleChanged -= OnShownOwnerVisibilityChanged;
        _hookedOwner = null;
    }

    /// <summary>
    /// Walks from <paramref name="source"/> up through its ancestors and
    /// returns the first element that carries a tooltip, with the content to
    /// show. Elements that WPF would skip (disabled without ShowOnDisabled, a
    /// tooltip service disabled on the owner, or a TrimmedToolTip whose text is
    /// fully visible) are passed over so an ancestor's tooltip can still apply.
    /// </summary>
    private static (FrameworkElement Owner, object Content)? Resolve(DependencyObject? source)
    {
        var current = source;
        for (var guard = 0; current != null && guard < 256; guard++)
        {
            if (current is FrameworkElement element && element is not ToolTip)
            {
                var content = ContentOf(element);
                if (content != null && IsTooltipAllowed(element))
                    return (element, content);
            }
            current = ParentOf(current);
        }
        return null;
    }

    private static object? ContentOf(FrameworkElement element)
    {
        var text = GetText(element);
        if (!string.IsNullOrEmpty(text)) return text;

        // FrameworkElement.ToolTip and ToolTipService.ToolTip are the same
        // dependency property, so this covers both XAML and code assignments.
        var content = element.ToolTip;
        if (content is ToolTip tip) content = tip.Content;
        if (content is string s) return s.Length > 0 ? s : null;
        return content;
    }

    private static bool IsTooltipAllowed(FrameworkElement owner)
    {
        if (!ToolTipService.GetIsEnabled(owner)) return false;
        if (!owner.IsEnabled && !ToolTipService.GetShowOnDisabled(owner)) return false;
        if (TrimmedToolTip.GetEnable(owner) && owner is TextBlock tb && !TrimmedToolTip.IsTextTrimmed(tb))
            return false;
        return true;
    }

    private static bool IsDescendantOf(DependencyObject? node, DependencyObject ancestor)
    {
        var current = node;
        for (var guard = 0; current != null && guard < 256; guard++)
        {
            if (ReferenceEquals(current, ancestor)) return true;
            current = ParentOf(current);
        }
        return false;
    }

    private static DependencyObject? ParentOf(DependencyObject node) =>
        VisualTreeWalk.GetParent(node) ?? LogicalTreeHelper.GetParent(node);
}

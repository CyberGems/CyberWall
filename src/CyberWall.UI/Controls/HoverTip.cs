using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using MouseEventArgs = System.Windows.Input.MouseEventArgs;
using ToolTip = System.Windows.Controls.ToolTip;
using Application = System.Windows.Application;

namespace CyberWall.UI.Controls;

/// <summary>
/// A tooltip that hands over the instant hover lands on another owner and
/// hides the instant the pointer leaves the current one.
///
/// WPF's own ToolTipService keeps the previous tooltip open while the pointer
/// moves inside the convex hull of its owner and the tooltip, restarting a
/// short promotion timer on every move, so hopping across the chart's time
/// segments pinned the previous segment's tooltip until the pointer stopped.
/// That heuristic lives in private WPF code and has no opt-out, so these
/// owners drive one shared ToolTip directly from mouse enter and leave.
/// </summary>
public static class HoverTip
{
    /// <summary>The text shown while the pointer rests on the element.</summary>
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

    private static ToolTip? _tip;
    private static DispatcherTimer? _showTimer;
    private static FrameworkElement? _pending;
    private static FrameworkElement? _shown;
    private static Window? _hookedWindow;
    private static long _lastHiddenTick;

    private static void OnTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not FrameworkElement element) return;

        element.MouseEnter -= OnOwnerEnter;
        element.MouseLeave -= OnOwnerLeave;
        element.Unloaded -= OnOwnerUnloaded;

        var text = e.NewValue as string;
        var hasText = !string.IsNullOrEmpty(text);
        if (hasText)
        {
            element.MouseEnter += OnOwnerEnter;
            element.MouseLeave += OnOwnerLeave;
            element.Unloaded += OnOwnerUnloaded;
        }

        if (ReferenceEquals(_shown, element))
        {
            if (hasText && _tip != null) _tip.Content = text;
            else Hide();
        }
        else if (!hasText && ReferenceEquals(_pending, element))
        {
            CancelPending();
        }
    }

    private static void OnOwnerEnter(object sender, MouseEventArgs e)
    {
        if (sender is not FrameworkElement owner || string.IsNullOrEmpty(GetText(owner))) return;
        if (ReferenceEquals(_shown, owner)) return;

        // A new owner always wins: drop any pending show for another element.
        CancelPending();

        if (_shown != null || Environment.TickCount64 - _lastHiddenTick <= HandoverWindowMs)
        {
            Show(owner);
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
        if (owner != null && owner.IsMouseOver && owner.IsVisible)
            Show(owner);
    }

    private static void OnOwnerLeave(object sender, MouseEventArgs e)
    {
        if (sender is not FrameworkElement owner) return;
        if (ReferenceEquals(_pending, owner)) CancelPending();
        if (ReferenceEquals(_shown, owner)) Hide();
    }

    private static void OnOwnerUnloaded(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement owner) return;
        if (ReferenceEquals(_pending, owner)) CancelPending();
        if (ReferenceEquals(_shown, owner)) Hide();
    }

    private static void OnWindowDeactivated(object? sender, EventArgs e) => Hide();

    private static void CancelPending()
    {
        _showTimer?.Stop();
        _showTimer = null;
        _pending = null;
    }

    private static void Show(FrameworkElement owner)
    {
        CancelPending();
        var tip = EnsureTip();
        _shown = owner;
        tip.Content = GetText(owner);
        tip.PlacementTarget = owner;
        tip.Placement = PlacementMode.Bottom;
        tip.HorizontalOffset = 0;
        tip.VerticalOffset = Gap;
        tip.IsOpen = true;
        HookWindow(Window.GetWindow(owner));
    }

    private static void Hide()
    {
        _lastHiddenTick = Environment.TickCount64;
        _shown = null;
        if (_tip != null) _tip.IsOpen = false;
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
}

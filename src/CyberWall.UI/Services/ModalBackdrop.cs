using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using MediaBrushes = System.Windows.Media.Brushes;
using MediaColor = System.Windows.Media.Color;

namespace CyberWall.UI.Services;

/// <summary>
/// The dimmed backdrop the dialogs float on, like the modal veils in the other
/// suite apps: the owner window goes dark behind the dialog instead of competing
/// with it at full contrast. The veil is a borderless owned window over the owner
/// with a translucent dim, shown together with the modal dialog and closed when
/// it closes. It uses no DWM acrylic: that forced a full-area DWM blur pass whose
/// first frame stalled the dialog by a visible beat, while a plain translucent
/// layer composites for free. The frosted look comes from a WPF blur and fade on
/// the owner content, the same effect as the CyberManager About modal.
/// </summary>
public static class ModalBackdrop
{
    private static readonly Dictionary<UIElement, VeilState> Veils = new();

    /// <summary>Shows the dialog over its backdrop; returns the dialog result.</summary>
    public static bool? ShowModal(Window dialog) =>
        ShowModalCore(dialog, onOutsideClick: null, suppressBeep: true);

    /// <summary>
    /// Shows the dialog over its backdrop and dismisses it when the user clicks
    /// the owner behind it. The click is swallowed so it cannot reach the owner.
    /// </summary>
    public static bool? ShowModal(Window dialog, Action onOutsideClick, bool suppressBeep = true) =>
        ShowModalCore(dialog, onOutsideClick, suppressBeep);

    private static bool? ShowModalCore(Window dialog, Action? onOutsideClick, bool suppressBeep)
    {
        ModalOutsideClick? outsideClick = null;
        IDisposable? veil = null;
        var shown = false;

        // The backdrop must exist before ShowDialog: ShowDialog disables every
        // other window on the thread, including this veil, so a click on it can
        // never activate or raise it above the modal. It starts fully transparent
        // and becomes visible in the dialog's Loaded event together with the blur,
        // so the effect never shows alone before the modal appears.
        var backdrop = CreateFor(dialog);
        if (backdrop is not null) backdrop.Opacity = 0;

        void OnLoaded(object? sender, RoutedEventArgs e)
        {
            if (shown) return;
            shown = true;
            dialog.Loaded -= OnLoaded;
            veil = BlurOwner(dialog.Owner);
            if (backdrop is not null) backdrop.Opacity = 1;
        }

        dialog.Loaded += OnLoaded;
        try
        {
            backdrop?.Show();
            if (onOutsideClick is not null)
            {
                var surfaces = new List<Window>();
                if (dialog.Owner is { } owner) surfaces.Add(owner);
                if (backdrop is not null) surfaces.Add(backdrop);
                outsideClick = new ModalOutsideClick(dialog, onOutsideClick, suppressBeep, surfaces.ToArray());
            }
            return dialog.ShowDialog();
        }
        finally
        {
            dialog.Loaded -= OnLoaded;
            outsideClick?.Dispose();
            backdrop?.Close();
            veil?.Dispose();
        }
    }

    /// <summary>
    /// Veils the owner with the dim backdrop while a modeless dialog is open and
    /// lifts the veil when the dialog closes. Used by windows that cannot block
    /// their owner, such as the first-run onboarding. The frosted blur is kept
    /// for modal dialogs only, so this path never touches the owner content.
    /// </summary>
    public static void ShowModeless(Window dialog)
    {
        var backdrop = CreateFor(dialog);
        if (backdrop is null) return;
        dialog.Closed += (_, _) => backdrop.Close();
        backdrop.Show();
    }

    /// <summary>
    /// Blurs and fades the owner content while a modal dialog is open, the same
    /// translucent frosted look as the CyberManager About modal: a WPF blur on
    /// the owner surface instead of a DWM acrylic pass, which avoids the first
    /// frame stall. Only visible owners are veiled, and nested dialogs share a
    /// per-surface depth count so the previous effect and opacity return only
    /// after the last modal over that owner closes.
    /// </summary>
    internal static IDisposable? BlurOwner(Window? owner)
    {
        if (owner is not { IsVisible: true, WindowState: not WindowState.Minimized }) return null;
        if (owner.Content is not UIElement surface) return null;

        if (!Veils.TryGetValue(surface, out var state))
        {
            state = new VeilState(surface, surface.Effect, surface.Opacity);
            Veils.Add(surface, state);
            surface.SetCurrentValue(UIElement.EffectProperty, new BlurEffect { Radius = 4 });
            surface.SetCurrentValue(UIElement.OpacityProperty, 0.55);
        }
        state.Depth++;
        return new VeilLease(state);
    }

    private static void Release(VeilState state)
    {
        if (state.Depth <= 0) return;
        if (--state.Depth > 0) return;
        Veils.Remove(state.Surface);
        state.Surface.SetCurrentValue(UIElement.EffectProperty, state.Effect);
        state.Surface.SetCurrentValue(UIElement.OpacityProperty, state.Opacity);
    }

    private sealed class VeilState(UIElement surface, Effect? effect, double opacity)
    {
        public UIElement Surface { get; } = surface;
        public Effect? Effect { get; } = effect;
        public double Opacity { get; } = opacity;
        public int Depth { get; set; }
    }

    private sealed class VeilLease(VeilState state) : IDisposable
    {
        private bool _disposed;

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            Release(state);
        }
    }

    private static Window? CreateFor(Window dialog) =>
        dialog.Owner is { IsVisible: true, WindowState: not WindowState.Minimized } owner
            ? CreateBackdrop(owner)
            : null;

    internal static Window CreateBackdrop(Window owner)
    {
        var bounds = owner.WindowState == WindowState.Maximized
            ? new Rect(SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenTop,
                SystemParameters.VirtualScreenWidth, SystemParameters.VirtualScreenHeight)
            : new Rect(owner.Left, owner.Top, owner.Width, owner.Height);

        // Without blur the dim itself carries the veil, so it sits a step deeper
        // than an acrylic version would. Dark faces take more of it than the
        // light face, whose paper is already pale.
        var dimAlpha = ThemeManager.IsDarkTheme ? 0.58 : 0.42;
        var backdrop = new Window
        {
            Owner = owner,
            Left = bounds.Left,
            Top = bounds.Top,
            Width = bounds.Width,
            Height = bounds.Height,
            WindowStyle = WindowStyle.None,
            ResizeMode = ResizeMode.NoResize,
            AllowsTransparency = true,
            Background = MediaBrushes.Transparent,
            ShowActivated = false,
            ShowInTaskbar = false,
            Topmost = false,
            IsHitTestVisible = false,
            Content = new Border
            {
                Background = new SolidColorBrush(MediaColor.FromArgb((byte)Math.Round(dimAlpha * 255), 0, 0, 0)),
                IsHitTestVisible = false
            }
        };
        return backdrop;
    }
}

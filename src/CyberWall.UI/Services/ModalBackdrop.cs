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
/// with a translucent dim, shown just before the modal dialog and closed when it
/// closes. It uses no DWM acrylic: that forced a full-area DWM blur pass whose
/// first frame stalled the dialog by a visible beat, while a plain translucent
/// layer composites for free. The frosted look comes from a WPF blur and fade on
/// the owner content, the same effect as the CyberManager About modal.
/// </summary>
public static class ModalBackdrop
{
    /// <summary>Shows the dialog over its backdrop; returns the dialog result.</summary>
    public static bool? ShowModal(Window dialog)
    {
        var backdrop = CreateFor(dialog);
        using var veil = BlurOwner(dialog.Owner);
        try
        {
            backdrop?.Show();
            return dialog.ShowDialog();
        }
        finally
        {
            backdrop?.Close();
        }
    }

    /// <summary>
    /// Shows the dialog over its backdrop and dismisses it when the user clicks
    /// the owner behind it. The click is swallowed so it cannot reach the owner.
    /// </summary>
    public static bool? ShowModal(Window dialog, Action onOutsideClick, bool suppressBeep = true)
    {
        var backdrop = CreateFor(dialog);
        using var veil = BlurOwner(dialog.Owner);
        try
        {
            backdrop?.Show();
            var surfaces = new List<Window>();
            if (dialog.Owner is { } owner) surfaces.Add(owner);
            if (backdrop is not null) surfaces.Add(backdrop);
            using var outsideClick = new ModalOutsideClick(dialog, onOutsideClick, suppressBeep, surfaces.ToArray());
            return dialog.ShowDialog();
        }
        finally
        {
            backdrop?.Close();
        }
    }

    /// <summary>
    /// Veils the owner while a modeless dialog is open and lifts the veil when the
    /// dialog closes. Used by windows that cannot block their owner, such as the
    /// first-run onboarding, which still should not compete with it at full contrast.
    /// </summary>
    public static void ShowModeless(Window dialog)
    {
        var backdrop = CreateFor(dialog);
        if (backdrop is null) return;
        var veil = BlurOwner(dialog.Owner);
        dialog.Closed += (_, _) =>
        {
            veil?.Dispose();
            backdrop.Close();
        };
        backdrop.Show();
    }

    /// <summary>
    /// Blurs and fades the owner content while the dialog is open, the same
    /// translucent frosted look as the CyberManager About modal: a WPF blur on
    /// the owner surface instead of a DWM acrylic pass, which avoids the first
    /// frame stall. The previous effect and opacity return when the dialog closes.
    /// </summary>
    internal static IDisposable? BlurOwner(Window? owner)
    {
        if (owner?.Content is not UIElement surface) return null;
        var previousEffect = surface.Effect;
        var previousOpacity = surface.Opacity;
        surface.SetCurrentValue(UIElement.EffectProperty, new BlurEffect { Radius = 4 });
        surface.SetCurrentValue(UIElement.OpacityProperty, 0.55);
        return new OwnerVeil(surface, previousEffect, previousOpacity);
    }

    private sealed class OwnerVeil(UIElement surface, Effect? effect, double opacity) : IDisposable
    {
        private bool _disposed;

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            surface.SetCurrentValue(UIElement.EffectProperty, effect);
            surface.SetCurrentValue(UIElement.OpacityProperty, opacity);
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

using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using MediaBrushes = System.Windows.Media.Brushes;
using MediaColor = System.Windows.Media.Color;

namespace CyberWall.UI.Services;

/// <summary>
/// The dimmed backdrop the dialogs float on, like the modal veils in the other
/// suite apps: the owner window goes dark behind the dialog instead of competing
/// with it at full contrast. The veil is a borderless owned window over the owner
/// with a translucent dim, shown just before the modal dialog and closed when it
/// closes. It is deliberately dim-only, with no DWM acrylic: blurring the whole
/// owner window forced a full-area DWM blur pass whose first frame stalled the
/// dialog by a visible beat, while a plain translucent layer composites for free.
/// </summary>
public static class ModalBackdrop
{
    /// <summary>Shows the dialog over its backdrop; returns the dialog result.</summary>
    public static bool? ShowModal(Window dialog)
    {
        var backdrop = CreateFor(dialog);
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
        dialog.Closed += (_, _) => backdrop.Close();
        backdrop.Show();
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

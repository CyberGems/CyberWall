#if DEBUG
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace CyberWall.UI.Services;

/// <summary>
/// Applies the suite dev marker to the tray icon in Debug builds only.
/// Amber disc (#FFB74D) with an opaque dark halo (#0B1220) in the top-left corner,
/// matching SUITE-BRANDING.md.
/// </summary>
internal static class DevTrayBadge
{
    private static readonly Color Amber = Color.FromArgb(255, 183, 77);
    private static readonly Color Halo = Color.FromArgb(11, 18, 32);

    public static Icon Apply(Icon icon)
    {
        if (icon is null) return null!;
        using var bitmap = icon.ToBitmap();
        var size = Math.Min(bitmap.Width, bitmap.Height);
        var cx = size * 0.19f;
        var cy = size * 0.19f;
        var haloDiameter = size * 0.38f;
        var dotDiameter = size * 0.25f;
        using (var g = Graphics.FromImage(bitmap))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using var haloBrush = new SolidBrush(Halo);
            using var dotBrush = new SolidBrush(Amber);
            g.FillEllipse(haloBrush, cx - haloDiameter / 2f, cy - haloDiameter / 2f, haloDiameter, haloDiameter);
            g.FillEllipse(dotBrush, cx - dotDiameter / 2f, cy - dotDiameter / 2f, dotDiameter, dotDiameter);
        }
        var handle = bitmap.GetHicon();
        try
        {
            return (Icon)Icon.FromHandle(handle).Clone();
        }
        finally
        {
            DestroyIcon(handle);
        }
    }

    [DllImport("user32.dll")]
    private static extern bool DestroyIcon(IntPtr hIcon);
}
#endif

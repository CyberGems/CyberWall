using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Media.Imaging;
using Color = System.Drawing.Color;
using Pen = System.Drawing.Pen;
using PixelFormat = System.Drawing.Imaging.PixelFormat;
using WpfImageSource = System.Windows.Media.ImageSource;

namespace CyberWall.UI.Services;

public static class AppIconHelper
{
    private static readonly Dictionary<int, Icon> ColoredIcons = new();
    private static readonly Dictionary<int, Icon> MutedIcons = new();
    private static WpfImageSource? _cachedImageSource;
    private static readonly Dictionary<(int Size, int Warning, int Background), Icon> LimitedIcons = new();
    private static readonly Uri OriginalIconUri = new("pack://application:,,,/CyberWall;component/Assets/CyberWall.ico", UriKind.Absolute);

    public static Icon CreateLimitedShieldIcon(int size = 32)
    {
        var palette = ThemeManager.Get(Common.Settings.AppTheme.CyberWall);
        Color ThemeColor(string key, string fallback) =>
            System.Windows.Application.Current?.TryFindResource(key) is System.Windows.Media.SolidColorBrush brush
                ? Color.FromArgb(brush.Color.A, brush.Color.R, brush.Color.G, brush.Color.B)
                : ColorTranslator.FromHtml(fallback);
        var warning = ThemeColor("BadgeWarnFgBrush", palette.BadgeWarnFg);
        var background = ThemeColor("BgBrush", palette.Bg);
        var key = (size, warning.ToArgb(), background.ToArgb());
        if (LimitedIcons.TryGetValue(key, out var cached)) return cached;

        using var bitmap = CreateMutedBitmap(size);
        using (var graphics = Graphics.FromImage(bitmap))
        using (var fill = new SolidBrush(warning))
        using (var outline = new Pen(background, Math.Max(1, size / 16f)))
        using (var glyph = new Pen(background, Math.Max(1, size / 16f)))
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var badge = new RectangleF(size * .48f, size * .48f, size * .49f, size * .49f);
            graphics.FillEllipse(fill, badge);
            graphics.DrawEllipse(outline, badge);
            float center = size * .725f;
            graphics.DrawLine(glyph, center, size * .58f, center, size * .77f);
            graphics.DrawLine(glyph, center, size * .83f, center, size * .87f);
        }
        var handle = bitmap.GetHicon();
        try
        {
            var icon = (Icon)Icon.FromHandle(handle).Clone();
#if DEBUG
            var devIcon = DevTrayBadge.Apply(icon);
            icon.Dispose();
            icon = devIcon;
#endif
            LimitedIcons[key] = icon;
            return icon;
        }
        finally { DestroyIcon(handle); }
    }

    /// <summary>
    /// Taskbar overlay badge: a small disc painted with the same brush the status panel
    /// uses for the protection state. Windows draws it over the bottom-right corner of the
    /// taskbar button, so the canvas stays transparent outside the disc and the thin ring
    /// keeps it legible on both light and dark taskbars.
    /// </summary>
    public static WpfImageSource CreateStateBadgeImageSource(string brushKey, int size = 32)
    {
        var fallback = (System.Windows.Media.Color)System.Windows.Media.ColorConverter
            .ConvertFromString(ThemeManager.ActivePalette.Accent)!;
        var fill = System.Windows.Application.Current?.TryFindResource(brushKey)
            is System.Windows.Media.SolidColorBrush brush
                ? brush.Color
                : fallback;
        var ink = (System.Windows.Media.Color)System.Windows.Media.ColorConverter
            .ConvertFromString(ThemeManager.ActivePalette.Bg)!;

        var visual = new System.Windows.Media.DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            var center = size / 2.0;
            var radius = size * 0.40;
            var ring = new System.Windows.Media.Pen(
                new System.Windows.Media.SolidColorBrush(ink),
                Math.Max(1, size / 16.0));
            context.DrawEllipse(new System.Windows.Media.SolidColorBrush(fill), ring,
                new System.Windows.Point(center, center), radius, radius);
        }

        var bitmap = new System.Windows.Media.Imaging.RenderTargetBitmap(size, size, 96, 96,
            System.Windows.Media.PixelFormats.Pbgra32);
        bitmap.Render(visual);
        bitmap.Freeze();
        return bitmap;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool DestroyIcon(IntPtr hIcon);

    /// <summary>
    /// Tray icon. The muted variant keeps the original mark but drops its color, so the
    /// protection state is visible at a glance without swapping the app for a generic glyph.
    /// </summary>
    public static Icon CreateShieldIcon(int size = 32, bool muted = false)
    {
        var cache = muted ? MutedIcons : ColoredIcons;
        if (cache.TryGetValue(size, out var cached)) return cached;

        var icon = muted
            ? CreateIconBitmap(CreateMutedBitmap(size))
            : LoadOriginalIcon(size) ?? CreateIconBitmap(GenerateShieldBitmap(size));
#if DEBUG
        var devIcon = DevTrayBadge.Apply(icon);
        icon.Dispose();
        icon = devIcon;
#endif
        cache[size] = icon;
        return icon;
    }

    private static Icon CreateIconBitmap(Bitmap bitmap)
    {
        using (bitmap)
        {
            var handle = bitmap.GetHicon();
            try { return (Icon)Icon.FromHandle(handle).Clone(); }
            finally { DestroyIcon(handle); }
        }
    }

    internal static Bitmap CreateMutedBitmap(int size)
    {
        var original = LoadOriginalBitmap(size);
        if (original == null)
            return GenerateShieldBitmap(size, muted: true);

        try
        {
            if (original.PixelFormat == PixelFormat.Format32bppArgb)
                return Desaturate(original);

            using var normalized = new Bitmap(original.Width, original.Height, PixelFormat.Format32bppArgb);
            using (var graphics = Graphics.FromImage(normalized))
                graphics.DrawImageUnscaled(original, 0, 0);
            return Desaturate(normalized);
        }
        finally { original.Dispose(); }
    }

    /// <summary>
    /// Copies the pixels of the original mark with their color removed. Alpha is kept as is,
    /// so the silhouette and every anti-aliased edge stay identical to the branded icon.
    /// </summary>
    private static Bitmap Desaturate(Bitmap source)
    {
        var width = source.Width;
        var height = source.Height;
        var result = new Bitmap(width, height, PixelFormat.Format32bppArgb);
        var sourceData = source.LockBits(
            new Rectangle(0, 0, width, height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        var resultData = result.LockBits(
            new Rectangle(0, 0, width, height), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        try
        {
            var sourceBytes = new byte[sourceData.Stride * height];
            var resultBytes = new byte[resultData.Stride * height];
            Marshal.Copy(sourceData.Scan0, sourceBytes, 0, sourceBytes.Length);

            for (var row = 0; row < height; row++)
            {
                var offset = row * sourceData.Stride;
                for (var column = 0; column < width; column++, offset += 4)
                {
                    var b = sourceBytes[offset];
                    var g = sourceBytes[offset + 1];
                    var r = sourceBytes[offset + 2];
                    var a = sourceBytes[offset + 3];
                    var luminance = (byte)((299 * r + 587 * g + 114 * b) / 1000);
                    resultBytes[offset] = luminance;
                    resultBytes[offset + 1] = luminance;
                    resultBytes[offset + 2] = luminance;
                    resultBytes[offset + 3] = a;
                }
            }

            Marshal.Copy(resultBytes, 0, resultData.Scan0, resultBytes.Length);
        }
        finally
        {
            source.UnlockBits(sourceData);
            result.UnlockBits(resultData);
        }

        return result;
    }

    private static Icon? LoadOriginalIcon(int size)
    {
        try
        {
            var sri = System.Windows.Application.GetResourceStream(OriginalIconUri);
            if (sri != null)
            {
                using var stream = sri.Stream;
                return new Icon(stream, size, size);
            }
        }
        catch { }

        try
        {
            var iconPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "CyberWall.ico");
            if (File.Exists(iconPath))
                return new Icon(iconPath, size, size);
        }
        catch { }

        return null;
    }

    internal static Bitmap? LoadOriginalBitmap(int size)
    {
        try
        {
            using var icon = LoadOriginalIcon(size);
            return icon?.ToBitmap();
        }
        catch { return null; }
    }

    public static WpfImageSource CreateShieldImageSource(int size = 256)
    {
        if (_cachedImageSource != null) return _cachedImageSource;

        try
        {
            var uri = new Uri("pack://application:,,,/Assets/CyberWall.ico", UriKind.Absolute);
            var sri = System.Windows.Application.GetResourceStream(uri);
            if (sri != null)
            {
                using var stream = sri.Stream;
                var decoder = new IconBitmapDecoder(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
                var bestFrame = decoder.Frames.OrderByDescending(f => f.Width).FirstOrDefault();
                if (bestFrame != null)
                {
                    _cachedImageSource = bestFrame;
                    return bestFrame;
                }
            }
        }
        catch { }

        try
        {
            var uri = new Uri("pack://application:,,,/Assets/CyberWall.png", UriKind.Absolute);
            var bi = BitmapFrame.Create(uri, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            _cachedImageSource = bi;
            return bi;
        }
        catch { }

        using var bmp = GenerateShieldBitmap(size);
        using var ms = new MemoryStream();
        bmp.Save(ms, ImageFormat.Png);
        ms.Position = 0;

        var fallback = new BitmapImage();
        fallback.BeginInit();
        fallback.StreamSource = ms;
        fallback.CacheOption = BitmapCacheOption.OnLoad;
        fallback.EndInit();
        fallback.Freeze();

        _cachedImageSource = fallback;
        return fallback;
    }

    private static Bitmap GenerateShieldBitmap(int size, bool muted = false)
    {
        var bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bmp);

        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.Clear(Color.Transparent);

        // Draw rounded badge container
        float r = size * 0.22f;
        using var badgePath = GetRoundedRectPath(new RectangleF(0.5f, 0.5f, size - 1f, size - 1f), r);
        using var bgBrush = muted
            ? new SolidBrush(Color.FromArgb(255, 28, 32, 40)) // #1C2028
            : new SolidBrush(Color.FromArgb(255, 11, 19, 34)); // #0B1322
        using var borderPen = muted
            ? new Pen(Color.FromArgb(255, 60, 66, 78), 1.2f)
            : new Pen(Color.FromArgb(255, 30, 48, 80), 1.2f); // #1E3050
        g.FillPath(bgBrush, badgePath);
        g.DrawPath(borderPen, badgePath);

        // Draw shield
        using var shieldPath = new GraphicsPath();
        float cx = size / 2f;
        float cy = size / 2f;
        float sw = size * 0.52f;
        float sh = size * 0.58f;

        var pTop = new PointF(cx, cy - sh * 0.48f);
        var pLeft = new PointF(cx - sw * 0.48f, cy - sh * 0.32f);
        var pLeftMid = new PointF(cx - sw * 0.48f, cy + sh * 0.05f);
        var pBottom = new PointF(cx, cy + sh * 0.48f);
        var pRightMid = new PointF(cx + sw * 0.48f, cy + sh * 0.05f);
        var pRight = new PointF(cx + sw * 0.48f, cy - sh * 0.32f);

        shieldPath.AddLine(pTop, pLeft);
        shieldPath.AddLine(pLeft, pLeftMid);
        shieldPath.AddBezier(pLeftMid, new PointF(cx - sw * 0.45f, cy + sh * 0.32f), new PointF(cx - sw * 0.2f, cy + sh * 0.45f), pBottom);
        shieldPath.AddBezier(pBottom, new PointF(cx + sw * 0.2f, cy + sh * 0.45f), new PointF(cx + sw * 0.45f, cy + sh * 0.32f), pRightMid);
        shieldPath.AddLine(pRightMid, pRight);
        shieldPath.CloseFigure();

        // Fill shield with vibrant cyan gradient (#00F0FF -> #00B4D8)
        using var shieldBrush = muted
            ? new LinearGradientBrush(
                new PointF(cx, cy - sh / 2f),
                new PointF(cx, cy + sh / 2f),
                Color.FromArgb(255, 120, 128, 140),
                Color.FromArgb(255, 88, 94, 104))
            : new LinearGradientBrush(
                new PointF(cx, cy - sh / 2f),
                new PointF(cx, cy + sh / 2f),
                Color.FromArgb(255, 0, 240, 255),
                Color.FromArgb(255, 0, 160, 220));
        g.FillPath(shieldBrush, shieldPath);

        return bmp;
    }

    private static GraphicsPath GetRoundedRectPath(RectangleF rect, float radius)
    {
        var path = new GraphicsPath();
        float d = radius * 2f;
        path.AddArc(rect.X, rect.Y, d, d, 180, 90);
        path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
        path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}

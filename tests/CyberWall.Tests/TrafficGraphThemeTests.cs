using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CyberWall.Common.Settings;
using CyberWall.UI.Controls;
using CyberWall.UI.Services;

namespace CyberWall.Tests;

/// <summary>
/// The traffic graph used to paint its plot card from a hardcoded navy (#111C2E) in every
/// theme, so the Light theme showed a dark block inside a white page and the Light traffic
/// colors sat at about 3.2:1 on it. The surface now comes from the palette, and these tests
/// keep it that way.
/// </summary>
public class TrafficGraphThemeTests
{
    private static readonly AppTheme[] Themes = [AppTheme.CyberWall, AppTheme.Gray, AppTheme.Light];

    public static TheoryData<AppTheme> AllThemes()
    {
        var data = new TheoryData<AppTheme>();
        foreach (var theme in Themes) data.Add(theme);
        return data;
    }

    /// <summary>
    /// Renders an empty graph (no curves, no grid, no labels) and reads one pixel from the
    /// middle of the plot area: it has to be the theme surface, not a leftover constant.
    /// </summary>
    [Theory]
    [MemberData(nameof(AllThemes))]
    public void PlotSurfaceFollowsTheTheme(AppTheme theme)
    {
        PromptStackWindowTests.RunInSta(() =>
        {
            ThemeManager.Apply(theme);
            try
            {
                const int width = 240;
                const int height = 140;

                var graph = new TrafficGraphControl
                {
                    ThemePaintColors = true,
                    Width = width,
                    Height = height,
                    ShowGrid = false,
                    ShowTimeLabels = false,
                    ShowScaleLabels = false,
                    ShowDownload = false,
                    ShowUpload = false,
                    ShowHoverInspection = false
                };

                var host = new Border { Background = Brushes.Transparent, Child = graph };
                host.Measure(new Size(width, height));
                host.Arrange(new Rect(0, 0, width, height));
                host.UpdateLayout();

                var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
                bitmap.Render(host);

                var pixel = new byte[4];
                bitmap.CopyPixels(new Int32Rect(width / 2, height / 2, 1, 1), pixel, 4, 0);
                var painted = Color.FromRgb(pixel[2], pixel[1], pixel[0]);
                var expected = Parse(ThemeManager.Get(theme).HeaderBg);

                Assert.Equal(expected, (painted.R, painted.G, painted.B));
            }
            finally
            {
                ThemeManager.Apply(AppTheme.CyberWall);
            }
        });
    }

    /// <summary>
    /// The curves are 1.8px lines over that surface, so they need the 3:1 that WCAG asks
    /// of a non-text graphic. This is what the hardcoded card used to break in Light.
    /// </summary>
    [Theory]
    [MemberData(nameof(AllThemes))]
    public void TrafficColorsClearNonTextContrastOnTheSurface(AppTheme theme)
    {
        var palette = ThemeManager.Get(theme);
        var surface = Parse(palette.HeaderBg);

        var down = Contrast(Parse(palette.TrafficDown), surface);
        var up = Contrast(Parse(palette.TrafficUpload), surface);

        Assert.True(down >= 3.0, $"{theme}: download {palette.TrafficDown} on {palette.HeaderBg} is {down:F2}:1, below 3:1.");
        Assert.True(up >= 3.0, $"{theme}: upload {palette.TrafficUpload} on {palette.HeaderBg} is {up:F2}:1, below 3:1.");
    }

    private static (byte R, byte G, byte B) Parse(string hex) => (
        Convert.ToByte(hex.Substring(1, 2), 16),
        Convert.ToByte(hex.Substring(3, 2), 16),
        Convert.ToByte(hex.Substring(5, 2), 16));

    private static double Luminance((byte R, byte G, byte B) color)
    {
        static double Channel(byte value)
        {
            var channel = value / 255.0;
            return channel <= 0.03928 ? channel / 12.92 : Math.Pow((channel + 0.055) / 1.055, 2.4);
        }
        return 0.2126 * Channel(color.R) + 0.7152 * Channel(color.G) + 0.0722 * Channel(color.B);
    }

    private static double Contrast((byte R, byte G, byte B) a, (byte R, byte G, byte B) b)
    {
        var high = Math.Max(Luminance(a), Luminance(b));
        var low = Math.Min(Luminance(a), Luminance(b));
        return (high + 0.05) / (low + 0.05);
    }
}

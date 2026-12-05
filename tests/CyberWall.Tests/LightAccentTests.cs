using CyberWall.Common.Settings;
using CyberWall.UI.Services;

namespace CyberWall.Tests;

/// <summary>
/// The light theme took its accent from #2563EB, which read as a different
/// product beside the rest of the suite and measured 4.24:1 on its own
/// selection row. It is cyan now, and these tests keep it cyan and readable on
/// the surfaces that face paints behind text.
/// </summary>
public class LightAccentTests
{
    private static readonly (string Name, string Hex)[] LightSurfaces =
    {
        ("app background", "#F8FAFC"),
        ("card", "#FFFFFF"),
        ("raised card", "#F1F5F9"),
        ("selection", "#D7ECEF"),
    };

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

    private static double Hue((byte R, byte G, byte B) color)
    {
        var r = color.R / 255.0;
        var g = color.G / 255.0;
        var b = color.B / 255.0;
        var max = Math.Max(r, Math.Max(g, b));
        var min = Math.Min(r, Math.Min(g, b));
        var delta = max - min;
        if (delta == 0) return 0;
        double degrees;
        if (max == r) degrees = 60 * (((g - b) / delta) % 6);
        else if (max == g) degrees = 60 * ((b - r) / delta + 2);
        else degrees = 60 * ((r - g) / delta + 4);
        return degrees < 0 ? degrees + 360 : degrees;
    }

    [Fact]
    public void TheLightAccentIsCyanRatherThanBlue()
    {
        var accent = Parse(ThemeManager.Get(AppTheme.Light).Accent);
        Assert.True(
            Hue(accent) is > 180 and < 200,
            $"the light accent has hue {Hue(accent):F1}, which is not cyan");
    }

    [Fact]
    public void TheLightAccentClearsTheContrastOnEveryLightSurface()
    {
        var accent = Parse(ThemeManager.Get(AppTheme.Light).Accent);
        foreach (var (name, hex) in LightSurfaces)
        {
            var ratio = Contrast(accent, Parse(hex));
            Assert.True(ratio >= 4.5, $"the light accent is {ratio:F2}:1 on the {name}");
        }
    }

    [Fact]
    public void TheSwitchAndTheGlowFollowTheAccent()
    {
        // The switch and the glow carried their own copies of the accent, so a
        // palette change that only reached Accent would leave two blues behind.
        var light = ThemeManager.Get(AppTheme.Light);
        Assert.Equal(light.Accent, light.SwitchActive);
        Assert.Contains(light.Accent.TrimStart('#'), light.AccentGlow);
    }

    /// <summary>
    /// The allow, block and warn badges paint their foreground on their own
    /// tinted pill, not on the card, so the pill is the surface that decides.
    /// Measured now, every badge clears 4.5:1 on every face; this keeps it so
    /// while the pills are the dark or pale wash each face defines.
    /// </summary>
    [Theory]
    [InlineData(AppTheme.CyberWall)]
    [InlineData(AppTheme.Gray)]
    [InlineData(AppTheme.Light)]
    public void TheBadgesReadOnTheirOwnPill(AppTheme theme)
    {
        var palette = ThemeManager.Get(theme);
        var badges = new[]
        {
            ("allow", palette.BadgeAllowFg, palette.BadgeAllowBg),
            ("block", palette.BadgeBlockFg, palette.BadgeBlockBg),
            ("warn", palette.BadgeWarnFg, palette.BadgeWarnBg),
        };

        foreach (var (name, fg, bg) in badges)
        {
            var ratio = Contrast(Parse(fg), Parse(bg));
            Assert.True(ratio >= 4.5, $"the {name} badge on {theme} is {ratio:F2}:1");
        }
    }
}

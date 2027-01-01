using CyberWall.Common.Settings;
using CyberWall.UI.Services;

namespace CyberWall.Tests;

/// <summary>
/// Measures every accent tint on the three faces it can be painted on.
///
/// The accent is read as text in 44 places and used as a fill in 7, so it has
/// to work in both roles. The signature neon cyan already did; the gray face's
/// indigo did not, at 3.26:1 as text. These tests keep every tint readable on
/// its own face, in both roles.
/// </summary>
public class AccentTintTests
{
    private static readonly string[] DarkSurfaces =
    {
        "#0B0E14", "#141822", "#1A202D", "#1E283B", "#181E2B", "#101520",
    };

    private static readonly string[] GraySurfaces =
    {
        "#121214", "#1A1A1E", "#222228", "#282834", "#222229", "#16161A",
    };

    private static readonly string[] LightSurfaces =
    {
        "#F8FAFC", "#FFFFFF", "#F1F5F9", "#D7ECEF",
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

    private static double InverseChannel(byte value)
    {
        var channel = value / 255.0;
        return channel <= 0.04045 ? channel / 12.92 : Math.Pow((channel + 0.055) / 1.055, 2.4);
    }

    private static (double L, double A, double B) Lab((byte R, byte G, byte B) color)
    {
        var r = InverseChannel(color.R);
        var g = InverseChannel(color.G);
        var b = InverseChannel(color.B);
        var x = (0.4124564 * r + 0.3575761 * g + 0.1804375 * b) / 0.95047;
        var y = 0.2126729 * r + 0.7151522 * g + 0.0721750 * b;
        var z = (0.0193339 * r + 0.1191920 * g + 0.9503041 * b) / 1.08883;

        static double F(double t) => t > 0.008856 ? Math.Cbrt(t) : 7.787 * t + 16.0 / 116.0;
        var fx = F(x);
        var fy = F(y);
        var fz = F(z);
        return (116 * fy - 16, 500 * (fx - fy), 200 * (fy - fz));
    }

    private static double DeltaE76((byte R, byte G, byte B) a, (byte R, byte G, byte B) b)
    {
        var first = Lab(a);
        var second = Lab(b);
        return Math.Sqrt(
            Math.Pow(first.L - second.L, 2) +
            Math.Pow(first.A - second.A, 2) +
            Math.Pow(first.B - second.B, 2));
    }

    private static double Saturation((byte R, byte G, byte B) color)
    {
        var r = color.R / 255.0;
        var g = color.G / 255.0;
        var b = color.B / 255.0;
        var max = Math.Max(r, Math.Max(g, b));
        var min = Math.Min(r, Math.Min(g, b));
        if (max == min) return 0;
        var delta = max - min;
        var lightness = (max + min) / 2;
        return lightness > 0.5
            ? delta / (2 - max - min)
            : delta / (max + min);
    }

    private static AppTheme Face(string face) => face switch
    {
        "gray" => AppTheme.Gray,
        "light" => AppTheme.Light,
        _ => AppTheme.CyberWall,
    };

    [Fact]
    public void EveryTintIdIsUniqueAndMatchesTheCanonicalSuiteOrder()
    {
        Assert.Equal(
            ["cyan", "blue", "violet", "pink", "rose", "red", "coral", "amber", "green", "silver"],
            AccentTints.All.Select(t => t.Id));
        Assert.Equal(AccentTints.DefaultId, AccentTints.All[0].Id);
        Assert.Equal(AccentTints.All.Length, AccentTints.All.Select(t => t.Id).Distinct().Count());
    }

    [Fact]
    public void AboutBrandWordmarkAdaptsAndGrayKeepsTintsEnabled()
    {
        var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));
        var aboutXaml = File.ReadAllText(Path.Combine(root, "src", "CyberWall.UI", "Views", "AboutView.xaml"));
        Assert.Contains("Foreground=\"{DynamicResource BrandWordmarkSuffixBrush}\"", aboutXaml);
        Assert.DoesNotContain("<Run Text=\"Wall\" Foreground=\"{DynamicResource AccentBrush}\"/>", aboutXaml);

        var settingsCs = File.ReadAllText(Path.Combine(root, "src", "CyberWall.UI", "Views", "SettingsView.xaml.cs"));
        Assert.DoesNotContain("_s.Theme != AppTheme.Gray", settingsCs);

        var themeManagerCs = File.ReadAllText(Path.Combine(root, "src", "CyberWall.UI", "Services", "ThemeManager.cs"));
        Assert.Contains("Set(\"BrandAccentBrush\", brandAccent);", themeManagerCs);
        Assert.Contains("FillBrandResources(res, theme, AccentTint);", themeManagerCs);
    }

    [Fact]
    public void AnUnknownIdFallsBackToTheSignatureCyan()
    {
        foreach (var value in new[] { null, "", "   ", "magenta", "teal", "CYAN" })
        {
            Assert.Equal(AccentTints.DefaultId, AccentTints.Resolve(value).Id);
        }
    }

    [Theory]
    [InlineData("dark")]
    [InlineData("gray")]
    [InlineData("light")]
    public void EveryTintReadsAsInkAndUnderItsOwnLabel(string face)
    {
        var theme = Face(face);
        var surfaces = (face switch
        {
            "gray" => GraySurfaces,
            "light" => LightSurfaces,
            _ => DarkSurfaces,
        }).Select(Parse).ToArray();

        foreach (var tint in AccentTints.All)
        {
            var (accentHex, inkHex) = AccentTints.For(theme, tint.Id);
            var accent = Parse(accentHex);
            var ink = Parse(inkHex);

            foreach (var surface in surfaces)
            {
                var ratio = Contrast(accent, surface);
                Assert.True(ratio >= 4.5, $"{tint.Id} on {face} is {ratio:F2}:1 as ink");
            }

            var label = Contrast(ink, accent);
            Assert.True(label >= 4.5, $"{tint.Id} on {face} carries its label at {label:F2}:1");
        }
    }

    /// <summary>
    /// Filled buttons are the accent's loudest surface: one saturated fill with
    /// the face's ink on top. Dark faces lift the resting fill toward white
    /// until the ink clears the 7:1 button bar, and the hover takes one more
    /// step in the tint's own hue, so no hover paints a foreign colour.
    /// </summary>
    [Theory]
    [InlineData("dark")]
    [InlineData("gray")]
    [InlineData("light")]
    public void ButtonFillAndHoverKeepTheInkReadable(string face)
    {
        var theme = Face(face);
        var floor = face == "light" ? 4.5 : AccentTints.ButtonInkTarget;

        foreach (var tint in AccentTints.All)
        {
            var (_, inkHex) = AccentTints.For(theme, tint.Id);
            var ink = Parse(inkHex);
            var fill = Parse(AccentTints.ButtonFill(theme, tint.Id));
            var hover = Parse(AccentTints.ButtonHover(theme, tint.Id));

            var fillRatio = Contrast(ink, fill);
            Assert.True(fillRatio >= floor,
                $"{tint.Id} on {face} fills its button at {fillRatio:F2}:1");

            var hoverRatio = Contrast(ink, hover);
            Assert.True(hoverRatio >= floor,
                $"{tint.Id} on {face} hovers at {hoverRatio:F2}:1");

            var hoverStep = DeltaE76(fill, hover);
            Assert.True(hoverStep >= 3.5,
                $"{tint.Id} on {face} hover is only {hoverStep:F1} apart from the resting fill");
        }
    }

    [Theory]
    [InlineData("dark")]
    [InlineData("gray")]
    [InlineData("light")]
    public void EveryTintPairIsVisiblyDifferentOnEachFace(string face)
    {
        var theme = Face(face);
        for (var i = 0; i < AccentTints.All.Length; i++)
        {
            for (var j = i + 1; j < AccentTints.All.Length; j++)
            {
                var first = AccentTints.All[i];
                var second = AccentTints.All[j];
                var distance = DeltaE76(
                    Parse(AccentTints.For(theme, first.Id).Accent),
                    Parse(AccentTints.For(theme, second.Id).Accent));
                Assert.True(
                    distance >= 20,
                    $"{first.Id} and {second.Id} on {face} are only {distance:F1} apart in Lab");
            }
        }
    }

    [Theory]
    [InlineData("dark")]
    [InlineData("gray")]
    [InlineData("light")]
    public void ChromaticTintsStaySaturatedOnEachFace(string face)
    {
        var theme = Face(face);
        foreach (var tint in AccentTints.All)
        {
            if (tint.Id == "silver") continue;
            var saturation = Saturation(Parse(AccentTints.For(theme, tint.Id).Accent));
            Assert.True(
                saturation >= 0.35,
                $"{tint.Id} on {face} has saturation {saturation:P0}, below 35%");
        }
    }

    [Fact]
    public void PreviewPalettePaintsTheLiveTintOnEveryFace()
    {
        foreach (var theme in Enum.GetValues<AppTheme>())
        {
            foreach (var tint in AccentTints.All)
            {
                var preview = ThemeManager.PreviewPalette(theme, tint.Id);
                var (accent, ink) = AccentTints.For(theme, tint.Id);
                Assert.Equal(accent, preview.Accent);
                Assert.Equal(ink, preview.AccentFg);
                Assert.Contains(accent.TrimStart('#'), preview.AccentGlow);
            }
        }
    }

    [Fact]
    public void TheSignatureNeonCyanIsUnchanged()
    {
        // The identity of the app: this value shipped and reads at 9.6:1, so the
        // tint table must not have quietly replaced it.
        var cyan = AccentTints.Resolve(AccentTints.DefaultId);
        Assert.Equal("#00E5FF", cyan.Dark);
        Assert.Equal("#0B0E14", cyan.DarkInk);
    }
}

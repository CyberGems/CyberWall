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

    [Fact]
    public void EveryTintIdIsUniqueAndTheDefaultIsFirst()
    {
        Assert.Equal(AccentTints.DefaultId, AccentTints.All[0].Id);
        Assert.Contains(AccentTints.All, t => t.Id == "coral");
        Assert.Contains(AccentTints.All, t => t.Id == "silver");
        Assert.DoesNotContain(AccentTints.All, t => t.Id == "teal");
        Assert.Equal(AccentTints.DefaultId, AccentTints.Resolve("teal").Id);
        Assert.Equal(AccentTints.All.Length, AccentTints.All.Select(t => t.Id).Distinct().Count());
    }

    [Fact]
    public void AboutBrandWordmarkStaysCyanAndGrayKeepsTintsEnabled()
    {
        var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));
        var aboutXaml = File.ReadAllText(Path.Combine(root, "src", "CyberWall.UI", "Views", "AboutView.xaml"));
        Assert.Contains("<Run Text=\"Wall\" Foreground=\"{DynamicResource BrandAccentBrush}\"/>", aboutXaml);
        Assert.DoesNotContain("<Run Text=\"Wall\" Foreground=\"{DynamicResource AccentBrush}\"/>", aboutXaml);

        var settingsCs = File.ReadAllText(Path.Combine(root, "src", "CyberWall.UI", "Views", "SettingsView.xaml.cs"));
        Assert.DoesNotContain("_s.Theme != AppTheme.Gray", settingsCs);

        var themeManagerCs = File.ReadAllText(Path.Combine(root, "src", "CyberWall.UI", "Services", "ThemeManager.cs"));
        Assert.Contains("Set(\"BrandAccentBrush\", brandAccent);", themeManagerCs);
    }

    [Fact]
    public void AnUnknownIdFallsBackToTheSignatureCyan()
    {
        foreach (var value in new[] { null, "", "   ", "magenta", "CYAN" })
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
        var theme = face switch
        {
            "gray" => AppTheme.Gray,
            "light" => AppTheme.Light,
            _ => AppTheme.CyberWall,
        };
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

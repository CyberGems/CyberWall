using System.Windows;
using System.Windows.Media;
using CyberWall.Common.Settings;
using Color = System.Windows.Media.Color;

namespace CyberWall.UI.Services;

/// <summary>
/// Five semantic icon colors decoupled from UI chrome text and button accents,
/// matching the global calibrated table in <c>_Branding/palette.json</c>.
/// </summary>
public readonly record struct BrandPalette(string Base, string Mid, string Bright, string Tab, string Line);

/// <summary>
/// Provides calibrated adaptive branding palettes and derived wordmark brushes
/// across all three themes and ten accent tints.
/// </summary>
public static class BrandPalettes
{
    public const string IconBaseBrushKey = "BrandIconBaseBrush";
    public const string IconMidBrushKey = "BrandIconMidBrush";
    public const string IconBrightBrushKey = "BrandIconBrightBrush";
    public const string IconBrightColorKey = "BrandIconBrightColor";
    public const string IconTabBrushKey = "BrandIconTabBrush";
    public const string IconLineBrushKey = "BrandIconLineBrush";
    public const string WordmarkPrefixBrushKey = "BrandWordmarkPrefixBrush";
    public const string WordmarkSuffixBrushKey = "BrandWordmarkSuffixBrush";

    private static readonly Dictionary<AppTheme, Dictionary<string, BrandPalette>> Table = new()
    {
        [AppTheme.CyberWall] = new(StringComparer.OrdinalIgnoreCase)
        {
            ["cyan"]   = new("#11161f", "#249bb3", "#5fd4e8", "#7bc6d4", "#e6e8ec"),
            ["blue"]   = new("#11161f", "#4b83d6", "#7caef5", "#9fc2f5", "#e6e8ec"),
            ["violet"] = new("#11161f", "#8c6dc7", "#b89ced", "#cab5f2", "#e6e8ec"),
            ["pink"]   = new("#11161f", "#c45b8f", "#e88cb8", "#f0b0ce", "#e6e8ec"),
            ["rose"]   = new("#11161f", "#c2526b", "#e88298", "#f0a8b8", "#e6e8ec"),
            ["red"]    = new("#11161f", "#c45454", "#eb8383", "#f2a8a8", "#e6e8ec"),
            ["coral"]  = new("#11161f", "#c76d50", "#eb977a", "#f2b8a2", "#e6e8ec"),
            ["amber"]  = new("#11161f", "#bf8b38", "#e5b865", "#edd093", "#e6e8ec"),
            ["green"]  = new("#11161f", "#439c68", "#76cc98", "#9fd9b6", "#e6e8ec"),
            ["silver"] = new("#11161f", "#87919e", "#bcc5d1", "#d2d8e0", "#e6e8ec"),
        },
        [AppTheme.Gray] = new(StringComparer.OrdinalIgnoreCase)
        {
            ["cyan"]   = new("#1c1c20", "#249bb3", "#5fd4e8", "#7bc6d4", "#e2e2e6"),
            ["blue"]   = new("#1c1c20", "#4b83d6", "#7caef5", "#9fc2f5", "#e2e2e6"),
            ["violet"] = new("#1c1c20", "#8c6dc7", "#b89ced", "#cab5f2", "#e2e2e6"),
            ["pink"]   = new("#1c1c20", "#c45b8f", "#e88cb8", "#f0b0ce", "#e2e2e6"),
            ["rose"]   = new("#1c1c20", "#c2526b", "#e88298", "#f0a8b8", "#e2e2e6"),
            ["red"]    = new("#1c1c20", "#c45454", "#eb8383", "#f2a8a8", "#e2e2e6"),
            ["coral"]  = new("#1c1c20", "#c76d50", "#eb977a", "#f2b8a2", "#e2e2e6"),
            ["amber"]  = new("#1c1c20", "#bf8b38", "#e5b865", "#edd093", "#e2e2e6"),
            ["green"]  = new("#1c1c20", "#439c68", "#76cc98", "#9fd9b6", "#e2e2e6"),
            ["silver"] = new("#1c1c1c", "#8e8e8e", "#c2c2c2", "#d6d6d6", "#e2e2e2"),
        },
        [AppTheme.Light] = new(StringComparer.OrdinalIgnoreCase)
        {
            ["cyan"]   = new("#1a2430", "#1f8499", "#1993ad", "#5cb3c4", "#f0f3f7"),
            ["blue"]   = new("#19202e", "#3b6fc2", "#3f78d1", "#7fa6e0", "#f0f4fa"),
            ["violet"] = new("#1e1a2b", "#7658b5", "#7e5ec2", "#a892d6", "#f4f1fa"),
            ["pink"]   = new("#241821", "#b0487c", "#bd4d85", "#d689b0", "#f8f0f5"),
            ["rose"]   = new("#24181e", "#b0405a", "#bd4560", "#d68396", "#f8f0f3"),
            ["red"]    = new("#241818", "#b04545", "#bd4a4a", "#d68989", "#f8f1f1"),
            ["coral"]  = new("#211c1e", "#b55b3e", "#c46243", "#d99882", "#f5f2f0"),
            ["amber"]  = new("#241e16", "#a67326", "#b87e28", "#cfa96b", "#f8f5ee"),
            ["green"]  = new("#18241e", "#338556", "#37945e", "#76b891", "#f0f7f2"),
            ["silver"] = new("#1f242c", "#7a8391", "#626c7a", "#a5adb8", "#f1f3f6"),
        },
    };

    /// <summary>
    /// Resolves the calibrated icon palette for the requested theme and tint id.
    /// Unknown tint ids fall back to the default cyan tint.
    /// </summary>
    public static BrandPalette Resolve(AppTheme theme, string? tintId)
    {
        var themeTable = Table.TryGetValue(theme, out var found) ? found : Table[AppTheme.CyberWall];
        var resolvedId = AccentTints.Resolve(tintId).Id;
        return themeTable.TryGetValue(resolvedId, out var palette) ? palette : themeTable[AccentTints.DefaultId];
    }

    /// <summary>
    /// Computes the suite-standard wordmark suffix color: 55% <paramref name="bright"/>
    /// blended with 45% <paramref name="text"/> in sRGB.
    /// </summary>
    public static Color MixWordmarkSuffix(Color bright, Color text) => Color.FromRgb(
        (byte)Math.Round(bright.R * 0.55 + text.R * 0.45),
        (byte)Math.Round(bright.G * 0.55 + text.G * 0.45),
        (byte)Math.Round(bright.B * 0.55 + text.B * 0.45));

    /// <summary>
    /// Computes the suite-standard wordmark prefix color: primary text at 80% opacity.
    /// Used as a brush because WPF <c>Run</c> does not expose an <c>Opacity</c> property.
    /// </summary>
    public static Color PrefixColor(Color text) => Color.FromArgb(0xCC, text.R, text.G, text.B);

    internal static void ApplyTo(ResourceDictionary res, AppTheme theme, string? tintId, string textHex)
    {
        var palette = Resolve(theme, tintId);
        var brightColor = ParseColor(palette.Bright);
        var textColor = ParseColor(textHex);

        res[IconBaseBrushKey] = Freeze(ParseColor(palette.Base));
        res[IconMidBrushKey] = Freeze(ParseColor(palette.Mid));
        res[IconBrightBrushKey] = Freeze(brightColor);
        res[IconBrightColorKey] = brightColor;
        res[IconTabBrushKey] = Freeze(ParseColor(palette.Tab));
        res[IconLineBrushKey] = Freeze(ParseColor(palette.Line));
        res[WordmarkPrefixBrushKey] = Freeze(PrefixColor(textColor));
        res[WordmarkSuffixBrushKey] = Freeze(MixWordmarkSuffix(brightColor, textColor));
    }

    private static Color ParseColor(string hex) => (Color)System.Windows.Media.ColorConverter.ConvertFromString(hex)!;

    private static SolidColorBrush Freeze(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }
}

using CyberWall.Common.Settings;

namespace CyberWall.UI.Services;

/// <summary>
/// The accent tints the app can be painted in.
///
/// CyberWall kept one hardcoded accent per theme. The signature neon cyan is
/// excellent as ink (9.6:1) and stays the default, but the gray face's indigo
/// measured 3.26:1 as text: the accent is read as text in 44 places, so every
/// tint needs a value that works in that role on each of the three faces.
///
/// <para>The values are not free. Each was found by moving lightness until it
/// cleared 4.5:1 as text on every surface of its face and under the face's own
/// accent ink. <c>AccentTintTests</c> measures all of them.</para>
/// </summary>
public static class AccentTints
{
    public const string DefaultId = "cyan";

    /// <summary>One tint: a value per face plus the ink that face paints on it.</summary>
    public readonly record struct Tint(string Id, string Dark, string Gray, string Light, string DarkInk, string GrayInk, string LightInk);

    private const string DarkInk = "#0B0E14";
    private const string GrayInk = "#121214";
    private const string LightInk = "#FFFFFF";

    public static readonly Tint[] All =
    [
        // The neon cyan is the app's identity and already reads at 9.6:1, so it
        // stays exactly as it shipped. Keep the suite's canonical order so the
        // picker reads the same in every CyberGems app.
        Entry("cyan",   "#00E5FF", "#09A1AE", "#07727C"),
        Entry("blue",   "#3B92F5", "#3D93F5", "#0B63C9"),
        Entry("violet", "#B172F8", "#B275F8", "#882AF4"),
        Entry("pink",   "#F472B6", "#F472B6", "#BE185D"),
        Entry("rose",   "#F65878", "#F65A79", "#CE0B32"),
        Entry("red",    "#E08080", "#E08080", "#7F1D1D"),
        Entry("coral",  "#F9754E", "#F9754E", "#B13A16"),
        Entry("amber",  "#C7820A", "#C9830B", "#8D5C07"),
        Entry("green",  "#09A74D", "#09A74D", "#067737"),
        Entry("silver", "#AEB6C2", "#A6ACB6", "#4B5563"),
    ];

    private static Tint Entry(string id, string dark, string gray, string light) =>
        new(id, dark, gray, light, DarkInk, GrayInk, LightInk);

    public static Tint Resolve(string? id)
    {
        if (!string.IsNullOrWhiteSpace(id))
        {
            foreach (var tint in All)
            {
                if (string.Equals(tint.Id, id, StringComparison.OrdinalIgnoreCase))
                    return tint;
            }
        }
        return All[0];
    }

    /// <summary>The value a face paints, and the ink it puts on top of it.</summary>
    public static (string Accent, string Ink) For(AppTheme theme, string? id)
    {
        var tint = Resolve(id);
        return theme switch
        {
            AppTheme.Gray => (tint.Gray, tint.GrayInk),
            AppTheme.Light => (tint.Light, tint.LightInk),
            _ => (tint.Dark, tint.DarkInk),
        };
    }

    /// <summary>
    /// The ink-on-fill contrast a filled button aims for on the dark faces.
    /// The label bar is 4.5:1, but a filled CTA is one loud saturated surface
    /// and several tints park near 6:1 under the dark ink, which reads muddy
    /// at button size, so buttons aim higher than labels do.
    /// </summary>
    public const double ButtonInkTarget = 7.0;

    private const double FillStep = 0.05;
    private const double FillMaxShift = 0.60;

    /// <summary>The hover takes one more visible step past the resting fill.</summary>
    private const double DarkHoverExtraShift = 0.25;

    /// <summary>The light face's fill moves the other way: hover darkens.</summary>
    private const double LightHoverShift = 0.15;

    private static readonly (byte R, byte G, byte B) White = (255, 255, 255);
    private static readonly (byte R, byte G, byte B) Black = (0, 0, 0);

    private static (byte R, byte G, byte B) ParseHex(string hex) => (
        Convert.ToByte(hex.Substring(1, 2), 16),
        Convert.ToByte(hex.Substring(3, 2), 16),
        Convert.ToByte(hex.Substring(5, 2), 16));

    private static string ToHex((byte R, byte G, byte B) c) =>
        $"#{c.R:X2}{c.G:X2}{c.B:X2}";

    private static double Luminance((byte R, byte G, byte B) c)
    {
        static double Channel(byte value)
        {
            var channel = value / 255.0;
            return channel <= 0.03928 ? channel / 12.92 : Math.Pow((channel + 0.055) / 1.055, 2.4);
        }
        return 0.2126 * Channel(c.R) + 0.7152 * Channel(c.G) + 0.0722 * Channel(c.B);
    }

    private static double Contrast((byte R, byte G, byte B) a, (byte R, byte G, byte B) b)
    {
        var high = Math.Max(Luminance(a), Luminance(b));
        var low = Math.Min(Luminance(a), Luminance(b));
        return (high + 0.05) / (low + 0.05);
    }

    private static (byte R, byte G, byte B) Shift((byte R, byte G, byte B) c, (byte R, byte G, byte B) target, double t) =>
        ((byte)Math.Round(c.R + (target.R - c.R) * t),
         (byte)Math.Round(c.G + (target.G - c.G) * t),
         (byte)Math.Round(c.B + (target.B - c.B) * t));

    /// <summary>
    /// How far the accent must walk toward white for the face's dark ink to
    /// clear <see cref="ButtonInkTarget"/>. Tints that already clear it come
    /// back 0, so the signature neon cyan fill never moves.
    /// </summary>
    private static double ShiftForInk((byte R, byte G, byte B) accent, (byte R, byte G, byte B) ink)
    {
        for (var t = 0.0; t < FillMaxShift; t += FillStep)
        {
            if (Contrast(ink, Shift(accent, White, t)) >= ButtonInkTarget)
                return t;
        }
        return FillMaxShift;
    }

    /// <summary>
    /// The fill an accent-painted button rests at on this face. Dark and gray
    /// faces lift the tint toward white just enough for the ink to clear
    /// <see cref="ButtonInkTarget"/>; the light face's tints are already dark
    /// enough for its white ink, so they are returned unchanged.
    /// </summary>
    public static string ButtonFill(AppTheme theme, string? id)
    {
        var (accent, ink) = For(theme, id);
        if (theme == AppTheme.Light) return accent;
        var accentRgb = ParseHex(accent);
        return ToHex(Shift(accentRgb, White, ShiftForInk(accentRgb, ParseHex(ink))));
    }

    /// <summary>
    /// The fill the same button takes on hover: one more step in the direction
    /// the resting fill already moved, so the hover stays in the tint's own hue
    /// instead of painting every tint the default cyan.
    /// </summary>
    public static string ButtonHover(AppTheme theme, string? id)
    {
        var (accent, ink) = For(theme, id);
        var accentRgb = ParseHex(accent);
        if (theme == AppTheme.Light)
            return ToHex(Shift(accentRgb, Black, LightHoverShift));
        var t = Math.Min(ShiftForInk(accentRgb, ParseHex(ink)) + DarkHoverExtraShift, FillMaxShift);
        return ToHex(Shift(accentRgb, White, t));
    }
}

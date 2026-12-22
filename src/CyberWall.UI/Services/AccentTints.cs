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
}

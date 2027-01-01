using WApp = System.Windows.Application;
using CyberWall.Common.Settings;

namespace CyberWall.UI.Services;

public static class ThemeManager
{
    public record Palette(
        string Bg,
        string Card,
        string CardSecondary,
        string SelectionBg,
        string Border,
        string BorderLight,
        string Text,
        string SubText,
        string Accent,
        string AccentGlow,
        string AccentFg,
        string GridAlt,
        string HeaderBg,
        string BadgeAllowBg,
        string BadgeAllowFg,
        string BadgeBlockBg,
        string BadgeBlockFg,
        string BadgeWarnBg,
        string BadgeWarnFg,
        string SearchBg,
        string InputBg,
        string SwitchTrack,
        string SwitchThumb,
        string SwitchCheck,
        string TrafficDown,
        string TrafficUpload,
        string WorldMapOcean, string WorldMapLand, string WorldMapBorder);

    private static readonly Dictionary<AppTheme, Palette> Palettes = new()
    {
        // CyberWall Theme: Refined Slate Navy & Electric Neon Cyan
        [AppTheme.CyberWall] = new(
            Bg: "#0B0E14",
            Card: "#141822",
            CardSecondary: "#1A202D",
            SelectionBg: "#1E283B",
            Border: "#242F41",
            BorderLight: "#34425A",
            Text: "#EEF2F6",
            SubText: "#94A0B4",
            Accent: "#00E5FF",
            AccentGlow: "#3300E5FF",
            AccentFg: "#0B0E14",
            GridAlt: "#10141C",
            HeaderBg: "#181E2B",
            BadgeAllowBg: "#0D2A22",
            BadgeAllowFg: "#00F5A0",
            BadgeBlockBg: "#38141D",
            BadgeBlockFg: "#FF4D6D",
            BadgeWarnBg: "#3D2611",
            BadgeWarnFg: "#FB923C",
            SearchBg: "#101520",
            InputBg: "#101520",
            SwitchTrack: "#242F41",
            SwitchThumb: "#FFFFFF",
            SwitchCheck: "#0F141C",
            TrafficDown: "#00E5FF",
            TrafficUpload: "#22C55E",
            WorldMapOcean: "#134E7A", WorldMapLand: "#4ADE80", WorldMapBorder: "#266B9E"),

        // Gray Theme: Refined Neutral Charcoal, Slate & Electric Indigo
        [AppTheme.Gray] = new(
            Bg: "#121214",
            Card: "#1A1A1E",
            CardSecondary: "#222228",
            SelectionBg: "#282834",
            Border: "#2E2E38",
            BorderLight: "#424250",
            Text: "#EDEDF0",
            SubText: "#9E9EA8",
            Accent: "#6366F1",
            AccentGlow: "#336366F1",
            AccentFg: "#FFFFFF",
            GridAlt: "#161619",
            HeaderBg: "#222229",
            BadgeAllowBg: "#132D21",
            BadgeAllowFg: "#34D399",
            BadgeBlockBg: "#37171C",
            BadgeBlockFg: "#F87171",
            BadgeWarnBg: "#3D2A12",
            BadgeWarnFg: "#FB923C",
            SearchBg: "#16161A",
            InputBg: "#16161A",
            SwitchTrack: "#2E2E38",
            SwitchThumb: "#FFFFFF",
            SwitchCheck: "#0F141C",
            TrafficDown: "#38BDF8",
            TrafficUpload: "#4ADE80",
            WorldMapOcean: "#242830", WorldMapLand: "#BEC8D3", WorldMapBorder: "#566271"),

        // Light Theme: Crisp Slate, Pure White & Cyan
        [AppTheme.Light] = new(
            Bg: "#F8FAFC",
            Card: "#FFFFFF",
            CardSecondary: "#F1F5F9",
            SelectionBg: "#D7ECEF",
            Border: "#E2E8F0",
            BorderLight: "#CBD5E1",
            Text: "#0F172A",
            // #64748B measured 3.88:1 on the selection row, under AA for the
            // 10-13px labels it paints. This value clears 4.5:1 on all four.
            SubText: "#55657A",
            Accent: "#0D6B7B",
            AccentGlow: "#220D6B7B",
            AccentFg: "#FFFFFF",
            GridAlt: "#F8FAFC",
            HeaderBg: "#F1F5F9",
            BadgeAllowBg: "#DCFCE7",
            BadgeAllowFg: "#15803D",
            BadgeBlockBg: "#FEE2E2",
            BadgeBlockFg: "#B91C1C",
            BadgeWarnBg: "#FFEDD5",
            BadgeWarnFg: "#C2410C",
            SearchBg: "#FFFFFF",
            InputBg: "#FFFFFF",
            SwitchTrack: "#7F949F",
            SwitchThumb: "#FFFFFF",
            SwitchCheck: "#0F141C",
            TrafficDown: "#0E7490",
            TrafficUpload: "#15803D",
            WorldMapOcean: "#DBEEF7", WorldMapLand: "#176A45", WorldMapBorder: "#7BA2B8"),
    };

    /// <summary>The theme currently painted.</summary>
    public static AppTheme CurrentTheme { get; private set; } = AppTheme.CyberWall;

    /// <summary>True while a dark face is painted, so a veil can pick its depth.</summary>
    public static bool IsDarkTheme => CurrentTheme != AppTheme.Light;

    /// <summary>
    /// The palette the screen is painted with. A control that draws on the live
    /// surface must read this, not <c>Get(someTheme)</c>: ThemeCard used its own
    /// face and painted #94A0B4 on the light panel at 2.41:1, because Settings
    /// shows three cards while only one face is on screen.
    /// </summary>
    public static Palette ActivePalette => Palettes[CurrentTheme];

    /// <summary>The accent tint currently painted.</summary>
    public static string AccentTint { get; private set; } = AccentTints.DefaultId;

    /// <summary>Raised after the accent tint changes, so painted controls can repaint.</summary>
    public static event Action? TintChanged;

    /// <summary>
    /// Applies a theme and an accent tint. The tint overrides the accent
    /// positions of the palette; every other colour stays as the face defines it.
    /// </summary>
    public static void Apply(AppTheme theme, string? accentTint = null)
    {
        var themeChanged = CurrentTheme != theme;
        CurrentTheme = theme;
        var resolvedTint = AccentTints.Resolve(accentTint ?? AccentTint);
        var tintChanged = !string.Equals(AccentTint, resolvedTint.Id, StringComparison.OrdinalIgnoreCase);
        AccentTint = resolvedTint.Id;
        var p = Palettes[theme];
        var res = WApp.Current.Resources;
        void Set(string k, string hex)
        {
            var color = (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(hex)!;
            if (res.Contains(k) && res[k] is System.Windows.Media.SolidColorBrush existing && !existing.IsFrozen)
            {
                existing.Color = color;
            }
            else
            {
                res[k] = new System.Windows.Media.SolidColorBrush(color);
            }
        }
        Set("BgBrush", p.Bg);
        Set("CardBrush", p.Card);
        Set("CardSecondaryBrush", p.CardSecondary);
        Set("SelectionBgBrush", p.SelectionBg);
        Set("BorderBrush", p.Border);
        Set("BorderLightBrush", p.BorderLight);
        Set("TextBrush", p.Text);
        Set("SubTextBrush", p.SubText);
        Set("AccentBrush", p.Accent);
        Set("AccentGlowBrush", p.AccentGlow);
        Set("AccentFgBrush", p.AccentFg);
        Set("GridAltBrush", p.GridAlt);
        Set("HeaderBgBrush", p.HeaderBg);
        Set("BadgeAllowBgBrush", p.BadgeAllowBg);
        Set("BadgeAllowFgBrush", p.BadgeAllowFg);
        Set("BadgeBlockBgBrush", p.BadgeBlockBg);
        Set("BadgeBlockFgBrush", p.BadgeBlockFg);
        Set("BadgeWarnBgBrush", p.BadgeWarnBg);
        Set("BadgeWarnFgBrush", p.BadgeWarnFg);
        Set("SearchBgBrush", p.SearchBg);
        Set("InputBgBrush", p.InputBg);
        Set("SwitchTrackBrush", p.SwitchTrack);
        Set("SwitchThumbBrush", p.SwitchThumb);
        Set("SwitchCheckBrush", p.SwitchCheck);
        Set("TrafficDownBrush", p.TrafficDown);
        Set("TrafficUploadBrush", p.TrafficUpload);
        Set("WorldMapOceanBrush", p.WorldMapOcean);
        Set("WorldMapLandBrush", p.WorldMapLand);
        Set("WorldMapBorderBrush", p.WorldMapBorder);

        // The tint owns the accent positions on every face.
        var (accent, accentInk) = AccentTints.For(theme, AccentTint);
        Set("AccentBrush", accent);
        Set("AccentFgBrush", accentInk);
        // Filled buttons rest on a lifted fill whose ink clears the button bar,
        // and hover one step further in the tint's own hue.
        Set("AccentFillBrush", AccentTints.ButtonFill(theme, AccentTint));
        Set("AccentHoverBrush", AccentTints.ButtonHover(theme, AccentTint));
        var (brandAccent, _) = AccentTints.For(theme, AccentTints.DefaultId);
        Set("BrandAccentBrush", brandAccent);
        FillBrandResources(res, theme, AccentTint);
        var accentColor = (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(accent)!;
        res["AccentGlowBrush"] = new System.Windows.Media.SolidColorBrush(
            System.Windows.Media.Color.FromArgb(0x33, accentColor.R, accentColor.G, accentColor.B));

        if (WApp.Current.MainWindow != null) WApp.Current.MainWindow.Background = (System.Windows.Media.Brush)res["BgBrush"];

        // Raised last, once every resource above is the new one, so a repainting
        // control reads a consistent palette. It also fires on a theme change:
        // the tint id may be the same while the face paints a different value.
        if (tintChanged || themeChanged) TintChanged?.Invoke();
    }

    internal static void FillBrandResources(System.Windows.ResourceDictionary res, AppTheme theme, string? accentTint) =>
        BrandPalettes.ApplyTo(res, theme, accentTint, Palettes[theme].Text);

    public static Palette Get(AppTheme t) => Palettes[t];

    /// <summary>
    /// A face's palette with the live accent tint applied. Theme previews read
    /// this instead of <see cref="Get"/>, which still carries the palette's
    /// signature accent, so a card shows how that theme looks with the tint the
    /// user has chosen.
    /// </summary>
    public static Palette PreviewPalette(AppTheme theme, string? tintId = null)
    {
        var p = Palettes[theme];
        var (accent, ink) = AccentTints.For(theme, tintId ?? AccentTint);
        return p with
        {
            Accent = accent,
            AccentGlow = "#33" + accent.TrimStart('#').ToUpperInvariant(),
            AccentFg = ink,
        };
    }
}

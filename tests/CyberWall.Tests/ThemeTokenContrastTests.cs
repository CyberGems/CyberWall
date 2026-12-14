using CyberWall.Common.Settings;
using CyberWall.UI.Services;

namespace CyberWall.Tests;

/// <summary>
/// The switches and the theme-card captions took their colours from literals,
/// which is how the light face ended up painting an off thumb at 1.00:1 on its
/// own track and a selected caption at 1.00:1 on its own panel: invisible, in
/// both cases, exactly for the people who pick the light theme. The values are
/// tokens now, and this guard measures them on every face so a future palette
/// edit cannot quietly reintroduce the same failure.
/// </summary>
public class ThemeTokenContrastTests
{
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

    private static double Contrast(string a, string b)
    {
        var high = Math.Max(Luminance(Parse(a)), Luminance(Parse(b)));
        var low = Math.Min(Luminance(Parse(a)), Luminance(Parse(b)));
        return (high + 0.05) / (low + 0.05);
    }

    private static IEnumerable<(AppTheme Theme, ThemeManager.Palette Palette)> Faces() =>
        Enum.GetValues<AppTheme>().Select(theme => (theme, ThemeManager.Get(theme)));

    /// <summary>
    /// A thumb is a graphical object, not text, so 3:1 is the bar under WCAG
    /// 1.4.11. The light face failed the off state at 1:1 because the thumb and
    /// the track were the same hex.
    /// </summary>
    [Fact]
    public void TheOffThumbSeparatesFromItsTrackOnEveryFace()
    {
        foreach (var (theme, palette) in Faces())
        {
            var ratio = Contrast(palette.SwitchThumb, palette.SwitchTrack);
            Assert.True(ratio >= 3.0, $"{theme}: the off thumb is {ratio:F2}:1 on its track");
        }
    }

    /// <summary>
    /// The token guard above measures #CBD5E1 against #CBD5E1 only if both come
    /// from the palette. AboutView carried its own copy of the switch with
    /// <c>Fill="#CBD5E1"</c>, which matched the light track exactly and made the
    /// thumb vanish there. Nothing in the suite painted it, but a literal in a
    /// template is invisible to every palette test, so the rule is checked at the
    /// source: a switch thumb takes its colour from a resource.
    /// </summary>
    [Fact]
    public void NoSwitchThumbPaintsAColourLiteral()
    {
        var root = StringsTests.RepositoryRoot();
        var thumb = new System.Text.RegularExpressions.Regex(
            @"<Ellipse\b[^>]*x:Name=""Thumb""[^>]*>",
            System.Text.RegularExpressions.RegexOptions.Compiled);
        var fill = new System.Text.RegularExpressions.Regex(
            @"Fill=""(?<value>[^""]*)""",
            System.Text.RegularExpressions.RegexOptions.Compiled);

        var offenders = new List<string>();
        foreach (var file in Directory.EnumerateFiles(Path.Combine(root, "src"), "*.xaml", SearchOption.AllDirectories))
        {
            if (file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase) ||
                file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase))
                continue;

            var text = File.ReadAllText(file);
            foreach (System.Text.RegularExpressions.Match element in thumb.Matches(text))
            {
                var value = fill.Match(element.Value);
                if (!value.Success || value.Groups["value"].Value.StartsWith('{')) continue;

                var line = text.Take(element.Index).Count(c => c == '\n') + 1;
                offenders.Add($"{Path.GetFileName(file)}:{line} Fill=\"{value.Groups["value"].Value}\"");
            }
        }

        Assert.Empty(offenders);
    }

    /// <summary>
    /// Controls that draw on the live surface must read the face on screen.
    /// ThemeCard grabbed its own face and painted the caption at 2.41:1 on the
    /// light panel; ActivePalette exists so the next control cannot repeat it.
    /// </summary>
    [Fact]
    public void ActivePaletteFollowsWhateverThemeIsApplied()
    {
        PromptStackWindowTests.RunInSta(() =>
        {
            var previous = ThemeManager.CurrentTheme;
            try
            {
                foreach (var theme in Enum.GetValues<AppTheme>())
                {
                    ThemeManager.Apply(theme);
                    Assert.Equal(theme, ThemeManager.CurrentTheme);
                    Assert.Same(ThemeManager.Get(theme), ThemeManager.ActivePalette);
                }
            }
            finally
            {
                ThemeManager.Apply(previous);
            }
        });
    }

    /// <summary>
    /// Settings paints its switch thumb with TextBrush and MainWindow, the tray
    /// and the widget use SwitchThumbBrush. Both are measured here on every face
    /// and on both states, because the two tokens differ and a swap would only
    /// fail on one of the three faces.
    /// </summary>
    [Theory]
    [InlineData(AppTheme.CyberWall)]
    [InlineData(AppTheme.Gray)]
    [InlineData(AppTheme.Light)]
    public void EverySwitchSurfaceKeepsItsThumbReadable(AppTheme theme)
    {
        var palette = ThemeManager.Get(theme);

        var settings = Contrast(palette.Text, palette.SwitchTrack);
        Assert.True(settings >= 3.0, $"{theme}: the settings thumb is {settings:F2}:1 on its track");

        var compact = Contrast(palette.SwitchThumb, palette.SwitchTrack);
        Assert.True(compact >= 3.0, $"{theme}: the compact thumb is {compact:F2}:1 on its track");

        foreach (var tint in AccentTints.All)
        {
            var (accent, ink) = AccentTints.For(theme, tint.Id);
            var ratio = Contrast(ink, accent);
            Assert.True(ratio >= 3.0, $"{theme}/{tint.Id}: the checked thumb is {ratio:F2}:1 on the accent");
        }
    }

    /// <summary>
    /// When the switch is on the thumb sits on the accent. ThemeManager.Apply
    /// repaints the accent and its ink from the active tint, so the palette
    /// defaults are not what ships; every tint on every face is measured here.
    /// White on the neon cyan measured 1.54:1, which is why this failed.
    /// </summary>
    [Theory]
    [InlineData(AppTheme.CyberWall)]
    [InlineData(AppTheme.Gray)]
    [InlineData(AppTheme.Light)]
    public void TheCheckedThumbReadsOnEveryAccentTint(AppTheme theme)
    {
        foreach (var tint in AccentTints.All)
        {
            var (accent, ink) = AccentTints.For(theme, tint.Id);
            var ratio = Contrast(ink, accent);
            Assert.True(ratio >= 3.0, $"{theme}/{tint.Id}: the checked thumb is {ratio:F2}:1 on the accent");
        }
    }

    /// <summary>
    /// The theme cards caption sits on the settings panel, which is the raised
    /// card of the face. Both states must be readable there: the selected one is
    /// bold body text, the rest is secondary, and neither may fall under AA.
    /// </summary>
    [Theory]
    [InlineData(AppTheme.CyberWall)]
    [InlineData(AppTheme.Gray)]
    [InlineData(AppTheme.Light)]
    public void BothThemeCardCaptionsReadOnTheirPanel(AppTheme theme)
    {
        var palette = ThemeManager.Get(theme);

        var selected = Contrast(palette.Text, palette.CardSecondary);
        Assert.True(selected >= 4.5, $"{theme}: the selected caption is {selected:F2}:1 on the panel");

        var rest = Contrast(palette.SubText, palette.CardSecondary);
        Assert.True(rest >= 4.5, $"{theme}: the unselected caption is {rest:F2}:1 on the panel");
    }

    /// <summary>
    /// Secondary text is painted on four surfaces, not one: the app background,
    /// the card, the raised card and the selection row. The light face measured
    /// 3.88:1 on the selection row before the token was darkened.
    /// </summary>
    [Theory]
    [InlineData(AppTheme.CyberWall)]
    [InlineData(AppTheme.Gray)]
    [InlineData(AppTheme.Light)]
    public void SecondaryTextClearsAaOnEverySurface(AppTheme theme)
    {
        var palette = ThemeManager.Get(theme);
        var surfaces = new[]
        {
            ("app background", palette.Bg),
            ("card", palette.Card),
            ("raised card", palette.CardSecondary),
            ("selection", palette.SelectionBg),
        };

        foreach (var (name, surface) in surfaces)
        {
            var ratio = Contrast(palette.SubText, surface);
            Assert.True(ratio >= 4.5, $"{theme}: secondary text is {ratio:F2}:1 on the {name}");
        }
    }

    /// <summary>
    /// The guard above measures tokens, so it would still pass if the card went
    /// back to painting a literal. This reads the brush the control actually
    /// applies, which is the failure the user saw: a selected caption that
    /// disappeared on the light face.
    /// </summary>
    [Theory]
    [InlineData(AppTheme.CyberWall)]
    [InlineData(AppTheme.Gray)]
    [InlineData(AppTheme.Light)]
    public void ThemeCardPaintsTheFaceCaptionInsteadOfALiteral(AppTheme theme)
    {
        PromptStackWindowTests.RunInSta(() =>
        {
            var previous = ThemeManager.CurrentTheme;
            try
            {
                ThemeManager.Apply(theme);
                var palette = ThemeManager.Get(theme);

                foreach (var selected in new[] { true, false })
                {
                    var card = new CyberWall.UI.Controls.ThemeCard
                    {
                        ThemeMode = theme,
                        Caption = "Preview",
                        CardWidth = 120,
                        IsChecked = selected,
                    };
                    card.Measure(new System.Windows.Size(140, 120));
                    card.Arrange(new System.Windows.Rect(0, 0, 140, 120));

                    var brush = Assert.IsType<System.Windows.Media.SolidColorBrush>(card.CaptionBrush);
                    var painted = $"#{brush.Color.R:X2}{brush.Color.G:X2}{brush.Color.B:X2}";
                    var expected = selected ? palette.Text : palette.SubText;

                    Assert.Equal(expected, painted);
                    var ratio = Contrast(painted, palette.CardSecondary);
                    Assert.True(ratio >= 4.5, $"{theme}/selected={selected}: the caption is {ratio:F2}:1 on the panel");
                }
            }
            finally
            {
                ThemeManager.Apply(previous);
            }
        });
    }

    /// <summary>
    /// Settings shows all three cards at once, so two of them always describe a
    /// face other than the one the panel paints. Those captions must come from
    /// the active face, not from the face they advertise: reading each card's own
    /// palette put #94A0B4 and #9E9EA8 on the light panel at 2.41:1, which the
    /// same-face theory above cannot see.
    /// </summary>
    [Theory]
    [InlineData(AppTheme.CyberWall)]
    [InlineData(AppTheme.Gray)]
    [InlineData(AppTheme.Light)]
    public void EveryCardCaptionReadsOnWhicheverPanelIsActive(AppTheme active)
    {
        PromptStackWindowTests.RunInSta(() =>
        {
            var previous = ThemeManager.CurrentTheme;
            try
            {
                ThemeManager.Apply(active);
                var panel = ThemeManager.Get(active);

                foreach (var cardFace in Enum.GetValues<AppTheme>())
                foreach (var selected in new[] { true, false })
                {
                    var card = new CyberWall.UI.Controls.ThemeCard
                    {
                        ThemeMode = cardFace,
                        Caption = "Preview",
                        CardWidth = 120,
                        IsChecked = selected,
                    };
                    card.Measure(new System.Windows.Size(140, 120));
                    card.Arrange(new System.Windows.Rect(0, 0, 140, 120));

                    var brush = Assert.IsType<System.Windows.Media.SolidColorBrush>(card.CaptionBrush);
                    var painted = $"#{brush.Color.R:X2}{brush.Color.G:X2}{brush.Color.B:X2}";
                    var expected = selected ? panel.Text : panel.SubText;

                    Assert.Equal(expected, painted);
                    var ratio = Contrast(painted, panel.CardSecondary);
                    Assert.True(
                        ratio >= 4.5,
                        $"active={active}, card={cardFace}, selected={selected}: the caption is {ratio:F2}:1 on the panel");
                }
            }
            finally
            {
                ThemeManager.Apply(previous);
            }
        });
    }
}

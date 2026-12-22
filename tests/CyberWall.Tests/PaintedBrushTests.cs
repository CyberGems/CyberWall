using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using CyberWall.Common.Settings;
using CyberWall.UI.Services;

namespace CyberWall.Tests;

/// <summary>
/// Reads the brushes a control actually paints, not the tokens it was supposed
/// to paint. The palette tests cover the values; this covers the wiring, which
/// is where the two real failures came from: a template that resolved a
/// different token than the designer expected, and a caption that read the
/// wrong face entirely.
/// </summary>
public class PaintedBrushTests
{
    /// <summary>The named part of a template, after the template is applied.</summary>
    private static T Part<T>(FrameworkElement control, string name) where T : FrameworkElement
    {
        if (control is Control c && c.Template.FindName(name, c) is T named) return named;
        // Nested template parts (Dot, Check) live inside the Thumb grid, not
        // on the CheckBox template itself, so walk the visual tree for them.
        var stack = new Stack<DependencyObject>();
        stack.Push(control);
        while (stack.Count > 0)
        {
            var current = stack.Pop();
            if (current is FrameworkElement fe && fe.Name == name && fe is T found) return found;
            for (var i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(current); i++)
                stack.Push(System.Windows.Media.VisualTreeHelper.GetChild(current, i));
        }
        throw new InvalidOperationException($"{control.GetType().Name} has no part named {name}.");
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

    private static double Contrast(string a, string b)
    {
        var high = Math.Max(Luminance(Parse(a)), Luminance(Parse(b)));
        var low = Math.Min(Luminance(Parse(a)), Luminance(Parse(b)));
        return (high + 0.05) / (low + 0.05);
    }

    private static string Hex(Brush brush) =>
        brush is SolidColorBrush solid
            ? $"#{solid.Color.R:X2}{solid.Color.G:X2}{solid.Color.B:X2}"
            : throw new InvalidOperationException($"The brush is {brush.GetType().Name}, not a solid colour.");

    /// <summary>
    /// The test host creates a bare <see cref="Application"/>, so App.xaml is not
    /// loaded unless something asks for it. Merging it in and taking it out again
    /// is deliberate: the sheet carries an implicit <c>Window</c> style with
    /// layout rounding, and leaving it behind moved another test's measured
    /// height by 0.8px. The styles are only needed while this guard paints.
    /// </summary>
    private static T WithApplicationResources<T>(Func<T> body)
    {
        var app = Application.Current!;
        if (app.Resources.Contains("SuiteToggleSwitch")) return body();

        var loaded = LimitedProtectionSurfacesTests.LoadApplicationResources();
        app.Resources.MergedDictionaries.Add(loaded);
        try
        {
            return body();
        }
        finally
        {
            app.Resources.MergedDictionaries.Remove(loaded);
        }
    }

    /// <summary>
    /// Builds a switch from the shared style, applies the template, and hands
    /// back the two brushes it really set. The style key comes from App.xaml, so
    /// a surface that stops resolving it fails here instead of shipping a plain
    /// Windows check box.
    /// </summary>
    private static (string Track, string Thumb, string CheckStroke) PaintedSwitch(string styleKey, bool isChecked) =>
        WithApplicationResources(() =>
        {
            var style = (Style?)Application.Current.Resources[styleKey]
                ?? throw new InvalidOperationException($"App.xaml has no style named {styleKey}.");

            var box = new CheckBox
            {
                Style = style,
                IsChecked = isChecked,
                Width = 80,
                Height = 40,
            };
            box.Measure(new Size(80, 40));
            box.Arrange(new Rect(0, 0, 80, 40));
            box.ApplyTemplate();

            // The suite thumb is a white disc (the Dot) inside the Thumb grid,
            // with a dark check stroke shown only when checked.
            var thumb = Part<Grid>(box, "Thumb");
            return (
                Hex(Part<Border>(box, "Track").Background),
                Hex(Part<Ellipse>(thumb, "Dot").Fill),
                Hex(Part<System.Windows.Shapes.Path>(thumb, "Check").Stroke));
        });

    [Theory]
    [InlineData("MasterToggleSwitch")]
    [InlineData("ModernToggleSwitch")]
    [InlineData("MenuToggleSwitch")]
    [InlineData("MiniToggle")]
    public void EverySharedSwitchPaintsThePaletteTokens(string styleKey)
    {
        PromptStackWindowTests.RunInSta(() =>
        {
            var previous = ThemeManager.CurrentTheme;
            try
            {
                foreach (var theme in Enum.GetValues<AppTheme>())
                {
                    ThemeManager.Apply(theme);
                    // Apply repaints the accent positions from the active tint,
                    // so the checked track is the tint, not the palette default.
                    var (accent, accentInk) = AccentTints.For(theme, ThemeManager.AccentTint);
                    var palette = ThemeManager.Get(theme);

                    foreach (var isChecked in new[] { false, true })
                    {
                        var (track, thumb, checkStroke) = PaintedSwitch(styleKey, isChecked);
                        // The checked track is the live accent; the off track
                        // is the face's SwitchTrack. The thumb is always white
                        // and the check always the dark SwitchCheck ink, on both
                        // states, so the stroke reads on the white disc.
                        var expectedTrack = isChecked ? accent : palette.SwitchTrack;
                        Assert.Equal(expectedTrack, track);
                        Assert.Equal(palette.SwitchThumb, thumb);
                        Assert.Equal(palette.SwitchCheck, checkStroke);

                        // Off: the white disc must separate from the track. On:
                        // the disc sits on the accent, so the check is what
                        // reads, against the white disc itself.
                        var (fg, bg, what) = isChecked
                            ? (checkStroke, thumb, "check on thumb")
                            : (thumb, track, "thumb on track");
                        var ratio = Contrast(fg, bg);
                        Assert.True(ratio >= 3.0, $"{styleKey}/{theme}/checked={isChecked}: {what} is {ratio:F2}:1");
                    }
                }
            }
            finally
            {
                ThemeManager.Apply(previous);
            }
        });
    }

    /// <summary>
    /// Every switch shares one template, so the value the user sees cannot
    /// depend on which screen the switch is on.
    /// </summary>
    [Fact]
    public void EverySwitchStylePaintsTheSameThumb()
    {
        PromptStackWindowTests.RunInSta(() =>
        {
            var previous = ThemeManager.CurrentTheme;
            try
            {
                foreach (var theme in Enum.GetValues<AppTheme>())
                {
                    ThemeManager.Apply(theme);
                    var reference = PaintedSwitch("ModernToggleSwitch", isChecked: false);

                    foreach (var key in new[] { "MasterToggleSwitch", "MenuToggleSwitch", "MiniToggle" })
                    {
                        Assert.Equal(reference, PaintedSwitch(key, isChecked: false));
                    }
                }
            }
            finally
            {
                ThemeManager.Apply(previous);
            }
        });
    }
}

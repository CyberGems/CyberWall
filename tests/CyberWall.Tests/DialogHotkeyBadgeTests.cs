using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using CyberWall.UI.Controls;

namespace CyberWall.Tests;

/// <summary>
/// A keycap badge promises the user a working shortcut. These guards keep the
/// promise honest: every badge sits inside a button that really handles the key
/// (IsDefault for Enter, IsCancel or a PreviewKeyDown handler for Escape), and
/// no dialog button loses its badge when the language refreshes its label.
/// </summary>
public class DialogHotkeyBadgeTests
{
    private static string DialogsDirectory()
    {
        var root = StringsTests.RepositoryRoot();
        return Path.Combine(root, "src", "CyberWall.UI", "Dialogs");
    }

    private static IEnumerable<(string Name, string Xaml, string Code)> DialogSources()
    {
        foreach (var file in Directory.EnumerateFiles(DialogsDirectory(), "*.xaml"))
        {
            var code = Path.ChangeExtension(file, null) + ".xaml.cs";
            yield return (
                Path.GetFileNameWithoutExtension(file),
                File.ReadAllText(file),
                File.Exists(code) ? File.ReadAllText(code) : string.Empty);
        }
    }

    /// <summary>
    /// Reads each button that hosts a HotkeyBadge and checks the button's own
    /// attributes carry the shortcut the badge advertises.
    /// </summary>
    [Fact]
    public void EveryBadgeSitsOnAButtonThatHandlesItsKey()
    {
        var offenders = new List<string>();

        foreach (var (name, xaml, code) in DialogSources())
        {
            foreach (Match match in Regex.Matches(xaml, @"<Button\b(?<attrs>(?:[^>""]|""[^""]*"")*?)(?<!/)>(?<body>.*?)</Button>",
                         RegexOptions.Singleline))
            {
                var attrs = match.Groups["attrs"].Value;
                var body = match.Groups["body"].Value;
                if (!body.Contains("HotkeyBadge", StringComparison.Ordinal)) continue;

                var buttonName = Regex.Match(attrs, @"x:Name=""([^""]+)""").Groups[1].Value;
                if (body.Contains("Kind=\"Enter\"", StringComparison.Ordinal))
                {
                    if (!attrs.Contains("IsDefault=\"True\"", StringComparison.Ordinal) &&
                        !attrs.Contains("AcceleratorKey=\"Enter\"", StringComparison.Ordinal))
                    {
                        offenders.Add($"{name}: {buttonName} shows an Enter badge but is not IsDefault");
                    }
                }

                if (body.Contains("Kind=\"Escape\"", StringComparison.Ordinal))
                {
                    var handled = attrs.Contains("IsCancel=\"True\"", StringComparison.Ordinal) ||
                                  attrs.Contains("AcceleratorKey=\"Esc\"", StringComparison.Ordinal) ||
                                  Regex.IsMatch(code, @"Key\.Escape");
                    if (!handled)
                    {
                        offenders.Add($"{name}: {buttonName} shows an Esc badge but nothing handles Escape");
                    }
                }
            }
        }

        Assert.Empty(offenders);
    }

    /// <summary>
    /// The dialog label refresh used to assign Content, which replaced the
    /// StackPanel that hosts the badge and left the button bare. Only the label
    /// TextBlock may be written.
    /// </summary>
    [Fact]
    public void LanguageRefreshNeverOverwritesABadgedButtonContent()
    {
        var offenders = new List<string>();

        foreach (var (name, xaml, code) in DialogSources())
        {
            var badgedButtons = Regex.Matches(xaml, @"<Button\b(?<attrs>(?:[^>""]|""[^""]*"")*?)(?<!/)>(?<body>.*?)</Button>",
                    RegexOptions.Singleline)
                .Where(m => m.Groups["body"].Value.Contains("HotkeyBadge", StringComparison.Ordinal))
                .Select(m => Regex.Match(m.Groups["attrs"].Value, @"x:Name=""([^""]+)""").Groups[1].Value)
                .Where(n => !string.IsNullOrEmpty(n))
                .ToList();

            foreach (var button in badgedButtons)
            {
                if (Regex.IsMatch(code, @"\b" + Regex.Escape(button) + @"\.Content\s*="))
                {
                    offenders.Add($"{name}: {button}.Content is assigned in code, dropping its badge");
                }
            }
        }

        Assert.Empty(offenders);
    }

    /// <summary>
    /// The badge control itself: an Esc keycap reads "Esc", the Enter keycap
    /// draws the arrow, and a free-form Text overrides both.
    /// </summary>
    [Fact]
    public void TheBadgeDrawsTheKeycapItsKindAsksFor()
    {
        PromptStackWindowTests.RunInSta(() =>
        {
            var esc = new HotkeyBadge { Kind = HotkeyBadgeKind.Escape };
            Assert.Equal("Esc", Assert.IsType<TextBlock>(esc.Child).Text);

            var enter = new HotkeyBadge { Kind = HotkeyBadgeKind.Enter };
            Assert.IsType<System.Windows.Shapes.Path>(enter.Child);

            var altU = new HotkeyBadge { Text = "Alt+U" };
            Assert.Equal("Alt+U", Assert.IsType<TextBlock>(altU.Child).Text);
        });
    }
}

using System.IO;
using System.Text.RegularExpressions;

namespace CyberWall.Tests;

/// <summary>
/// A ModernToggleSwitch is a bare CheckBox, so a screen reader announces it as an unnamed
/// checkbox unless it is tied to the title of its row. Every toggle had this gap except the
/// update-notifications one, and a new toggle would silently reintroduce it.
/// </summary>
public class SettingsAccessibilityTests
{
    private static readonly Regex ToggleElement = new(@"<CheckBox\b[^>]*?/?>", RegexOptions.Singleline);
    private static readonly Regex LabeledByTarget = new(@"AutomationProperties\.LabeledBy=""\{Binding ElementName=([A-Za-z_][A-Za-z0-9_]*)\}""");

    [Fact]
    public void EveryToggleSwitchIsLabelledByItsRowTitle()
    {
        var offenders = new List<string>();

        foreach (var file in SourceFiles())
        {
            var text = File.ReadAllText(file);
            foreach (Match toggle in ToggleElement.Matches(text))
            {
                if (!toggle.Value.Contains("ModernToggleSwitch", StringComparison.Ordinal))
                    continue;

                var name = Regex.Match(toggle.Value, @"x:Name=""([^""]+)""").Groups[1].Value;
                var label = LabeledByTarget.Match(toggle.Value);

                if (!label.Success)
                {
                    offenders.Add($"{Path.GetFileName(file)}: {name} has no AutomationProperties.LabeledBy.");
                    continue;
                }

                // A LabeledBy that points at a missing element yields no accessible name
                // at all, which is worse than no attribute because it looks handled.
                var target = label.Groups[1].Value;
                if (!text.Contains($"x:Name=\"{target}\"", StringComparison.Ordinal))
                    offenders.Add($"{Path.GetFileName(file)}: {name} is labelled by '{target}', which does not exist.");
            }
        }

        Assert.Empty(offenders);
    }

    private static IEnumerable<string> SourceFiles()
    {
        var root = StringsTests.RepositoryRoot();
        return Directory.EnumerateFiles(Path.Combine(root, "src"), "*.xaml", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase))
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase));
    }
}

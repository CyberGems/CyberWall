using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using System.Xml.Linq;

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

    /// <summary>
    /// Every main row on the Settings page opens with its glyph tile. When the toast rows
    /// shipped without one they broke the visual rhythm of the card, so a new main row
    /// must bring its icon. Indented sub-rows stay exempt: they hang under a main row
    /// and have no icon of their own.
    /// </summary>
    [Fact]
    public void EveryMainSettingsRowStartsWithAnIcon()
    {
        XNamespace xaml = "http://schemas.microsoft.com/winfx/2006/xaml";
        var path = Path.Combine(StringsTests.RepositoryRoot(), "src", "CyberWall.UI", "Views", "SettingsView.xaml");
        var doc = XDocument.Load(path);
        var pageContent = doc.Descendants().First(e => e.Name.LocalName == "ScrollViewer").Elements().First();

        var checkedRows = 0;
        var offenders = new List<string>();
        foreach (var row in doc.Descendants().Where(e => e.Name.LocalName == "Grid"))
        {
            var name = (string?)row.Attribute(xaml + "Name");
            if (name is null || !name.EndsWith("Row", StringComparison.Ordinal)) continue;
            if (IsIndented(row, pageContent)) continue;

            checkedRows++;
            if (!StartsWithIcon(row))
                offenders.Add($"{name} has no icon tile.");
        }

        Assert.True(checkedRows >= 15, $"Expected to find the main settings rows, checked {checkedRows}.");
        Assert.Empty(offenders);
    }

    private static bool IsIndented(XElement row, XElement pageContent)
    {
        for (var e = row; e is not null && e != pageContent; e = e.Parent)
        {
            if (LeftMargin(e) > 0) return true;
        }
        return false;
    }

    private static double LeftMargin(XElement element)
    {
        var raw = (string?)element.Attribute("Margin");
        if (string.IsNullOrWhiteSpace(raw)) return 0;
        var left = raw.Split(',')[0].Trim();
        return double.TryParse(left, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ? value : 0;
    }

    private static bool StartsWithIcon(XElement row)
    {
        var first = row.Elements().FirstOrDefault(e =>
            e.Name.LocalName is not ("Grid.ColumnDefinitions" or "Grid.RowDefinitions"));
        if (first is null || first.Name.LocalName != "Border") return false;

        var glyph = first.Descendants().FirstOrDefault(d => d.Name.LocalName == "Path");
        return glyph is not null && !string.IsNullOrWhiteSpace((string?)glyph.Attribute("Data"));
    }

    private static IEnumerable<string> SourceFiles()
    {
        var root = StringsTests.RepositoryRoot();
        return Directory.EnumerateFiles(Path.Combine(root, "src"), "*.xaml", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase))
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase));
    }
}

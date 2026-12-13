using System.Text.RegularExpressions;
using CyberWall.Common.I18n;

namespace CyberWall.Tests;

/// <summary>
/// Guards the translation catalogs and the way the interface reads them.
/// A key used in the code but missing from a catalog renders the raw key, and a
/// hardcoded string renders in one language only; both are easy to introduce and
/// hard to notice, so the whole source tree is checked here.
/// </summary>
public class StringsTests
{
    private static readonly Regex CallPattern = new(@"Strings\.T\(\s*""([A-Za-z0-9_]+)""", RegexOptions.Compiled);
    private static readonly Regex XamlBindingPattern = new(@"\{\s*Binding\s+\[([A-Za-z0-9_]+)\]", RegexOptions.Compiled);
    private static readonly Regex XamlAttributePattern = new(
        @"\b(Text|Content|Header|ToolTip|Caption|Watermark|AutomationProperties\.Name|AutomationProperties\.HelpText)=""([^""]*)""", RegexOptions.Compiled);

    /// <summary>
    /// Values that may stay literal because they carry no translatable text:
    /// numbers, glyphs, brand names, technical acronyms, and design-time samples
    /// the code overwrites as soon as the surface loads.
    /// </summary>
    private static readonly Regex[] AllowedLiterals =
    [
        new(@"^[^A-Za-zÀ-ÿ]*$"),
        new(@"^(CyberWall|CyberGems|Cyber|Wall|WFP|PID|INFO|US|Top \d+)$"),
        new(@"^©.*$"),
        new(@"^App Name$"),
        new(@"^C:\\.*$"),
        new(@"^(Wi-Fi / Ethernet|TCP • .*)$"),
        new(@"^[▲▼↓↑]?\s*\d+(\.\d+)?\s*(B|KB|MB|GB)(/s)?$"),
        new(@"^[↓↑▲]\s*\d+(\.\d+)?\s*B/s(\s+[↓↑]\s*\d+(\.\d+)?\s*B/s)?$"),
        new(@"^-?\d+s$"),
        new(@"^\d{1,2}:\d{2}$"),
    ];

    [Fact]
    public void EveryShippedCatalogLoads()
    {
        Assert.Empty(Strings.LoadProblems);
    }

    [Fact]
    public void EveryLanguageIsListedExactlyOnce()
    {
        Assert.NotEmpty(Languages.All);
        Assert.Contains(Languages.Default, Languages.All);
        Assert.Equal(Languages.All.Count, Languages.All.Select(l => l.Code).Distinct().Count());
        Assert.All(Languages.All, l =>
        {
            Assert.False(string.IsNullOrWhiteSpace(l.Code));
            Assert.False(string.IsNullOrWhiteSpace(l.NativeName));
            Assert.False(string.IsNullOrWhiteSpace(l.CultureName));
            Assert.False(string.IsNullOrWhiteSpace(l.InnoName));
            Assert.False(string.IsNullOrWhiteSpace(l.InnoMessagesFile));
        });
    }

    [Fact]
    public void EveryKeyExistsInEveryLanguage()
    {
        var missing = new List<string>();
        foreach (var key in Strings.Keys)
        {
            foreach (var language in Languages.All)
            {
                var value = Strings.Get(key, language);
                if (string.IsNullOrWhiteSpace(value))
                {
                    missing.Add($"{language.Code}: {key}");
                }
            }
        }

        Assert.Empty(missing);
    }

    [Fact]
    public void PlaceholdersMatchTheEnglishReference()
    {
        var mismatched = new List<string>();
        foreach (var key in Strings.Keys)
        {
            var reference = Signature(Strings.Get(key, Languages.Default));
            foreach (var language in Languages.All)
            {
                if (Signature(Strings.Get(key, language)) != reference)
                {
                    mismatched.Add($"{language.Code}: {key}");
                }
            }
        }

        Assert.Empty(mismatched);
    }

    [Fact]
    public void EveryKeyUsedInTheCodeExistsInTheCatalog()
    {
        var known = Strings.Keys.ToHashSet(StringComparer.Ordinal);
        var missing = new List<string>();

        foreach (var file in SourceFiles())
        {
            var text = File.ReadAllText(file);
            foreach (Match match in CallPattern.Matches(text))
            {
                var key = match.Groups[1].Value;
                if (!known.Contains(key)) missing.Add($"{Path.GetFileName(file)}: {key}");
            }

            if (file.EndsWith(".xaml", StringComparison.OrdinalIgnoreCase))
            {
                foreach (Match match in XamlBindingPattern.Matches(text))
                {
                    var key = match.Groups[1].Value;
                    if (!known.Contains(key)) missing.Add($"{Path.GetFileName(file)}: {key}");
                }
            }
        }

        Assert.Empty(missing);
    }

    [Fact]
    public void EveryCatalogKeyIsUsedSomewhere()
    {
        var source = string.Join("\n", SourceFiles().Select(File.ReadAllText));
        var unused = Strings.Keys.Where(key =>
            !source.Contains($"\"{key}\"", StringComparison.Ordinal) &&
            !source.Contains($"[{key}]", StringComparison.Ordinal)
        ).ToList();

        Assert.Empty(unused);
    }

    /// <summary>
    /// Fails when a XAML file shows text that never went through the catalog.
    /// Without this, every string replaced by hand can come back in a later edit.
    /// </summary>
    [Fact]
    public void XamlHasNoHardcodedVisibleText()
    {
        var offenders = new List<string>();

        foreach (var file in SourceFiles().Where(f => f.EndsWith(".xaml", StringComparison.OrdinalIgnoreCase)))
        {
            var text = File.ReadAllText(file);
            foreach (Match match in XamlAttributePattern.Matches(text))
            {
                var value = match.Groups[2].Value;
                if (value.StartsWith('{') || string.IsNullOrWhiteSpace(value)) continue;
                if (IsAllowedLiteral(value)) continue;

                offenders.Add($"{Path.GetFileName(file)}: {match.Groups[1].Value}=\"{value}\"");
            }
        }

        Assert.Empty(offenders);
    }

    /// <summary>
    /// Fails when a translated value is glued to a literal in C#. A sentence that
    /// mixes fixed text and a value has to be one catalog key with a placeholder,
    /// because word order and spacing change between languages: the statistics
    /// labels painted "Saliente (Outbound)" for that reason, and the peak label
    /// lost the space its locale put inside "60 s".
    /// </summary>
    [Fact]
    public void TranslatedValuesAreNotConcatenatedWithLiterals()
    {
        var callThenLiteral = new Regex(
            @"Strings\.T\(\s*""[A-Za-z0-9_]+""\s*\)\s*\+\s*""[^""]*[A-Za-zÀ-ÿ][^""]*""",
            RegexOptions.Compiled);
        var literalThenCall = new Regex(
            @"""\s*[^""]*[A-Za-zÀ-ÿ][^""]*""\s*\+\s*Strings\.T\(",
            RegexOptions.Compiled);

        var offenders = new List<string>();

        foreach (var file in SourceFiles().Where(f => f.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)))
        {
            var text = File.ReadAllText(file);
            foreach (var pattern in new[] { callThenLiteral, literalThenCall })
            {
                foreach (Match match in pattern.Matches(text))
                {
                    offenders.Add($"{Path.GetFileName(file)}: {match.Value}");
                }
            }
        }

        Assert.Empty(offenders);
    }

    /// <summary>
    /// A close button drawn as a glyph announces nothing to a screen reader, so
    /// it has to carry a name of its own. The XAML one is a binding; the code
    /// path sets it on load. Either is fine, a bare "✕" is not.
    /// </summary>
    [Fact]
    public void GlyphButtonsCarryAnAccessibleName()
    {
        var button = new Regex(@"<Button\b(?<attrs>[^>]*?)(/>|>)", RegexOptions.Compiled | RegexOptions.Singleline);
        var offenders = new List<string>();

        foreach (var file in SourceFiles().Where(f => f.EndsWith(".xaml", StringComparison.OrdinalIgnoreCase)))
        {
            var text = File.ReadAllText(file);
            var codePath = Path.ChangeExtension(file, null) + ".xaml.cs";

            foreach (Match match in button.Matches(text))
            {
                var attrs = match.Groups["attrs"].Value;
                if (!attrs.Contains("Content=\"✕", StringComparison.Ordinal)) continue;
                if (attrs.Contains("AutomationProperties.Name", StringComparison.Ordinal)) continue;

                var name = Regex.Match(attrs, @"x:Name=""([^""]+)""");
                if (name.Success && File.Exists(codePath))
                {
                    var code = File.ReadAllText(codePath);
                    if (Regex.IsMatch(code, @"AutomationProperties\.SetName\(\s*" + Regex.Escape(name.Groups[1].Value) + @"\b"))
                        continue;
                }

                var line = text.Take(match.Index).Count(c => c == '\n') + 1;
                offenders.Add($"{Path.GetFileName(file)}:{line}");
            }
        }

        Assert.Empty(offenders);
    }

    [Fact]
    public void UnknownKeysReturnTheKeyInsteadOfThrowing()
    {
        Assert.Equal("ThisKeyDoesNotExist", Strings.T("ThisKeyDoesNotExist"));
    }

    private static bool IsAllowedLiteral(string value) =>
        AllowedLiterals.Any(rule => rule.IsMatch(value.Trim()));

    private static string Signature(string? text) =>
        text is null ? string.Empty : string.Join(",", Regex.Matches(text, @"\{\d+\}").Select(m => m.Value));

    private static IEnumerable<string> SourceFiles()
    {
        var root = RepositoryRoot();
        return Directory.EnumerateFiles(Path.Combine(root, "src"), "*.*", SearchOption.AllDirectories)
            .Where(f => f.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".xaml", StringComparison.OrdinalIgnoreCase))
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase))
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase))
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}I18n{Path.DirectorySeparatorChar}Strings.cs", StringComparison.OrdinalIgnoreCase));
    }

    internal static string RepositoryRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "CyberWall.slnx"))) return dir.FullName;
            dir = dir.Parent;
        }
        throw new InvalidOperationException("Could not locate the repository root.");
    }
}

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
        // Keys composed at runtime (for example "Suite_{slug}") have no literal
        // entry to match, so accept the prefix interpolation as their reference.
        var dynamicKeyPrefixes = new[] { "Suite_" };
        var unused = Strings.Keys.Where(key =>
            !source.Contains($"\"{key}\"", StringComparison.Ordinal) &&
            !source.Contains($"[{key}]", StringComparison.Ordinal) &&
            !dynamicKeyPrefixes.Any(prefix =>
                key.StartsWith(prefix, StringComparison.Ordinal) &&
                source.Contains($"\"{prefix}{{", StringComparison.Ordinal))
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

    /// <summary>
    /// A control with no text of its own must carry AutomationProperties.Name, or
    /// a screen reader announces it as "button" or "check box". ToolTip does not
    /// count: UI Automation never reads it.
    ///
    /// The rule skips three things that are not the developer's problem: a
    /// control whose text is a child TextBlock or ContentPresenter, template
    /// parts inside a ControlTemplate, and controls that get their name from
    /// code-behind (the search clear button follows its visibility that way).
    /// </summary>
    [Fact]
    public void ControlsWithNoTextOfTheirOwnCarryAName()
    {
        // Only the opening tag of the control itself. The trailing guard rejects
        // property-element tags such as <Button.Template> and <Button.ContextMenu>,
        // which share the prefix and look like a control to a loose pattern.
        var control = new Regex(
            @"<(?<type>Button|CheckBox|ComboBox|RadioButton|ToggleButton|TextBox)(?![\w.])" +
            @"(?<attrs>(?:[^>"",]|""[^""]*"")*)>",
            RegexOptions.Compiled | RegexOptions.Singleline);
        var offenders = new List<string>();

        foreach (var file in SourceFiles().Where(f => f.EndsWith(".xaml", StringComparison.OrdinalIgnoreCase)))
        {
            var text = File.ReadAllText(file);
            foreach (Match match in control.Matches(text))
            {
                var attrs = match.Groups["attrs"].Value;
                if (attrs.Contains("AutomationProperties.Name", StringComparison.Ordinal)) continue;
                // LabeledBy points at a TextBlock the user reads, which a screen
                // reader announces the same way. It is the WPF answer for a
                // combo box that has a visible label next to it.
                if (attrs.Contains("AutomationProperties.LabeledBy", StringComparison.Ordinal)) continue;

                var content = Regex.Match(attrs, @"\b(Content|Text)=""([^""]*)""");
                if (content.Success && !string.IsNullOrWhiteSpace(content.Groups[2].Value)) continue;

                // A self-closing tag carries its own "/" as the last captured
                // attribute character, because the pattern above stops at ">",
                // so that is what tells the two apart. Looking for "</Type>"
                // instead would miss the element and skip its children check.
                var body = string.Empty;
                if (!match.Groups["attrs"].Value.TrimEnd().EndsWith('/'))
                {
                    var close = text.IndexOf(
                        "</" + match.Groups["type"].Value + ">", match.Index, StringComparison.Ordinal);
                    if (close > match.Index) body = text.Substring(match.Index, close - match.Index);
                }
                if (body.Contains("<TextBlock", StringComparison.Ordinal)) continue;
                if (body.Contains("<ContentPresenter", StringComparison.Ordinal)) continue;

                // Inside a ControlTemplate the element is a part the user never
                // reaches on its own; its owner carries the name.
                var openTemplate = text.LastIndexOf("<ControlTemplate", match.Index, StringComparison.Ordinal);
                var closeTemplate = text.LastIndexOf("</ControlTemplate>", match.Index, StringComparison.Ordinal);
                if (openTemplate > closeTemplate) continue;

                var elementName = Regex.Match(attrs, @"x:Name=""([^""]+)""");
                if (elementName.Success)
                {
                    // The name is settable from code, and so is the text: a button
                    // whose Content is assigned in the code-behind announces that
                    // text, exactly like the XAML attribute would.
                    var codePath = Path.ChangeExtension(file, null) + ".xaml.cs";
                    if (File.Exists(codePath))
                    {
                        var code = File.ReadAllText(codePath);
                        var element = Regex.Escape(elementName.Groups[1].Value);
                        if (Regex.IsMatch(code, @"AutomationProperties\.SetName\(\s*" + element + @"\b")) continue;
                        if (Regex.IsMatch(code, @"\b" + element + @"\.Content\s*=\s*[^;]")) continue;
                    }
                }

                var line = text.Take(match.Index).Count(c => c == '\n') + 1;
                var id = elementName.Success ? $" x:Name={elementName.Groups[1].Value}" : string.Empty;
                offenders.Add($"{Path.GetFileName(file)}:{line} {match.Groups["type"].Value}{id}");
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

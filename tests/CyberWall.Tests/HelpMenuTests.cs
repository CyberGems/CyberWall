using System.Globalization;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Media;
using System.Xml.Linq;
using CyberWall.Common.I18n;
using CyberWall.Common.Settings;
using CyberWall.UI.Services;
using CyberWall.UI.Tray;

namespace CyberWall.Tests;

/// <summary>
/// Guards the suite Help standard in CyberWall: fixed order, separators, labels,
/// destinations, the wide unclipped tray flyout and the shared diagnostics text.
/// </summary>
public class HelpMenuTests
{
    private static readonly XNamespace Xaml = "http://schemas.microsoft.com/winfx/2006/xaml";
    private static readonly Regex BindingKey = new(@"Binding\s+\[([A-Za-z0-9_]+)\]", RegexOptions.Compiled);

    private static readonly string[] HelpLabelKeys =
    [
        "ShortcutsSheetTitle", "OnlineDocs", "Faq", "Changelog", "ReportIssue", "CopyDiagInfo",
        "GitHubStar", "Website", "Donate", "TrayMenuPinTip", "CheckForUpdates", "AboutCyberWall"
    ];

    private static readonly Dictionary<string, string[]> ExpectedLabels = new()
    {
        ["en"] = ["Keyboard shortcuts", "Online documentation", "FAQ", "Changelog", "Report an issue", "Copy diagnostic info",
            "Star on GitHub", "Official website", "Donate", "Keep visible in tray...", "Check for updates...", "About CyberWall..."],
        ["es"] = ["Atajos de teclado", "Documentación online", "Preguntas frecuentes", "Registro de cambios", "Reportar un problema", "Copiar info de diagnóstico",
            "Dar una estrella en GitHub", "Sitio web oficial", "Donar", "Mantener visible en la bandeja...", "Buscar actualizaciones...", "Acerca de CyberWall..."],
        ["de"] = ["Tastaturkürzel", "Online-Dokumentation", "FAQ", "Änderungsprotokoll", "Ein Problem melden", "Diagnoseinformationen kopieren",
            "Auf GitHub mit Stern markieren", "Offizielle Website", "Spenden", "Im Infobereich sichtbar halten...", "Nach Updates suchen...", "Über CyberWall..."],
        ["fr"] = ["Raccourcis clavier", "Documentation en ligne", "FAQ", "Journal des modifications", "Signaler un problème", "Copier les informations de diagnostic",
            "Ajouter une étoile sur GitHub", "Site officiel", "Faire un don", "Garder visible dans la zone de notification...", "Rechercher des mises à jour...", "À propos de CyberWall..."],
        ["it"] = ["Scorciatoie da tastiera", "Documentazione online", "FAQ", "Registro modifiche", "Segnala un problema", "Copia informazioni diagnostiche",
            "Aggiungi una stella su GitHub", "Sito ufficiale", "Dona", "Mantieni visibile nell'area di notifica...", "Controlla aggiornamenti...", "Informazioni su CyberWall..."],
        ["pt-BR"] = ["Atalhos de teclado", "Documentação online", "Perguntas frequentes", "Registro de alterações", "Relatar um problema", "Copiar informações de diagnóstico",
            "Dar uma estrela no GitHub", "Site oficial", "Doar", "Manter visível na bandeja do sistema...", "Verificar atualizações...", "Sobre o CyberWall..."],
    };

    private static string ReadSource(string relativePath)
        => File.ReadAllText(Path.Combine(StringsTests.RepositoryRoot(), relativePath));

    private static string BindingKeyOf(XElement element, string attribute)
    {
        var value = element.Attribute(attribute)?.Value ?? "";
        var match = BindingKey.Match(value);
        Assert.True(match.Success, $"'{attribute}' is not bound to a catalog key: {value}");
        return match.Groups[1].Value;
    }

    private static List<string> DirectTokens(XElement container)
    {
        var tokens = new List<string>();
        foreach (var child in container.Elements())
        {
            if (child.Name.LocalName == "MenuItem")
            {
                tokens.Add("item:" + BindingKeyOf(child, "Header"));
            }
            else if (child.Name.LocalName == "Button")
            {
                var label = child.Descendants()
                    .Where(e => e.Name.LocalName == "TextBlock")
                    .Select(e => e.Attribute("Text")?.Value ?? "")
                    .FirstOrDefault(value => value.StartsWith("{Binding", StringComparison.Ordinal)) ?? "";
                var match = BindingKey.Match(label);
                Assert.True(match.Success, $"Tray Help button has no bound label: {child.Attribute(Xaml + "Name")?.Value}");
                tokens.Add("item:" + match.Groups[1].Value);
            }
            else if (child.Name.LocalName is "Separator" or "Border")
            {
                tokens.Add("sep");
            }
        }
        return tokens;
    }

    [Fact]
    public void CatalogsUseTheStandardHelpLabelsInAllSixLanguages()
    {
        var failures = new List<string>();
        foreach (var language in Languages.All)
        {
            Assert.True(ExpectedLabels.TryGetValue(language.Code, out var expected), $"No expected labels for {language.Code}");
            for (var i = 0; i < HelpLabelKeys.Length; i++)
            {
                var actual = Strings.Get(HelpLabelKeys[i], language);
                if (actual != expected![i])
                    failures.Add($"{language.Code} {HelpLabelKeys[i]}: expected '{expected[i]}', got '{actual}'");
            }
            foreach (var retired in new[] { "HelpDocumentation", "DocumentationWiki" })
                if (Strings.Keys.Contains(retired))
                    failures.Add($"Retired key {retired} is still in the catalogs");
        }
        Assert.Empty(failures);
    }

    [Fact]
    public void TrayHelpTriggerAnnouncesTheLocalizedHelpLabel()
    {
        var xamlPath = Path.Combine(StringsTests.RepositoryRoot(), "src", "CyberWall.UI", "Tray", "TrayContextMenuWindow.xaml");
        var root = XDocument.Load(xamlPath).Root!;
        var trigger = root.Descendants().Single(e => e.Attribute(Xaml + "Name")?.Value == "HelpBtn");
        Assert.Equal("Help", BindingKeyOf(trigger, "AutomationProperties.Name"));
    }

    [Fact]
    public void TrayHelpFlyoutFollowsFixedOrderAndUsesTheStandardIcons()
    {
        var xamlPath = Path.Combine(StringsTests.RepositoryRoot(), "src", "CyberWall.UI", "Tray", "TrayContextMenuWindow.xaml");
        var root = XDocument.Load(xamlPath).Root!;
        var window = root;
        Assert.Equal(TrayContextMenuWindow.WindowDipWidth, double.Parse(window.Attribute("Width")!.Value, CultureInfo.InvariantCulture));
        var stage = root.Descendants().Single(e => e.Attribute(Xaml + "Name")?.Value == "StageGrid");
        var columnDefinitions = stage.Elements().Single(e => e.Name.LocalName == "Grid.ColumnDefinitions");
        var widths = columnDefinitions.Elements()
            .Where(e => e.Name.LocalName == "ColumnDefinition")
            .Select(e => double.Parse(e.Attribute("Width")!.Value, CultureInfo.InvariantCulture))
            .ToArray();
        Assert.Equal([260d, 4d, TrayContextMenuWindow.FlyoutDipWidth], widths);

        var helpFlyout = root.Descendants().Single(e => e.Attribute(Xaml + "Name")?.Value == "HelpFlyout");
        Assert.DoesNotContain(helpFlyout.Descendants(), e => e.Attribute("TextTrimming")?.Value == "CharacterEllipsis");
        var helpCard = helpFlyout.Elements().Where(e => e.Name.LocalName == "Border").Last();
        var stack = helpCard.Elements().Single(e => e.Name.LocalName == "StackPanel");
        var tokens = DirectTokens(stack);
        var expected = new[]
        {
            "item:ShortcutsSheetTitle", "item:OnlineDocs", "item:Faq", "item:Changelog", "item:ReportIssue", "item:CopyDiagInfo",
            "sep", "item:GitHubStar", "item:Website", "item:Donate", "sep", "item:TrayMenuPinTip", "sep",
            "item:CheckForUpdates", "item:AboutCyberWall",
        };
        Assert.Equal(expected, tokens);

        // The website row uses the suite diamond, never a globe.
        var website = helpFlyout.Descendants().Single(e => e.Attribute(Xaml + "Name")?.Value == "SubWebsiteBtn");
        var websitePath = website.Descendants().Single(e => e.Name.LocalName == "Path").Attribute("Data")!.Value;
        Assert.Contains("M 6 3 H 18 L 22 9 L 12 21 L 2 9 Z", websitePath);
        Assert.DoesNotContain("A 10 10 0 1 0 12 22", websitePath);
    }

    [Fact]
    public void MoreHelpSubmenuFollowsFixedOrderAndOmitsDonate()
    {
        var xamlPath = Path.Combine(StringsTests.RepositoryRoot(), "src", "CyberWall.UI", "MainWindow.xaml");
        var root = XDocument.Load(xamlPath).Root!;
        var menu = root.Descendants().Single(e => e.Attribute(Xaml + "Name")?.Value == "MoreOptionsMenu");
        var topItems = menu.Elements()
            .Where(e => e.Name.LocalName == "MenuItem")
            .Select(e => e.Attribute(Xaml + "Name")?.Value)
            .ToArray();
        Assert.Contains("MoreDonateItem", topItems);
        if (topItems.Length > 0)
            Assert.Equal("MoreDonateItem", topItems[0]);
        Assert.DoesNotContain("MoreStarItem", topItems);
        Assert.DoesNotContain("MoreAboutItem", topItems);
        Assert.DoesNotContain("MoreCheckUpdatesItem", topItems);

        var help = menu.Descendants().Single(e => e.Attribute(Xaml + "Name")?.Value == "MoreHelpItem");
        Assert.Equal("Help", BindingKeyOf(help, "Header"));
        var tokens = DirectTokens(help);
        Assert.Equal(new[]
        {
            "item:ShortcutsSheetTitle", "item:OnlineDocs", "item:Faq", "item:Changelog", "item:ReportIssue", "item:CopyDiagInfo",
            "sep", "item:GitHubStar", "item:Website", "sep", "item:TrayMenuPinTip", "sep",
            "item:CheckForUpdates", "item:AboutCyberWall",
        }, tokens);
        var moreWebsite = help.Descendants().Single(e => e.Attribute(Xaml + "Name")?.Value == "MoreWebsiteItem");
        Assert.Contains("M 6 3 H 18 L 22 9 L 12 21 L 2 9 Z", moreWebsite.Descendants().Single(e => e.Name.LocalName == "Path").Attribute("Data")!.Value);
    }

    [Fact]
    public void HelpLabelsFitTheWideFlyoutInEveryLanguageWithoutTrimming()
    {
        PromptStackWindowTests.RunInSta(() =>
        {
            // 360 DIP minus the flyout border (1.5 each side), stack margins (12 each side),
            // button padding (8 each side), and the icon box plus its right margin (15 + 10).
            var available = TrayContextMenuWindow.FlyoutDipWidth - 3 - 24 - 16 - 25;
            var typeface = new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
            var failures = new List<string>();
            foreach (var language in Languages.All)
            {
                var culture = CultureInfo.GetCultureInfo(language.CultureName);
                foreach (var key in HelpLabelKeys)
                {
                    var text = Strings.Get(key, language);
                    var formatted = new FormattedText(text, culture, FlowDirection.LeftToRight, typeface, 11.5, Brushes.Black, 1.0);
                    var width = formatted.WidthIncludingTrailingWhitespace;
                    if (width > available)
                        failures.Add($"{language.Code} {key}: {width:0.0} DIP > {available:0.0} DIP ('{text}')");
                }
            }
            Assert.Empty(failures);
        });
    }

    [Fact]
    public void SharedDiagnosticReportContainsTheAppDetails()
    {
        var settings = new AppSettings
        {
            Language = Languages.Spanish,
            FirewallEnabled = false,
            RunAtStartup = true,
            AutoCheckForUpdates = false,
            AutoBackupEnabled = true,
        };
        var report = DiagnosticReport.Build(null, settings);
        Assert.Contains("CyberWall diagnostic report", report);
        Assert.Contains("- Version:", report);
        Assert.Contains("- OS:", report);
        Assert.Contains("- Language: es", report);
        Assert.Contains("- Theme:", report);
        Assert.Contains("- Firewall enabled: Off (Ask)", report);
        Assert.Contains("- Run at startup: On", report);
        Assert.Contains("- Auto-backups: On", report);
        Assert.Contains("- Check for updates on startup: Off", report);
        Assert.Contains("- Runtime:", report);
        Assert.Contains("- Local time:", report);
    }
}

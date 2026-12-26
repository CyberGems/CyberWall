/**
 * Static guard for the suite Help standard in CyberWall.
 *
 * Pins the tray Help flyout and the in-window More Help submenu order,
 * separators, labels, icons and destinations, the shared links and diagnostics
 * helpers, the About copy-diagnostics label, the wide unclipped tray flyout and
 * all six localized catalogs.
 *
 * Usage: node scripts/check-help.mjs
 */
import fs from 'node:fs';
import path from 'node:path';

const root = path.resolve(import.meta.dirname, '..');
const read = (rel) => fs.readFileSync(path.join(root, rel), 'utf8').replace(/\r\n/g, '\n');
const normalize = (text) => text.replace(/\r\n/g, '\n');
const problems = [];
const check = (condition, message) => {
  if (!condition) problems.push(message);
};

const LANGS = ['en', 'es', 'de', 'fr', 'it', 'pt-BR'];

const LABELS = {
  en: {
    ShortcutsSheetTitle: 'Keyboard shortcuts', OnlineDocs: 'Online documentation', Faq: 'FAQ',
    Changelog: 'Changelog', ReportIssue: 'Report an issue', CopyDiagInfo: 'Copy diagnostic info',
    GitHubStar: 'Star on GitHub', Website: 'Official website', Donate: 'Donate',
    TrayMenuPinTip: 'Keep visible in tray...', CheckForUpdates: 'Check for updates...',
    AboutCyberWall: 'About CyberWall...',
  },
  es: {
    ShortcutsSheetTitle: 'Atajos de teclado', OnlineDocs: 'Documentación online', Faq: 'Preguntas frecuentes',
    Changelog: 'Registro de cambios', ReportIssue: 'Reportar un problema', CopyDiagInfo: 'Copiar info de diagnóstico',
    GitHubStar: 'Dar una estrella en GitHub', Website: 'Sitio web oficial', Donate: 'Donar',
    TrayMenuPinTip: 'Mantener visible en la bandeja...', CheckForUpdates: 'Buscar actualizaciones...',
    AboutCyberWall: 'Acerca de CyberWall...',
  },
  de: {
    ShortcutsSheetTitle: 'Tastaturkürzel', OnlineDocs: 'Online-Dokumentation', Faq: 'FAQ',
    Changelog: 'Änderungsprotokoll', ReportIssue: 'Ein Problem melden', CopyDiagInfo: 'Diagnoseinformationen kopieren',
    GitHubStar: 'Auf GitHub mit Stern markieren', Website: 'Offizielle Website', Donate: 'Spenden',
    TrayMenuPinTip: 'Im Infobereich sichtbar halten...', CheckForUpdates: 'Nach Updates suchen...',
    AboutCyberWall: 'Über CyberWall...',
  },
  fr: {
    ShortcutsSheetTitle: 'Raccourcis clavier', OnlineDocs: 'Documentation en ligne', Faq: 'FAQ',
    Changelog: 'Journal des modifications', ReportIssue: 'Signaler un problème', CopyDiagInfo: 'Copier les informations de diagnostic',
    GitHubStar: 'Ajouter une étoile sur GitHub', Website: 'Site officiel', Donate: 'Faire un don',
    TrayMenuPinTip: 'Garder visible dans la zone de notification...', CheckForUpdates: 'Rechercher des mises à jour...',
    AboutCyberWall: 'À propos de CyberWall...',
  },
  it: {
    ShortcutsSheetTitle: 'Scorciatoie da tastiera', OnlineDocs: 'Documentazione online', Faq: 'FAQ',
    Changelog: 'Registro modifiche', ReportIssue: 'Segnala un problema', CopyDiagInfo: 'Copia informazioni diagnostiche',
    GitHubStar: 'Aggiungi una stella su GitHub', Website: 'Sito ufficiale', Donate: 'Dona',
    TrayMenuPinTip: "Mantieni visibile nell'area di notifica...", CheckForUpdates: 'Controlla aggiornamenti...',
    AboutCyberWall: 'Informazioni su CyberWall...',
  },
  'pt-BR': {
    ShortcutsSheetTitle: 'Atalhos de teclado', OnlineDocs: 'Documentação online', Faq: 'Perguntas frequentes',
    Changelog: 'Registro de alterações', ReportIssue: 'Relatar um problema', CopyDiagInfo: 'Copiar informações de diagnóstico',
    GitHubStar: 'Dar uma estrela no GitHub', Website: 'Site oficial', Donate: 'Doar',
    TrayMenuPinTip: 'Manter visível na bandeja do sistema...', CheckForUpdates: 'Verificar atualizações...',
    AboutCyberWall: 'Sobre o CyberWall...',
  },
};

const EXPECTED_KEYS = [
  'ShortcutsSheetTitle', 'OnlineDocs', 'Faq', 'Changelog', 'ReportIssue', 'CopyDiagInfo',
  'GitHubStar', 'Website', 'Donate', 'TrayMenuPinTip', 'CheckForUpdates', 'AboutCyberWall',
];

// --- Tray Help flyout: width, order, separators, actions, glyphs ---
const trayXaml = normalize(read('src/CyberWall.UI/Tray/TrayContextMenuWindow.xaml'));
check(/<Window[^>]*\bWidth="664"/.test(trayXaml), 'tray window width must be 664 DIP');
check(/<ColumnDefinition Width="260"\/>\s*<ColumnDefinition Width="4"\/>\s*<ColumnDefinition Width="360"\/>/.test(trayXaml),
  'tray stage columns must be 260 / 4 / 360');
const helpStart = trayXaml.indexOf('<Grid x:Name="HelpFlyout"');
const helpEnd = trayXaml.indexOf('<!-- FLYOUT 3:', helpStart);
check(helpStart !== -1 && helpEnd > helpStart, 'HelpFlyout block not found');
const helpBlock = helpStart !== -1 && helpEnd > helpStart ? trayXaml.slice(helpStart, helpEnd) : '';
check(!/TextTrimming\s*=\s*"CharacterEllipsis"/.test(helpBlock), 'tray Help labels must not be trimmed');
const trayTokens = [];
for (const match of helpBlock.matchAll(/<Button x:Name="([^"]+)"[\s\S]*?<\/Button>|<Border Height="1" Background="\{DynamicResource BorderBrush\}" Margin="4,4,4,4"/g)) {
  if (!match[1]) {
    trayTokens.push('sep');
    continue;
  }
  const button = match[0];
  const key = button.match(/Text="\{Binding \[([^\]]+)\]/)?.[1] ?? null;
  const click = button.match(/Click="([^"]+)"/)?.[1] ?? null;
  trayTokens.push(`item:${match[1]}:${key}:${click}`);
}
const expectedTrayTokens = [
  'item:SubShortcutsBtn:ShortcutsSheetTitle:SubShortcuts_Click',
  'item:SubHelpBtn:OnlineDocs:SubHelp_Click',
  'item:SubFaqBtn:Faq:SubFaq_Click',
  'item:SubChangelogBtn:Changelog:SubChangelog_Click',
  'item:SubIssuesBtn:ReportIssue:SubIssues_Click',
  'item:SubDiagBtn:CopyDiagInfo:SubDiag_Click',
  'sep',
  'item:SubStarBtn:GitHubStar:SubStar_Click',
  'item:SubWebsiteBtn:Website:SubWebsite_Click',
  'item:SubDonateBtn:Donate:SubDonate_Click',
  'sep',
  'item:SubTrayPinBtn:TrayMenuPinTip:SubTrayPin_Click',
  'sep',
  'item:SubCheckUpdateBtn:CheckForUpdates:SubCheckUpdate_Click',
  'item:SubAboutBtn:AboutCyberWall:SubAbout_Click',
];
check(JSON.stringify(trayTokens) === JSON.stringify(expectedTrayTokens),
  `tray Help rows differ from the standard: ${JSON.stringify(trayTokens)}`);
const websiteButton = helpBlock.match(/<Button x:Name="SubWebsiteBtn"[\s\S]*?<\/Button>/)?.[0] ?? '';
check(websiteButton.includes('M 6 3 H 18 L 22 9 L 12 21 L 2 9 Z'), 'tray website row must use the suite diamond glyph');
check(!websiteButton.includes('A 10 10 0 1 0 12 22'), 'tray website row must not use a globe');
const issuesButton = helpBlock.match(/<Button x:Name="SubIssuesBtn"[\s\S]*?<\/Button>/)?.[0] ?? '';
check(issuesButton.includes('M9 7.13v-1a3 3 0 1 1 6 0v1') && issuesButton.includes('M12 20c-3.3 0-6-2.7-6-6v-3a4 4 0 0 1 4-4h4a4 4 0 0 1 4 4v3c0 3.3-2.7 6-6 6z'),
  'tray Report an issue row must use the bug glyph');
const diagButton = helpBlock.match(/<Button x:Name="SubDiagBtn"[\s\S]*?<\/Button>/)?.[0] ?? '';
check(diagButton.includes('<Rectangle Canvas.Left="5" Canvas.Top="4"') && diagButton.includes('M9 2h6v3H9z'),
  'tray Copy diagnostic info row must use the clipboard glyph');

// --- Tray code-behind: links, diagnostics and labels ---
const trayCode = normalize(read('src/CyberWall.UI/Tray/TrayContextMenuWindow.xaml.cs'));
for (const fragment of [
  'internal const double FlyoutDipWidth = 360.0;',
  'SubShortcutsText.Text = Strings.T("ShortcutsSheetTitle");',
  'SubHelpText.Text = Strings.T("OnlineDocs");',
  'SubIssuesText.Text = Strings.T("ReportIssue");',
  'SubDiagText.Text = Strings.T("CopyDiagInfo");',
  'SubAboutText.Text = Strings.T("AboutCyberWall");',
  'OpenUrl(HelpLinks.WikiUrl);',
  'OpenUrl(HelpLinks.FaqUrl);',
  'OpenUrl(HelpLinks.ChangelogUrl);',
  'OpenUrl(HelpLinks.IssuesUrl);',
  'OpenUrl(HelpLinks.WebsiteUrl);',
  'OpenUrl(HelpLinks.DonateUrl);',
  'DiagnosticReport.TryCopyToClipboard(_mainWindow, App.Settings);',
]) {
  check(trayCode.includes(fragment), `tray code-behind missing: ${fragment}`);
}
check(!trayCode.includes('/releases'), 'tray Help must not link to /releases');
check(!trayCode.includes('new AppSettings'), 'tray Help diagnostics must not build a throwaway settings object');

// --- In-app More Help: native submenu order, no Donate inside Help ---
const mainXaml = normalize(read('src/CyberWall.UI/MainWindow.xaml'));
const mainLines = mainXaml.split('\n');
const helpStartLine = mainLines.findIndex((line) => line.includes('x:Name="MoreHelpItem"'));
const exitLine = mainLines.findIndex((line, index) => index > helpStartLine && line.includes('x:Name="MoreExitItem"'));
check(helpStartLine !== -1 && exitLine > helpStartLine, 'MoreHelpItem block not found');
const baseIndent = (mainLines[helpStartLine].match(/^ */) ?? [''])[0].length;
const moreTokens = [];
if (helpStartLine !== -1 && exitLine > helpStartLine) {
  check(mainLines[helpStartLine].includes('Header="{Binding [Help],'), 'More Help trigger must use the Help key');
  for (const line of mainLines.slice(helpStartLine + 1, exitLine)) {
    const indent = (line.match(/^ */) ?? [''])[0].length;
    const trimmed = line.trim();
    if (indent !== baseIndent + 4) continue;
    const name = trimmed.match(/^<MenuItem x:Name="([^"]+)"/)?.[1];
    if (name) {
      const key = trimmed.match(/Header="\{Binding \[([^\]]+)\]/)?.[1] ?? null;
      moreTokens.push(`item:${name}:${key}`);
    } else if (trimmed.startsWith('<Separator')) {
      moreTokens.push('sep');
    }
  }
}
const expectedMoreTokens = [
  'item:MoreShortcutsItem:ShortcutsSheetTitle',
  'item:MoreDocsItem:OnlineDocs',
  'item:MoreFaqItem:Faq',
  'item:MoreChangelogItem:Changelog',
  'item:MoreIssuesItem:ReportIssue',
  'item:MoreDiagItem:CopyDiagInfo',
  'sep',
  'item:MoreStarItem:GitHubStar',
  'item:MoreWebsiteItem:Website',
  'sep',
  'item:MoreTrayPinItem:TrayMenuPinTip',
  'sep',
  'item:MoreCheckUpdatesItem:CheckForUpdates',
  'item:MoreAboutItem:AboutCyberWall',
];
check(JSON.stringify(moreTokens) === JSON.stringify(expectedMoreTokens),
  `More Help rows differ from the standard: ${JSON.stringify(moreTokens)}`);
check(!moreTokens.some((token) => token.includes('Donate')), 'More Help must omit Donate (it stays top-level)');
check(mainLines.some((line) => line.includes('x:Name="MoreDonateItem"')), 'More menu must keep Donate as a top-level row');
const donateLine = mainLines.findIndex((line) => line.includes('x:Name="MoreDonateItem"'));
check(donateLine !== -1 && donateLine < helpStartLine, 'Donate must stay before Help in the More menu');
check(mainLines.findIndex((line) => line.includes('x:Name="MoreStarItem"')) > helpStartLine,
  'Star on GitHub must live only inside Help');
check(mainLines.findIndex((line) => line.includes('x:Name="MoreAboutItem"')) > helpStartLine,
  'About must live only inside Help');

const mainCode = normalize(read('src/CyberWall.UI/MainWindow.xaml.cs'));
for (const fragment of [
  'MoreHelpItem.Header = Strings.T("Help");',
  'MoreShortcutsItem.Header = Strings.T("ShortcutsSheetTitle");',
  'MoreDocsItem.Header = Strings.T("OnlineDocs");',
  'MoreIssuesItem.Header = Strings.T("ReportIssue");',
  'MoreDiagItem.Header = Strings.T("CopyDiagInfo");',
  'MoreTrayPinItem.Header = Strings.T("TrayMenuPinTip");',
  'OpenExternalUrl(HelpLinks.WikiUrl)',
  'OpenExternalUrl(HelpLinks.FaqUrl)',
  'OpenExternalUrl(HelpLinks.ChangelogUrl)',
  'OpenExternalUrl(HelpLinks.IssuesUrl)',
  'OpenExternalUrl(HelpLinks.WebsiteUrl)',
  'OpenExternalUrl(HelpLinks.DonateUrl)',
  'DiagnosticReport.TryCopyToClipboard(this, App.Settings)',
  'ShowTrayPinTip(automatic: false)',
]) {
  check(mainCode.includes(fragment), `MainWindow code-behind missing: ${fragment}`);
}
check(!mainCode.includes('/releases"),') && !mainCode.includes("/blob/main/"), 'More Help links must use the master changelog URL');
check(!mainCode.includes('HelpDocumentation') && !mainCode.includes('DocumentationWiki'), 'MainWindow still references retired Help keys');

// --- Shared links and diagnostics ---
const links = read('src/CyberWall.UI/Services/HelpLinks.cs');
for (const fragment of [
  'RepoUrl = "https://github.com/CyberGems/CyberWall"',
  'WikiUrl = RepoUrl + "/wiki"',
  'FaqUrl = WikiUrl + "/FAQ"',
  'ChangelogUrl = RepoUrl + "/blob/master/CHANGELOG.md"',
  'IssuesUrl = RepoUrl + "/issues"',
  'WebsiteUrl = "https://cybergems.org"',
  'DonateUrl = RepoUrl + "#%EF%B8%8F-donate"',
]) {
  check(links.includes(fragment), `HelpLinks.cs missing: ${fragment}`);
}
const diagnostics = read('src/CyberWall.UI/Services/DiagnosticReport.cs');
check(diagnostics.includes('public static string Build(Window? ownerWindow, AppSettings settings)'), 'DiagnosticReport.Build signature missing');
check(diagnostics.includes('public static bool TryCopyToClipboard(Window? ownerWindow, AppSettings settings)'), 'DiagnosticReport.TryCopyToClipboard missing');
check(diagnostics.includes('Clipboard.SetText(Build(ownerWindow, settings))'), 'DiagnosticReport must write the clipboard text');

// --- About: shared labels, diamond footer, diagnostics helper ---
const aboutXaml = read('src/CyberWall.UI/Views/AboutView.xaml');
const aboutCode = read('src/CyberWall.UI/Views/AboutView.xaml.cs');
check(aboutXaml.includes('M6 3h12l4 6-10 12L2 9z'), 'About footer website button must use the suite diamond glyph');
check(!aboutXaml.includes('A 10 10 0 1 0 12 22'), 'About footer must not use a globe for the website button');
for (const fragment of [
  'Strings.T("CopyDiagInfo")',
  'Strings.T("ReportIssue")',
  'HelpLinks.IssuesUrl',
  'HelpLinks.WikiUrl',
  'HelpLinks.WebsiteUrl',
  'HelpLinks.ReleasesUrl',
  'HelpLinks.DonateUrl',
  'DiagnosticReport.TryCopyToClipboard(OwnerWindow, _settings)',
]) {
  check(aboutCode.includes(fragment), `AboutView code-behind missing: ${fragment}`);
}
check(!aboutCode.includes('BuildDiagnosticReport'), 'AboutView must use the shared DiagnosticReport builder');
check(!aboutCode.includes('private const string RepoUrl'), 'AboutView must use shared HelpLinks constants');

// --- Catalogs: six languages, exact labels, retired keys gone ---
for (const lang of LANGS) {
  let catalog;
  try {
    catalog = JSON.parse(read(`src/CyberWall.Common/I18n/Locales/${lang}.json`));
  } catch (error) {
    problems.push(`${lang}.json is not valid JSON: ${error.message}`);
    continue;
  }
  for (const key of EXPECTED_KEYS) {
    const expected = LABELS[lang][key];
    check(catalog[key] === expected,
      `${lang}.json ${key} is ${JSON.stringify(catalog[key])}, expected ${JSON.stringify(expected)}`);
  }
  for (const retired of ['HelpDocumentation', 'DocumentationWiki']) {
    check(!Object.prototype.hasOwnProperty.call(catalog, retired), `${lang}.json still carries ${retired}`);
  }
}

if (problems.length) {
  console.error(`CyberWall Help check FAIL (${problems.length}):`);
  for (const problem of problems) console.error(` - ${problem}`);
  process.exit(1);
}
console.log('CyberWall Help check PASS: tray + More order, labels, icons, links, diagnostics, width and six locales');

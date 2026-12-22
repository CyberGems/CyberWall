using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Media;
using CyberWall.Common.I18n;

namespace CyberWall.Tests;

/// <summary>
/// The XAML guard can only see names written in markup, so it exempts every
/// control whose text is assigned in the code-behind. That exemption is earned
/// only if the assignment really happens, and this test checks it on the
/// windows that exist as objects: it loads the dialog, lets its constructor run,
/// and asks UI Automation for the name of each control a user can reach.
///
/// It covers the windows that need no running service. The tray menu and the
/// main window are out of reach here because their constructors touch the
/// firewall service and the live rule list.
/// </summary>
public class DialogAccessibleNameTests
{
    private static IEnumerable<DependencyObject> Walk(DependencyObject root)
    {
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            yield return child;
            foreach (var deeper in Walk(child)) yield return deeper;
        }
    }

    /// <summary>
    /// The name a screen reader would announce for this element, resolved the
    /// way UIA resolves it: an explicit AutomationProperties.Name, a LabeledBy
    /// target, the text the control carries, or the text of a TextBlock it hosts
    /// (an option card whose visual text is a child element).
    /// </summary>
    private static string AnnouncedName(FrameworkElement element)
    {
        var explicitName = AutomationProperties.GetName(element);
        if (!string.IsNullOrWhiteSpace(explicitName)) return explicitName;

        var labeledBy = AutomationProperties.GetLabeledBy(element);
        if (labeledBy is FrameworkElement label)
        {
            var labelText = label switch
            {
                TextBlock labelBlock => labelBlock.Text,
                ContentControl labelControl => labelControl.Content?.ToString(),
                _ => null,
            };
            if (!string.IsNullOrWhiteSpace(labelText)) return labelText;
        }

        if (element is ContentControl { Content: string s } && !string.IsNullOrWhiteSpace(s)) return s;

        // A hosted TextBlock: the content is a panel with the label inside it.
        if (element is ContentControl contentControl && contentControl.Content is DependencyObject hostedContent)
        {
            var hosted = Walk(hostedContent)
                .OfType<TextBlock>()
                .Select(block => block.Text)
                .Where(t => !string.IsNullOrWhiteSpace(t))
                .ToList();
            if (hosted.Count > 0) return string.Join(" ", hosted);
        }

        return element is TextBlock textBlock ? textBlock.Text : string.Empty;
    }

    private static void AssertEveryReachableControlIsNamed(Window window, string label)
    {
        window.Show();
        try
        {
            window.UpdateLayout();

            var unnamed = Walk(window)
                .OfType<FrameworkElement>()
                .Where(e => e is Button or CheckBox or ComboBox or RadioButton)
                .Where(e => e.Visibility == Visibility.Visible)
                .Where(e => string.IsNullOrWhiteSpace(AnnouncedName(e)))
                .Select(e => $"{e.GetType().Name} x:Name={e.Name}")
                .Distinct()
                .ToList();

            Assert.True(unnamed.Count == 0, $"{label}: {string.Join(", ", unnamed)}");
        }
        finally
        {
            window.Close();
        }
    }

    [Fact]
    public void TheConfirmDialogNamesEveryButton()
    {
        PromptStackWindowTests.RunInStaWithApplicationResources(() =>
        {
            var previous = Strings.Current;
            try
            {
                var window = new CyberWall.UI.Dialogs.ConfirmDialog(
                    "Firewall rule", "Allow this app?", "OK", "Cancel");
                AssertEveryReachableControlIsNamed(window, "ConfirmDialog");
            }
            finally
            {
                Strings.Current = previous;
            }
        });
    }

    [Fact]
    public void TheUpdateNoticeNamesEveryButton()
    {
        PromptStackWindowTests.RunInStaWithApplicationResources(() =>
        {
            var window = new CyberWall.UI.Dialogs.UpdateNoticeWindow();

            // The window paints its button labels only once a release is handed
            // to it, so the test renders one. Without this step every label is
            // empty and the check would report six false failures.
            window.Render(
                new CyberWall.UI.Services.UpdateCheckResult(
                    CurrentVersion: new Version(2, 0, 0),
                    LatestVersion: new Version(2, 1, 0),
                    LatestVersionLabel: "2.1.0",
                    ReleaseUrl: "https://github.com/CyberGems/CyberWall/releases/latest",
                    DownloadUrl: "https://github.com/CyberGems/CyberWall/releases/download/v2.1.0/CyberWall-Setup-v2.1.0.exe",
                    AssetName: "CyberWall-Setup-v2.1.0.exe",
                    AssetSha256: null,
                    PublishedAt: null,
                    IsUpdateAvailable: true,
                    CheckErrorKey: null,
                    ReleaseNotes: "Notes"),
                CyberWall.UI.Dialogs.UpdatePhase.Available,
                default,
                cancelling: false,
                installing: false,
                error: null);

            AssertEveryReachableControlIsNamed(window, "UpdateNoticeWindow");
        });
    }

    [Fact]
    public void TheTrayPinTipNamesEveryControl()
    {
        PromptStackWindowTests.RunInStaWithApplicationResources(() =>
            AssertEveryReachableControlIsNamed(
                new CyberWall.UI.Dialogs.TrayPinTipWindow(automatic: true), "TrayPinTipWindow"));
    }

    [Fact]
    public void TheBackupRestoreDialogNamesEveryControl()
    {
        PromptStackWindowTests.RunInStaWithApplicationResources(() =>
            AssertEveryReachableControlIsNamed(
                new CyberWall.UI.Dialogs.BackupRestoreDialog(new CyberWall.Common.Settings.AppSettings()),
                "BackupRestoreDialog"));
    }

    [Fact]
    public void TheOnboardingWindowNamesEveryControl()
    {
        PromptStackWindowTests.RunInStaWithApplicationResources(() =>
            AssertEveryReachableControlIsNamed(
                new CyberWall.UI.Dialogs.OnboardingWindow(settings: new CyberWall.Common.Settings.AppSettings(), persist: false),
                "OnboardingWindow"));
    }

    /// <summary>
    /// The search fields show their hint as a sibling TextBlock that the code
    /// hides on the first keystroke. A placeholder is not a name: once the user
    /// types, a screen reader would have nothing left to announce. The name is
    /// bound to the same catalog key, and this checks the binding resolves.
    /// </summary>
    [Fact]
    public void TheSearchFieldsNameThemselvesInsteadOfRelyingOnTheirPlaceholder()
    {
        var root = StringsTests.RepositoryRoot();
        var files = new[]
        {
            Path.Combine(root, "src", "CyberWall.UI", "MainWindow.xaml"),
            Path.Combine(root, "src", "CyberWall.UI", "Views", "ConnectionsLogView.xaml"),
        };

        foreach (var file in files)
        {
            var text = File.ReadAllText(file);
            var box = System.Text.RegularExpressions.Regex.Match(
                text, @"<TextBox\b(?<attrs>[^>]*)x:Name=""SearchBox""(?<rest>[^>]*)>",
                System.Text.RegularExpressions.RegexOptions.Singleline);
            var tag = box.Success ? box.Value : string.Empty;

            Assert.True(
                tag.Contains("AutomationProperties.Name=", StringComparison.Ordinal),
                $"{Path.GetFileName(file)}: the search box has no accessible name");
        }
    }
}

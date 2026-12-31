using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using CyberWall.Common.I18n;
using CyberWall.Common.Settings;
using CyberWall.UI;
using CyberWall.UI.Controls;
using CyberWall.UI.Dialogs;
using CyberWall.UI.Views;

namespace CyberWall.Tests;

public class SearchFieldTests
{
    [Fact]
    public void TemplateAppliesWithItsPartsAndStartsHidden()
    {
        PromptStackWindowTests.RunInStaWithApplicationResources(() =>
        {
            var field = new SearchField { Content = new TextBox() };
            field.ApplyTemplate();

            var underline = field.Template.FindName("UnderlineTrack", field) as FrameworkElement;
            Assert.NotNull(underline);
            Assert.Equal(0d, underline!.Opacity);
            var scale = Assert.IsType<ScaleTransform>(underline.RenderTransform);
            Assert.Equal(0d, scale.ScaleX);
            Assert.False(scale.IsFrozen);

            foreach (var part in new[] { "HoverBorder", "HoverSurface", "FocusBorder", "FocusSurface", "TopHighlight" })
                Assert.NotNull(field.Template.FindName(part, field));
        });
    }

    [Fact]
    public void SettingsAndShortcutsHostTheirBoxInsideASearchField()
    {
        PromptStackWindowTests.RunInStaWithApplicationResources(() =>
        {
            var settingsProperty = typeof(App).GetProperty(nameof(App.Settings), BindingFlags.Static | BindingFlags.Public)!;
            var previousSettings = App.Settings;
            var previousLanguage = Strings.Current;
            try
            {
                Strings.Current = Languages.English;
                CyberWall.UI.Localization.Loc.Instance.Refresh();
                settingsProperty.SetValue(null, new AppSettings());

                var settingsView = new SettingsView();
                Assert.IsType<SearchField>(FindAncestor<SearchField>(settingsView.FindName("SearchBox")));

                var sheet = new KeyboardShortcutsWindow(App.Settings);
                Assert.IsType<SearchField>(FindAncestor<SearchField>(sheet.FindName("SearchBox")));
            }
            finally
            {
                settingsProperty.SetValue(null, previousSettings);
                Strings.Current = previousLanguage;
                CyberWall.UI.Localization.Loc.Instance.Refresh();
            }
        });
    }

    [Theory]
    [InlineData("src/CyberWall.UI/MainWindow.xaml", "<ctrl:SearchField x:Name=\"HeaderSearchBar\"")]
    [InlineData("src/CyberWall.UI/Views/SettingsView.xaml", "<controls:SearchField")]
    [InlineData("src/CyberWall.UI/Views/ConnectionsLogView.xaml", "<ctrl:SearchField")]
    [InlineData("src/CyberWall.UI/Dialogs/KeyboardShortcutsWindow.xaml", "<controls:SearchField")]
    public void EachSearchSurfaceUsesTheSharedSearchField(string relativePath, string marker)
    {
        var root = StringsTests.RepositoryRoot();
        var text = File.ReadAllText(Path.Combine(root, relativePath.Replace('/', Path.DirectorySeparatorChar)));
        Assert.Contains(marker, text, StringComparison.Ordinal);
        Assert.Contains("x:Name=\"SearchBox\"", text, StringComparison.Ordinal);
    }

    private static T? FindAncestor<T>(object? node) where T : DependencyObject
    {
        var current = node as DependencyObject;
        while (current != null)
        {
            if (current is T match) return match;
            current = LogicalTreeHelper.GetParent(current) ?? VisualTreeHelper.GetParent(current);
        }
        return null;
    }
}

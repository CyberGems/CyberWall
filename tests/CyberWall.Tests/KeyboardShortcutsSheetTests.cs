using CyberWall.Common.I18n;
using CyberWall.Common.Settings;
using CyberWall.UI.Controls;

namespace CyberWall.Tests;

public class KeyboardShortcutsSheetTests
{
    private static readonly string[] ExpectedGroupIds = { "general", "navigation", "global", "rules", "dialogs" };

    [Fact]
    public void BuildIncludesAllGroupsWithLocalizedLabels()
    {
        WithLanguage(Languages.English, () =>
        {
            var groups = KeyboardShortcutsSheet.Build(new AppSettings());

            Assert.Equal(ExpectedGroupIds, groups.Select(group => group.Id));
            Assert.All(groups, group =>
            {
                Assert.False(string.IsNullOrWhiteSpace(group.Label));
                Assert.NotEmpty(group.Entries);
                Assert.All(group.Entries, entry => Assert.False(string.IsNullOrWhiteSpace(entry.Label)));
            });
        });
    }

    [Fact]
    public void BuildUsesKeyboardShortcutConstantsForFixedChords()
    {
        WithLanguage(Languages.English, () =>
        {
            var entries = KeyboardShortcutsSheet.Build(new AppSettings())
                .SelectMany(group => group.Entries)
                .ToDictionary(entry => entry.Id);

            Assert.Contains(KeyboardShortcuts.About, entries["about"].Chords);
            Assert.Contains(KeyboardShortcuts.More, entries["more"].Chords);
            Assert.Contains(KeyboardShortcuts.Firewall, entries["firewall"].Chords);
            Assert.Contains(KeyboardShortcuts.Search, entries["search"].Chords);
            Assert.Contains("Ctrl+H", entries["traffic"].Chords);
            Assert.Contains("Ctrl+5", entries["settings"].Chords);
            Assert.Contains("Ctrl+,", entries["settings"].Chords);
            Assert.Contains("Space", entries["pause"].Chords);
        });
    }

    [Fact]
    public void BuildResolvesGlobalHotkeysFromSettings()
    {
        WithLanguage(Languages.English, () =>
        {
            var settings = new AppSettings { GlobalHotkey = "Ctrl+Alt+G", WidgetHotkey = "Ctrl+Alt+W" };
            var entries = KeyboardShortcutsSheet.Build(settings)
                .Single(group => group.Id == "global").Entries;

            Assert.Contains("Ctrl+Alt+G", entries[0].Chords);
            Assert.Contains("Ctrl+Alt+W", entries[1].Chords);

            settings.GlobalHotkey = "";
            settings.WidgetHotkey = "  ";
            var cleared = KeyboardShortcutsSheet.Build(settings)
                .Single(group => group.Id == "global").Entries;
            Assert.Empty(cleared[0].Chords);
            Assert.Equal(Strings.T("ShortcutsNoHotkey"), cleared[0].EmptyLabel);
            Assert.Empty(cleared[1].Chords);
            Assert.Equal(Strings.T("ShortcutsNoHotkey"), cleared[1].EmptyLabel);
        });
    }

    [Fact]
    public void FilterMatchesAccentsLabelsAndChords()
    {
        WithLanguage(Languages.Spanish, () =>
        {
            var groups = KeyboardShortcutsSheet.Build(new AppSettings());

            var accentless = KeyboardShortcutsSheet.Filter(groups, "navegacion");
            Assert.Contains(accentless, group => group.Entries.Any(entry => entry.Id == "firewall"));

            var byChord = KeyboardShortcutsSheet.Filter(groups, "ctrl+3");
            Assert.Contains(byChord.SelectMany(group => group.Entries), entry => entry.Id == "connections");

            Assert.Empty(KeyboardShortcutsSheet.Filter(groups, "not-a-real-shortcut"));
        });
    }

    private static void WithLanguage(Lang language, Action body)
    {
        var previous = Strings.Current;
        Strings.Current = language;
        try
        {
            body();
        }
        finally
        {
            Strings.Current = previous;
        }
    }
}

using System.Reflection;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using CyberWall.Common.I18n;
using CyberWall.Common.Settings;
using CyberWall.UI;
using CyberWall.UI.Localization;
using CyberWall.UI.Services;
using CyberWall.UI.Views;
using MenuItem = System.Windows.Controls.MenuItem;

namespace CyberWall.Tests;

public class SettingsSearchTests
{
    private static string En(string key) => Strings.Get(key, Languages.English) ?? key;
    private static string Es(string key) => Strings.Get(key, Languages.Spanish) ?? key;

    [Fact]
    public void NormalizeFoldsCaseAccentsAndWhitespace()
    {
        Assert.Equal("configuracion de red", SettingsSearch.Normalize("  Configuración   DE   Red  "));
        Assert.Equal("auto conexion", SettingsSearch.Normalize("AUTO\tConexión"));
        Assert.Equal("uber", SettingsSearch.Normalize("Über"));
        Assert.Equal("e", SettingsSearch.Normalize("e\u0301"));
        Assert.Equal(string.Empty, SettingsSearch.Normalize("   "));
    }

    [Fact]
    public void TokenizeRemovesDuplicatesAndWhitespaceOnlyIsEmpty()
    {
        Assert.Equal(["theme", "backup"], SettingsSearch.Tokenize("Theme theme  THEME backup").ToArray());
        Assert.Empty(SettingsSearch.Tokenize(""));
        Assert.Empty(SettingsSearch.Tokenize("  \t\n "));
    }

    [Fact]
    public void MatchesRequiresEveryTokenInTheSameEntry()
    {
        Assert.True(SettingsSearch.Matches("config red", ["Configuración de red"]));
        Assert.True(SettingsSearch.Matches("red alertas", ["Red", "Alertas y notificaciones"]));
        Assert.False(SettingsSearch.Matches("red backup", ["Configuración de red"]));
        Assert.True(SettingsSearch.Matches("", ["anything"]));
        Assert.False(SettingsSearch.Matches("zzzz", ["Configuración de red"]));
    }

    [Fact]
    public void FilterMatchesSectionLabelsAndOptionLabels()
    {
        var appearance = SettingsSearch.Filter("appearance", En).Select(e => e.Id).ToList();
        Assert.Contains("general.theme", appearance);
        Assert.Contains("general.language", appearance);
        Assert.DoesNotContain("backups.folder", appearance);

        var frequency = SettingsSearch.Filter("frequency", En).Select(e => e.Id).ToList();
        Assert.Contains("backups.frequency", frequency);
        Assert.DoesNotContain("backups.retention", frequency);

        var silver = SettingsSearch.Filter("silver", En).Select(e => e.Id).ToList();
        Assert.Contains("general.tint", silver);

        var extra = SettingsSearch.Filter(
            "displayport",
            En,
            entry => entry.Id == "location.networkAdapter" ? ["DisplayPort Adapter"] : []).Select(e => e.Id).ToList();
        Assert.Contains("location.networkAdapter", extra);
    }

    [Fact]
    public void FilterFoldsAccentsInSpanishCatalog()
    {
        var location = SettingsSearch.Filter("ubicacion", Es).Select(e => e.Id).ToList();
        Assert.Contains("location.position", location);
        Assert.Contains("location.networkAdapter", location);
        Assert.DoesNotContain("general.language", location);
    }

    [Fact]
    public void FilterReturnsAllForEmptyAndWhitespaceQueries()
    {
        Assert.Equal(SettingsSearch.Entries.Count, SettingsSearch.Filter("", En).Count);
        Assert.Equal(SettingsSearch.Entries.Count, SettingsSearch.Filter("   ", En).Count);
        Assert.Equal(SettingsSearch.Entries.Count, SettingsSearch.Filter(null, En).Count);
        Assert.Empty(SettingsSearch.Filter("no-such-setting-anywhere", En));
    }

    [Fact]
    public void RegistryCoversEverySettingAndKeyExistsInEveryLanguage()
    {
        var ids = SettingsSearch.Entries.Select(e => e.Id).ToList();
        Assert.Equal(ids.Count, ids.Distinct(StringComparer.Ordinal).Count());

        var expected = new[]
        {
            "general.language", "general.theme", "general.tint", "general.welcomeGuide",
            "location.position", "location.monitor", "location.testNotification", "location.promptSound",
            "location.customSound", "toast.appInfo", "toast.internet", "toast.protection", "toast.autoBlock",
            "location.networkAdapter", "system.runAtStartup", "system.startMinimized", "system.minimizeToTray",
            "system.updateNotifications", "system.recommendations", "system.autoBlock", "system.autoBlockWait",
            "system.globalHotkey", "system.widgetHotkey", "rules.clearAll", "backups.autoBackup",
            "backups.frequency", "backups.retention", "backups.folder", "backups.actions", "restore.defaults"
        };
        Assert.Equal(expected, ids.ToArray());

        foreach (var entry in SettingsSearch.Entries)
        {
            var keys = new[] { entry.SectionKey }.Concat(entry.TextKeys).Concat(entry.OptionKeys ?? []);
            foreach (var key in keys)
            {
                foreach (var language in Languages.All)
                {
                    Assert.False(string.IsNullOrWhiteSpace(Strings.Get(key, language)), $"{language.Code}: {key}");
                }
            }
        }
    }

    [Fact]
    public void TintSearchKeysCoverEveryAccentTint()
    {
        var tintEntry = Assert.Single(SettingsSearch.Entries, e => e.Id == "general.tint");
        var optionKeys = tintEntry.OptionKeys ?? [];
        Assert.All(AccentTints.All, tint => Assert.Contains(tint.Id, optionKeys));
    }
}

public class SettingsSearchViewTests
{
    [Fact]
    public void SearchFiltersRealControlsCountsNoResultsAndLayeredEscape()
    {
        PromptStackWindowTests.RunInSta(() =>
        {
            var settingsProperty = typeof(App).GetProperty(nameof(App.Settings), BindingFlags.Static | BindingFlags.Public)!;
            var previousSettings = App.Settings;
            var previousLanguage = Strings.Current;
            var previousTheme = ThemeManager.CurrentTheme;
            var resources = LimitedProtectionSurfacesTests.LoadApplicationResources();
            var app = Application.Current!;
            var addedResources = !app.Resources.MergedDictionaries.Contains(resources);
            if (addedResources) app.Resources.MergedDictionaries.Add(resources);

            try
            {
                Strings.Current = Languages.English;
                Loc.Instance.Refresh();
                settingsProperty.SetValue(null, new AppSettings());
                ThemeManager.Apply(AppTheme.CyberWall);

                var view = new SettingsView();
                view.LoadCurrentSettings();

                Assert.NotNull(view.SearchBox.ContextMenu);
                var menuLabels = view.SearchBox.ContextMenu.Items.OfType<MenuItem>()
                    .Select(item => item.Header?.ToString())
                    .ToList();
                Assert.Contains("Undo", menuLabels);
                Assert.Contains("Delete", menuLabels);
                Assert.Equal("Search settings", AutomationProperties.GetName(view.SearchBox));
                Assert.Equal(Visibility.Visible, view.GeneralCard.Visibility);
                Assert.Equal(Visibility.Collapsed, view.SearchClearBtn.Visibility);
                Assert.Equal(Visibility.Collapsed, view.SearchStatusLbl.Visibility);
                Assert.Equal(Visibility.Collapsed, view.SearchEmptyPanel.Visibility);

                view.SearchBox.Text = "browse";
                Assert.Equal(Visibility.Visible, view.LocationCard.Visibility);
                Assert.Equal(Visibility.Visible, view.BackupsCard.Visibility);
                Assert.Equal(Visibility.Visible, view.CustomSoundRow.Visibility);
                Assert.Equal(Visibility.Visible, view.BackupFolderSection.Visibility);
                Assert.Equal(Visibility.Collapsed, view.GeneralCard.Visibility);
                Assert.Equal(Visibility.Collapsed, view.SystemCard.Visibility);
                Assert.Equal(Visibility.Collapsed, view.FooterCard.Visibility);
                Assert.Equal(Visibility.Visible, view.SearchClearBtn.Visibility);
                Assert.Equal(Visibility.Collapsed, view.SearchPlaceholderLbl.Visibility);
                Assert.Equal(Visibility.Visible, view.SearchStatusLbl.Visibility);
                Assert.Equal("2 settings found", view.SearchStatusLbl.Text);
                Assert.Equal(Visibility.Collapsed, view.SearchEmptyPanel.Visibility);
                Assert.True(view.BackupFolderBox.IsEnabled);

                view.SearchBox.Text = "folder";
                Assert.Equal(Visibility.Visible, view.BackupFolderSection.Visibility);
                Assert.Equal(Visibility.Collapsed, view.AutoBackupRow.Visibility);
                Assert.Equal(Visibility.Collapsed, view.BackupsSep1.Visibility);
                Assert.Equal(Visibility.Collapsed, view.BackupsSep2.Visibility);
                Assert.Equal(Visibility.Collapsed, view.LocationCard.Visibility);
                Assert.Equal("1 setting found", view.SearchStatusLbl.Text);

                view.SearchBox.Text = "zzzzzz";
                Assert.Equal(Visibility.Visible, view.SearchEmptyPanel.Visibility);
                Assert.Equal(Visibility.Visible, view.SearchStatusLbl.Visibility);
                Assert.Equal("0 settings found", view.SearchStatusLbl.Text);
                Assert.Equal(Visibility.Collapsed, view.GeneralCard.Visibility);
                Assert.Equal(Visibility.Collapsed, view.BackupsCard.Visibility);
                Assert.Equal(Visibility.Collapsed, view.FooterCard.Visibility);

                view.SearchBox.Text = "browse";
                Strings.Current = Languages.Spanish;
                Loc.Instance.Refresh();
                view.RefreshLanguage();
                Assert.Equal("Buscar ajustes", AutomationProperties.GetName(view.SearchBox));
                Assert.Equal("Limpiar búsqueda", AutomationProperties.GetName(view.SearchClearBtn));

                view.SearchBox.Text = "ubicacion";
                Assert.Equal(Visibility.Visible, view.LocationCard.Visibility);
                Assert.Equal(Visibility.Collapsed, view.BackupFolderSection.Visibility);
                Assert.Contains("ajustes encontrados", view.SearchStatusLbl.Text);

                var closeRequests = 0;
                view.CloseRequested += (_, _) => closeRequests++;

                Assert.True(view.TryHandleEscapeKey());
                Assert.Equal(string.Empty, view.SearchBox.Text);
                Assert.Equal(0, closeRequests);
                Assert.Equal(Visibility.Visible, view.GeneralCard.Visibility);
                Assert.Equal(Visibility.Visible, view.FooterCard.Visibility);
                Assert.Equal(Visibility.Collapsed, view.SearchStatusLbl.Visibility);
                Assert.Equal(Visibility.Collapsed, view.SearchEmptyPanel.Visibility);
                Assert.Equal(Visibility.Collapsed, view.SearchClearBtn.Visibility);
                Assert.Equal(Visibility.Visible, view.SearchPlaceholderLbl.Visibility);

                Assert.True(view.TryHandleEscapeKey());
                Assert.Equal(1, closeRequests);

                view.SearchBox.Text = "theme";
                view.FocusSearch();
                Assert.Equal("theme".Length, view.SearchBox.SelectionLength);

                var activeHotkeyField = typeof(SettingsView).GetField("_activeHotkeyBox", BindingFlags.Instance | BindingFlags.NonPublic)!;
                activeHotkeyField.SetValue(view, view.GlobalHotkeyBox);
                Assert.True(view.IsCapturingHotkey);
                Assert.False(view.FocusSearch());
                Assert.False(view.TryHandleEscapeKey());
                activeHotkeyField.SetValue(view, null);

                // A chord the main window owns is refused with an explanation.
                var reject = typeof(SettingsView).GetMethod(
                    "RejectCapturedHotkey", BindingFlags.Instance | BindingFlags.NonPublic)!;
                reject.Invoke(view, new object[] { view.GlobalHotkeyBox, "GlobalHotkeyWindowOwned" });
                Assert.Equal(Visibility.Visible, view.GlobalHotkeyErrorLbl.Visibility);
                Assert.Equal(Strings.T("GlobalHotkeyWindowOwned"), view.GlobalHotkeyErrorLbl.Text);

                view.SearchClearBtn.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Assert.Equal(string.Empty, view.SearchBox.Text);
                Assert.Equal(Visibility.Visible, view.GeneralCard.Visibility);
                Assert.Equal(Visibility.Collapsed, view.SearchStatusLbl.Visibility);
            }
            finally
            {
                if (addedResources) app.Resources.MergedDictionaries.Remove(resources);
                settingsProperty.SetValue(null, previousSettings);
                Strings.Current = previousLanguage;
                Loc.Instance.Refresh();
                ThemeManager.Apply(previousTheme);
            }
        });
    }
}

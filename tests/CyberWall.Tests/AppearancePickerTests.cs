using System.Reflection;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using CyberWall.Common.I18n;
using CyberWall.Common.Settings;
using CyberWall.UI;
using CyberWall.UI.Controls;
using CyberWall.UI.Dialogs;
using CyberWall.UI.Localization;
using CyberWall.UI.Services;
using CyberWall.UI.Views;

namespace CyberWall.Tests;

/// <summary>
/// Guards the unified appearance picker in Settings and in the welcome guide:
/// one shared card, standard titles and helpers above the controls, a centered
/// row of ten colour-only swatches with localized tooltip and accessible name,
/// and theme cards announced with their visible caption.
/// </summary>
public class AppearancePickerTests
{
    private static readonly string[] CanonicalTintOrder =
    [
        "cyan", "blue", "violet", "pink", "rose", "red", "coral", "amber", "green", "silver",
    ];

    private static T Named<T>(FrameworkElement root, string name) where T : class =>
        root.FindName(name) as T
        ?? throw new InvalidOperationException($"{root.GetType().Name} has no element named {name}.");

    [Fact]
    public void SettingsUsesOneCardWithStandardCopyAndTenLocalizedSwatches()
    {
        PromptStackWindowTests.RunInSta(() =>
        {
            var settingsProperty = typeof(App).GetProperty(nameof(App.Settings), BindingFlags.Static | BindingFlags.Public)!;
            var previousSettings = App.Settings;
            var previousLanguage = Strings.Current;
            var previousTheme = ThemeManager.CurrentTheme;
            var previousTint = ThemeManager.AccentTint;
            var resources = LimitedProtectionSurfacesTests.LoadApplicationResources();
            var app = Application.Current!;
            var addedResources = !app.Resources.MergedDictionaries.Contains(resources);
            if (addedResources) app.Resources.MergedDictionaries.Add(resources);

            try
            {
                Strings.Current = Languages.English;
                Loc.Instance.Refresh();
                settingsProperty.SetValue(null, new AppSettings
                {
                    Language = Languages.English,
                    Theme = AppTheme.CyberWall,
                    AccentTint = "cyan",
                });
                ThemeManager.Apply(AppTheme.CyberWall, "cyan");

                var view = new SettingsView();
                view.LoadCurrentSettings();

                var appearanceCard = Named<Border>(view, "AppearanceCard");
                var themeSection = Named<StackPanel>(view, "ThemeSection");
                var tintSection = Named<StackPanel>(view, "TintSection");
                Assert.Same(themeSection.Parent, tintSection.Parent);
                Assert.Equal(appearanceCard, ((FrameworkElement)themeSection.Parent).Parent);
                Assert.Equal(Visibility.Visible, Named<Border>(view, "AppearanceSep").Visibility);

                Assert.Equal("Interface Theme", view.ThemeLbl.Text);
                Assert.Equal("Toggle between CyberWall, Gray and Light Theme", view.ThemeSubLbl.Text);
                Assert.Equal("Theme accent color", view.TintLbl.Text);
                Assert.Equal("Choose the main color that defines the overall tone", view.TintSubLbl.Text);

                var host = Named<StackPanel>(view, "TintSwatchHost");
                var swatches = host.Children.OfType<TintSwatchControl>().ToList();
                Assert.Equal(CanonicalTintOrder, swatches.Select(s => (string)s.Tag));
                foreach (var swatch in swatches)
                {
                    var id = (string)swatch.Tag;
                    Assert.Equal(Strings.T(id), swatch.ToolTip?.ToString());
                    Assert.Equal(Strings.T(id), AutomationProperties.GetName(swatch));
                    Assert.NotNull(swatch.FocusVisualStyle);
                }

                Assert.Equal("CyberWall", AutomationProperties.GetName(view.CyberWallCard));
                Assert.Equal(Strings.T("ThemeGray"), AutomationProperties.GetName(view.GrayCard));
                Assert.Equal(Strings.T("ThemeLight"), AutomationProperties.GetName(view.LightCard));

                foreach (var language in Languages.All)
                {
                    Strings.Current = language;
                    Loc.Instance.Refresh();
                    view.RefreshLanguage();

                    Assert.Equal(Strings.T("AppThemeLabel"), view.ThemeLbl.Text);
                    Assert.Equal(Strings.T("AppThemeDesc"), view.ThemeSubLbl.Text);
                    Assert.Equal(Strings.T("AccentTintLabel"), view.TintLbl.Text);
                    Assert.Equal(Strings.T("AccentTintDesc"), view.TintSubLbl.Text);

                    foreach (var swatch in swatches)
                    {
                        var id = (string)swatch.Tag;
                        Assert.Equal(Strings.T(id), swatch.ToolTip?.ToString());
                        Assert.Equal(Strings.T(id), AutomationProperties.GetName(swatch));
                    }

                    Assert.Equal(Strings.T("ThemeGray"), view.GrayCard.Caption);
                    Assert.Equal(Strings.T("ThemeLight"), view.LightCard.Caption);
                    Assert.Equal(Strings.T("ThemeGray"), AutomationProperties.GetName(view.GrayCard));
                    Assert.Equal(Strings.T("ThemeLight"), AutomationProperties.GetName(view.LightCard));
                }
            }
            finally
            {
                if (addedResources) app.Resources.MergedDictionaries.Remove(resources);
                settingsProperty.SetValue(null, previousSettings);
                Strings.Current = previousLanguage;
                Loc.Instance.Refresh();
                ThemeManager.Apply(previousTheme, previousTint);
            }
        });
    }

    [Fact]
    public void OnboardingUsesTheSameUnifiedCardAndLocalizedSwatches()
    {
        PromptStackWindowTests.RunInStaWithApplicationResources(() =>
        {
            var previousLanguage = Strings.Current;
            var previousTheme = ThemeManager.CurrentTheme;
            var previousTint = ThemeManager.AccentTint;
            var settings = new AppSettings
            {
                Language = Languages.English,
                Theme = AppTheme.CyberWall,
                AccentTint = "cyan",
                OnboardingCompleted = false,
            };
            Strings.Current = Languages.English;
            Loc.Instance.Refresh();
            var window = new OnboardingWindow(settings: settings, persist: false);
            try
            {
                var card = Named<Border>(window, "AppearanceCard");
                var section = Named<StackPanel>(window, "AppearanceSection");
                var themeCardsHost = Named<StackPanel>(window, "ThemeCardsHost");
                var tintHost = Named<StackPanel>(window, "TintSwatchHost");
                Assert.Same(themeCardsHost.Parent, section);
                Assert.Same(tintHost.Parent, section);
                Assert.Same(card, section.Parent);

                var swatches = tintHost.Children.OfType<TintSwatchControl>().ToList();
                Assert.Equal(CanonicalTintOrder, swatches.Select(s => (string)s.Tag));

                foreach (var language in Languages.All)
                {
                    Strings.Current = language;
                    Loc.Instance.Refresh();
                    window.RefreshLocalization();

                    Assert.Equal(Strings.T("AppThemeLabel"), Named<TextBlock>(window, "ThemeHeaderText").Text);
                    Assert.Equal(Strings.T("AppThemeDesc"), Named<TextBlock>(window, "ThemeHelperText").Text);
                    Assert.Equal(Strings.T("AccentTintLabel"), Named<TextBlock>(window, "TintHeaderText").Text);
                    Assert.Equal(Strings.T("AccentTintDesc"), Named<TextBlock>(window, "TintHelperText").Text);
                    Assert.Equal(Strings.T("ThemeGray"), window.GrayCard.Caption);
                    Assert.Equal(Strings.T("ThemeLight"), window.LightCard.Caption);
                    Assert.Equal(Strings.T("ThemeGray"), AutomationProperties.GetName(window.GrayCard));
                    Assert.Equal(Strings.T("ThemeLight"), AutomationProperties.GetName(window.LightCard));

                    foreach (var swatch in swatches)
                    {
                        var id = (string)swatch.Tag;
                        Assert.Equal(Strings.T(id), swatch.ToolTip?.ToString());
                        Assert.Equal(Strings.T(id), AutomationProperties.GetName(swatch));
                        Assert.NotNull(swatch.FocusVisualStyle);
                    }
                }

                Strings.Current = Languages.English;
                Loc.Instance.Refresh();
                window.RefreshLocalization();
                window.SelectTintOption("pink");
                Assert.Equal("pink", settings.AccentTint);
                Assert.Equal("pink", ThemeManager.AccentTint);
            }
            finally
            {
                if (window.IsLoaded) window.Close();
                Strings.Current = previousLanguage;
                Loc.Instance.Refresh();
                ThemeManager.Apply(previousTheme, previousTint);
            }
        });
    }
}

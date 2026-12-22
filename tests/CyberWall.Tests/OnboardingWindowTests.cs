using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using CyberWall.Common.I18n;
using CyberWall.Common.Models;
using CyberWall.Common.Settings;
using CyberWall.UI.Dialogs;
using CyberWall.UI.Services;

namespace CyberWall.Tests;

public class OnboardingLayoutTests
{
    [Fact]
    public void FooterStaysPutAndLanguageNamesStayInOneRow()
    {
        PromptStackWindowTests.RunInStaWithApplicationResources(() =>
        {
            var previousLanguage = Strings.Current;
            var previousTheme = ThemeManager.CurrentTheme;
            try
            {
                var settings = new AppSettings
                {
                    Language = Languages.English,
                    Theme = AppTheme.CyberWall,
                    AccentTint = "cyan",
                    OnboardingCompleted = false
                };
                var window = new OnboardingWindow(settings: settings, persist: false);
                try
                {
                    Assert.Equal(600, window.Width);
                    Assert.Equal(600, window.Height);
                    Assert.Equal(SizeToContent.Manual, window.SizeToContent);
                    Assert.Null(window.FindName("StartupCheck"));

                    var root = Assert.IsType<Border>(window.Content);
                    Rect? footerBaseline = null;
                    foreach (var theme in Enum.GetValues<AppTheme>())
                    {
                        ThemeManager.Apply(theme, settings.AccentTint);
                        foreach (var language in Languages.All)
                        {
                            settings.Language = language;
                            Strings.Current = language;
                            window.RefreshLocalization();
                            for (var step = 0; step < 3; step++)
                            {
                                window.SetStep(step, focus: false);
                                root.Measure(new Size(600, 600));
                                root.Arrange(new Rect(0, 0, 600, 600));
                                root.UpdateLayout();

                                var footer = (FrameworkElement)window.FindName("FooterBorder");
                                var footerBounds = footer.TransformToAncestor(root).TransformBounds(new Rect(footer.RenderSize));
                                footerBaseline ??= footerBounds;
                                Assert.Equal(footerBaseline.Value.Top, footerBounds.Top, precision: 4);
                                Assert.Equal(footerBaseline.Value.Height, footerBounds.Height, precision: 4);
                                Assert.True(footerBounds.Bottom <= 600.01, $"{language.Code} theme {theme}: footer clipped");

                                var scroller = (ScrollViewer)window.FindName("StepBodyScrollViewer");
                                Assert.True(scroller.ViewportHeight > 0, $"{language.Code}: step body has no viewport");

                                if (step == 0)
                                {
                                    var panel = (StackPanel)window.FindName("LangCardsPanel");
                                    var cards = panel.Children.OfType<FrameworkElement>().ToList();
                                    Assert.Equal(Languages.All.Count, cards.Count);
                                    var outer = (FrameworkElement)window.FindName("OuterBorder");
                                    var outerBounds = outer.TransformToAncestor(root).TransformBounds(new Rect(outer.RenderSize));
                                    var firstTop = cards[0].TransformToAncestor(panel).Transform(new Point(0, 0)).Y;
                                    foreach (var card in cards)
                                    {
                                        var origin = card.TransformToAncestor(panel).Transform(new Point(0, 0));
                                        Assert.Equal(firstTop, origin.Y, precision: 4);
                                        var right = card.TransformToAncestor(root).TransformBounds(new Rect(card.RenderSize)).Right;
                                        Assert.True(right <= outerBounds.Right + 0.5, $"{language.Code}: language card overflows the modal");
                                    }

                                    // The desktop E2E clicks the Light card at the top of
                                    // the first step, so the theme cards must stay inside
                                    // the default viewport without scrolling first.
                                    var scrollerBounds = scroller.TransformToAncestor(root).TransformBounds(new Rect(scroller.RenderSize));
                                    foreach (var cardName in new[] { "CyberWallCard", "GrayCard", "LightCard" })
                                    {
                                        var card = (FrameworkElement)window.FindName(cardName);
                                        var bounds = card.TransformToAncestor(root).TransformBounds(new Rect(card.RenderSize));
                                        Assert.True(
                                            bounds.Bottom <= scrollerBounds.Bottom + 0.5,
                                            $"{language.Code} theme {theme}: {cardName} is below the onboarding viewport");
                                    }
                                }

                                // 1024x768 at 125% leaves roughly 534 DIP of work-area height.
                                root.Measure(new Size(600, 534));
                                root.Arrange(new Rect(0, 0, 600, 534));
                                root.UpdateLayout();
                                var clampedFooter = footer.TransformToAncestor(root).TransformBounds(new Rect(footer.RenderSize));
                                Assert.True(clampedFooter.Bottom <= 534.01, $"{language.Code}: footer clipped at 125% 1024x768");
                                Assert.True(scroller.ViewportHeight > 0, $"{language.Code}: scrollable body lost at 125% 1024x768");
                            }
                        }
                    }

                    var next = (Button)window.FindName("NextBtn");
                    var skip = (Button)window.FindName("SkipBtn");
                    var finish = (Button)window.FindName("FinishBtn");
                    var tintSwatch = ((StackPanel)window.FindName("TintSwatchHost")).Children.OfType<UIElement>().First();
                    Assert.NotNull(next.FocusVisualStyle);
                    Assert.NotNull(skip.FocusVisualStyle);
                    Assert.NotNull(finish.FocusVisualStyle);
                    Assert.NotNull(((Control)tintSwatch).FocusVisualStyle);
                }
                finally { window.Close(); }
            }
            finally
            {
                Strings.Current = previousLanguage;
                ThemeManager.Apply(previousTheme, "cyan");
            }
        });
    }
}

public class OnboardingWindowTests
{
    [Fact]
    public void LiveChoicesPersistAndFinishMarksCompletion()
    {
        PromptStackWindowTests.RunInStaWithApplicationResources(() =>
        {
            var previousLanguage = Strings.Current;
            var previousTheme = ThemeManager.CurrentTheme;
            var settings = new AppSettings
            {
                Language = Languages.English,
                Theme = AppTheme.CyberWall,
                AccentTint = "cyan",
                OnboardingCompleted = false
            };
            Strings.Current = Languages.English;
            ThemeManager.Apply(AppTheme.CyberWall, "cyan");
            var window = new OnboardingWindow(settings: settings, persist: false);
            try
            {
                var panel = (StackPanel)window.FindName("LangCardsPanel");
                var spanish = panel.Children.OfType<RadioButton>().Single(card => card.Content is TextBlock label && label.Text == "Español");
                spanish.IsChecked = true;
                Assert.Equal(Languages.Spanish, settings.Language);
                Assert.Equal(Languages.Spanish, Strings.Current);

                window.SelectTintOption("coral");
                Assert.Equal("coral", settings.AccentTint);
                Assert.Equal("coral", ThemeManager.AccentTint);

                window.SetStep(2, focus: false);
                var finish = (Button)window.FindName("FinishBtn");
                finish.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Assert.True(window.CompletedNormally);
                Assert.True(settings.OnboardingCompleted);
            }
            finally
            {
                if (window.IsLoaded) window.Close();
                Strings.Current = previousLanguage;
                ThemeManager.Apply(previousTheme, "cyan");
            }
        });
    }

    [Fact]
    public void SkipAndCloseButtonsAlsoCompleteOnboarding()
    {
        PromptStackWindowTests.RunInStaWithApplicationResources(() =>
        {
            foreach (var buttonName in new[] { "SkipBtn", "CloseBtn" })
            {
                var settings = new AppSettings { Language = Languages.English, OnboardingCompleted = false };
                var window = new OnboardingWindow(settings: settings, persist: false);
                var button = (Button)window.FindName(buttonName);
                button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Assert.True(window.CompletedNormally, buttonName);
                Assert.True(settings.OnboardingCompleted, buttonName);
            }
        });
    }

    [Fact]
    public void SaveFailureKeepsDialogOpenAndRetrySucceeds()
    {
        PromptStackWindowTests.RunInStaWithApplicationResources(() =>
        {
            var previousLanguage = Strings.Current;
            var root = Path.Combine(Path.GetTempPath(), "CyberWall-onboarding-" + Guid.NewGuid().ToString("N"));
            var blocker = Path.Combine(root, "blocker");
            Directory.CreateDirectory(root);
            File.WriteAllText(blocker, "x");
            AppSettings.SettingsPathOverride = Path.Combine(blocker, "settings.json");
            Strings.Current = Languages.English;
            var settings = new AppSettings
            {
                Language = Languages.English,
                OnboardingCompleted = false
            };
            var window = new OnboardingWindow(settings: settings, persist: true)
            {
                WindowStartupLocation = WindowStartupLocation.Manual,
                Left = -10000,
                Top = -10000
            };
            try
            {
                window.Show();
                window.Close();

                Assert.False(window.CompletedNormally);
                Assert.False(settings.OnboardingCompleted);
                Assert.True(window.IsVisible, "a failed save must keep the dialog open");
                var banner = (FrameworkElement)window.FindName("SaveErrorBanner");
                Assert.Equal(Visibility.Visible, banner.Visibility);
                Assert.Equal(Strings.T("OnboardingSaveError"), ((TextBlock)window.FindName("SaveErrorText")).Text);

                var settingsPath = Path.Combine(root, "settings.json");
                AppSettings.SettingsPathOverride = settingsPath;
                window.Close();

                Assert.True(window.CompletedNormally);
                Assert.True(settings.OnboardingCompleted);
                Assert.Equal(Visibility.Collapsed, banner.Visibility);
                Assert.True(File.Exists(settingsPath));
            }
            finally
            {
                if (window.IsLoaded) window.Close();
                AppSettings.SettingsPathOverride = null;
                Strings.Current = previousLanguage;
                try { Directory.Delete(root, true); } catch (IOException) { }
            }
        });
    }

    [Fact]
    public void StartupReconcileFollowsOsStateWithoutSideEffects()
    {
        var settings = new AppSettings { RunAtStartup = false };
        Assert.False(new AppSettings().RunAtStartup);
        Assert.True(StartupHelper.Reconcile(settings, isEnabled: true));
        Assert.True(settings.RunAtStartup);
        Assert.False(StartupHelper.Reconcile(settings, isEnabled: true));
        Assert.True(StartupHelper.Reconcile(settings, isEnabled: false));
        Assert.False(settings.RunAtStartup);
        Assert.False(StartupHelper.Reconcile(settings, isEnabled: false));
    }
}

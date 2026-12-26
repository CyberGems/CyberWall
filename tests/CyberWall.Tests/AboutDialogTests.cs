using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CyberWall.Common.I18n;
using CyberWall.Common.Settings;
using CyberWall.UI.Dialogs;
using CyberWall.UI.Localization;
using CyberWall.UI.Services;

namespace CyberWall.Tests;

public class AboutDialogTests
{
    [Fact]
    public void DialogFitsAvailableSpaceAndLocalizesEveryThemeAndLanguage()
    {
        PromptStackWindowTests.RunInSta(() =>
        {
            var previousLanguage = Strings.Current;
            var previousTheme = ThemeManager.CurrentTheme;
            try
            {
                foreach (var theme in Enum.GetValues<AppTheme>())
                {
                    ThemeManager.Apply(theme);
                    foreach (var language in Languages.All)
                    {
                        Strings.Current = language;
                        Loc.Instance.Refresh();
                        var settings = new AppSettings { ShowAppRecommendations = true };
                        var dialog = new AboutWindow(settings)
                        {
                            Left = -10000, Top = -10000, WindowStartupLocation = WindowStartupLocation.Manual,
                            MaxHeight = 720, ShowActivated = false
                        };
                        try
                        {
                            dialog.Show();
                            var view = dialog.AboutContent;
                            var root = Assert.IsType<Border>(dialog.Content);
                            Assert.IsType<CyberWall.UI.Controls.BrandIcon>(view.AppLogo);
                            Assert.True(view.AppLogo.ActualWidth > 0);
                            Assert.Equal(Strings.T("AboutTitle"), dialog.Title);
                            Assert.Equal(Strings.T("Close"), AutomationProperties.GetName(view.CloseButton));
                            Assert.Equal(Strings.T("VersionLabel", UpdateService.GetCurrentVersionLabel()), view.AboutVersionText.Text);
                            Assert.Equal(Visibility.Visible, view.SuiteSection.Visibility);

                            var footer = Assert.IsType<StackPanel>(view.AboutFooterDonateBtn.Parent);
                            var donateIndex = footer.Children.IndexOf(view.AboutFooterDonateBtn);
                            Assert.Same(view.AboutFooterStarBtn, footer.Children[donateIndex - 1]);
                            Assert.Equal(Strings.T("CopyDiagInfo"), view.AboutFooterDiagBtn.ToolTip);
                            Assert.Equal(Strings.T("CopyDiagInfo"), AutomationProperties.GetName(view.AboutFooterDiagBtn));
                            Assert.Equal(Strings.T("OnlineDocs"), view.AboutFooterDocsBtn.ToolTip);
                            Assert.Equal(Strings.T("ReportIssue"), view.AboutFooterIssuesBtn.ToolTip);
                            var current = UpdateService.GetCurrentVersion();
                            var available = new UpdateCheckResult(current, new Version(current.Major + 1, 0), "vNext",
                                "https://example.invalid/release", null, null, null, null, true, null);
                            var states = new[]
                            {
                                new UpdateCheckResult(current, current, UpdateService.GetCurrentVersionLabel(),
                                    "", null, null, null, null, false, null),
                                available,
                                UpdateService.CheckFailed("UpdateCheckConnectionError")
                            };
                            foreach (var result in states)
                            {
                                view.ApplyCheckResult(result);
                                dialog.UpdateLayout();
                                Assert.Equal(Visibility.Visible, view.UpdateStatusBanner.Visibility);
                                Assert.False(string.IsNullOrWhiteSpace(view.UpdateStatusTitle.Text));
                                Assert.True(view.UpdateStatusTitle.FontSize >= 13);
                                Assert.True(view.UpdateStatusDetail.FontSize >= 13);
                                Assert.Equal(((SolidColorBrush)dialog.FindResource("TextBrush")).Color,
                                    Assert.IsType<SolidColorBrush>(view.UpdateStatusDetail.Foreground).Color);
                            }
                            // Render the actual WPF content without starting the firewall engine.
                            if (Environment.GetEnvironmentVariable("CYBERWALL_RENDER_ABOUT_PREVIEWS") == "1" &&
                                language == Languages.Spanish)
                            {
                                view.ApplyCheckResult(states[0]);
                                dialog.UpdateLayout();
                                var image = new RenderTargetBitmap((int)Math.Ceiling(root.ActualWidth),
                                    (int)Math.Ceiling(root.ActualHeight), 96, 96, PixelFormats.Pbgra32);
                                image.Render(root);
                                var encoder = new PngBitmapEncoder();
                                encoder.Frames.Add(BitmapFrame.Create(image));
                                using var stream = File.Create(Path.Combine(AppContext.BaseDirectory, $"about-{theme}.png"));
                                encoder.Save(stream);
                            }
                            dialog.Width = 480;
                            dialog.MaxHeight = 500;
                            dialog.UpdateLayout();
                            var closePosition = view.CloseButton.TranslatePoint(new Point(), root);
                            var donatePosition = view.AboutFooterDonateBtn.TranslatePoint(new Point(), root);
                            Assert.InRange(dialog.ActualHeight, 1, 500);
                            Assert.InRange(closePosition.Y, 0, 500 - view.CloseButton.ActualHeight);
                            Assert.InRange(donatePosition.Y, 0, 500 - view.AboutFooterDonateBtn.ActualHeight);
                            Assert.InRange(donatePosition.X, 0, root.ActualWidth - view.AboutFooterDonateBtn.ActualWidth);
                            settings.ShowAppRecommendations = false;
                            view.Activate();
                            Assert.Equal(Visibility.Collapsed, view.SuiteSection.Visibility);
                            view.CloseButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                            Assert.False(dialog.IsVisible);
                        }
                        finally { dialog.Close(); }
                    }
                }
            }
            finally
            {
                Strings.Current = previousLanguage;
                Loc.Instance.Refresh();
                ThemeManager.Apply(previousTheme);
            }
        });
    }
}

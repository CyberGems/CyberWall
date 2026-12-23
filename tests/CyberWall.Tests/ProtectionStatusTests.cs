using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using CyberWall.Common.I18n;
using CyberWall.Common.Models;
using CyberWall.Common.Settings;
using CyberWall.UI.Controls;
using CyberWall.UI.Services;

namespace CyberWall.Tests;

public class ProtectionStatusTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EnabledWithoutRealBlockingIsLimitedRegardlessOfElevation(bool elevated)
    {
        var status = ProtectionStatusView.Resolve(false, false, true, false, elevated, FirewallMode.Ask);
        Assert.Equal(Strings.T("ProtectionLimited"), status.Title);
        Assert.Equal(Strings.T("StatusNoRealBlock"), status.Summary);
        Assert.True(status.Warning);
        Assert.Equal("BadgeWarnFgBrush", status.DotBrushKey);
        Assert.Equal(elevated ? Strings.T("ProtectionDetailsLimitedElevated") :
            CyberWall.UI.MainWindow.ComposeStatusLine(Strings.T("ProtectionDetailsLimited"), false), status.Details);
    }

    [Theory]
    [InlineData(false, false, false, false, "ProtectionDisabled", "StatusDisabled")]
    [InlineData(true, false, false, false, "ProtectionEnabling", "StatusEnabling")]
    [InlineData(false, true, false, false, "ProtectionActive", "StatusServiceOwned")]
    [InlineData(false, false, true, true, "ProtectionActive", "StatusEnabledAsk")]
    public void OtherStatesRemainDistinct(bool enabling, bool owned, bool on, bool real, string titleKey, string summaryKey)
    {
        var status = ProtectionStatusView.Resolve(enabling, owned, on, real, true, FirewallMode.Ask);
        Assert.Equal(Strings.T(titleKey), status.Title);
        Assert.Equal(Strings.T(summaryKey), status.Summary);
        Assert.False(status.Warning);
    }

    [Fact]
    public void NonElevatedWarningSurvivesEveryRefreshWithoutGrowingTheSummary()
    {
        foreach (bool enabling in new[] { false, true })
        foreach (bool on in new[] { false, true })
        {
            var status = ProtectionStatusView.Resolve(enabling, false, on, false, false, FirewallMode.Ask);
            Assert.True(status.Warning);
            Assert.Contains(Strings.T("RunAsAdminHint"), status.Details);
            Assert.DoesNotContain(Strings.T("RunAsAdminHint"), status.Summary);
        }
    }

    [Theory]
    [InlineData(FirewallMode.BlockAll, "StatusEnabledBlock", "ProtectionDetailsBlock")]
    [InlineData(FirewallMode.Killswitch, "StatusEnabledKillswitch", "ProtectionDetailsKillswitch")]
    public void RealBlockingExplainsTheSelectedMode(FirewallMode mode, string summaryKey, string detailsKey)
    {
        var status = ProtectionStatusView.Resolve(false, false, true, true, true, mode);
        Assert.Equal(Strings.T(summaryKey), status.Summary);
        Assert.Equal(Strings.T(detailsKey), status.Details);
    }

    [Fact]
    public void AllThemesAndLanguagesKeepTheOriginalHeightAndExposeUntrimmedDetails()
    {
        PromptStackWindowTests.RunInSta(() =>
        {
            var previousLanguage = Strings.Current;
            var view = new ProtectionStatusView { FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI") };
            var host = new Window { Content = view, Width = 220, SizeToContent = SizeToContent.Height, Opacity = 0, ShowInTaskbar = false };
            try
            {
                host.Show();
                foreach (var theme in Enum.GetValues<AppTheme>())
                foreach (var language in Languages.All)
                {
                    ThemeManager.Apply(theme);
                    Strings.Current = language;
                    var status = ProtectionStatusView.Resolve(false, false, true, false, false, FirewallMode.Ask);
                    view.ApplyPresentation(status);
                    host.UpdateLayout();

                    var previousLayout = new StackPanel();
                    System.Windows.Documents.TextElement.SetFontFamily(previousLayout, view.FontFamily);
                    previousLayout.Children.Add(new TextBlock { Text = status.Title, FontSize = 13, FontWeight = FontWeights.Bold });
                    previousLayout.Children.Add(new TextBlock { Text = status.Summary, FontSize = 10.5, Margin = new Thickness(0, 2, 0, 0) });
                    previousLayout.Measure(new Size(220, double.PositiveInfinity));
                    Assert.Equal(previousLayout.DesiredSize.Height, view.ActualHeight, precision: 1);
                    // The LED is the details trigger: no separate glyph button is left.
                    Assert.Equal(Visibility.Visible, view.DetailsButton.Visibility);
                    Assert.Same(view.StatusDot, view.DetailsButton.Content);
                    Assert.Equal(8, view.StatusDot.ActualWidth);
                    Assert.Equal(16, view.DetailsButton.ActualWidth);
                    var buttonOrigin = view.DetailsButton.TranslatePoint(new Point(0, 0), view);
                    Assert.InRange(buttonOrigin.X + view.DetailsButton.ActualWidth, 0, view.ActualWidth);
                    Assert.Equal(BrushFor("BadgeWarnFgBrush"), view.StatusDot.Fill);

                    view.DetailsButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Assert.True(view.DetailsPopup.IsOpen);
                    Assert.Equal(status.Details, view.DetailsText.Text);
                    Assert.Equal(TextWrapping.Wrap, view.DetailsText.TextWrapping);
                    Assert.Equal(TextTrimming.None, view.DetailsText.TextTrimming);
                    Assert.Equal(status.Details, AutomationProperties.GetHelpText(view.DetailsButton));

                    var keyboard = new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(host)!, 0, Key.Escape)
                    { RoutedEvent = Keyboard.PreviewKeyDownEvent };
                    view.DetailsCloseButton.RaiseEvent(keyboard);
                    Assert.True(keyboard.Handled);
                    Assert.False(view.DetailsPopup.IsOpen);
                    Assert.True(view.DetailsButton.Focusable);
                }
            }
            finally
            {
                view.CloseDetails();
                host.Close();
                Strings.Current = previousLanguage;
                ThemeManager.Apply(AppTheme.CyberWall);
            }
        });
    }

    [Fact]
    public void StatusDotTrailsTheTitleOnItsRight()
    {
        PromptStackWindowTests.RunInSta(() =>
        {
            var view = new ProtectionStatusView { FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI") };
            var host = new Window { Content = view, Width = 240, SizeToContent = SizeToContent.Height, Opacity = 0, ShowInTaskbar = false };
            try
            {
                host.Show();
                view.ApplyPresentation(ProtectionStatusView.Resolve(false, false, true, true, false, FirewallMode.Ask));
                host.UpdateLayout();

                var titleOrigin = view.MasterLabel.TranslatePoint(new Point(0, 0), view);
                var titleEnd = view.MasterLabel.TranslatePoint(new Point(view.MasterLabel.ActualWidth, 0), view);
                var dotOrigin = view.StatusDot.TranslatePoint(new Point(0, 0), view);
                Assert.Equal(0, titleOrigin.X, precision: 1);
                Assert.InRange(dotOrigin.X - titleEnd.X, 1, 12);
                var titleCenter = titleOrigin.Y + view.MasterLabel.ActualHeight / 2;
                var dotCenter = dotOrigin.Y + view.StatusDot.ActualHeight / 2;
                Assert.InRange(Math.Abs(dotCenter - titleCenter), 0, 1.5);
            }
            finally
            {
                host.Close();
            }
        });
    }

    [Theory]
    [InlineData(true, true, 4096, 4096, false)]
    [InlineData(false, true, 4096, 4096, true)]
    [InlineData(false, true, 200, 200, false)]
    [InlineData(false, false, 4096, 4096, false)]
    public void StatusDotOnlyPulsesWithSettledProtectionAndTraffic(bool enabling, bool masterOn, double downBps, double upBps, bool expected)
    {
        Assert.Equal(expected, CyberWall.UI.MainWindow.ShouldPulseStatusDot(
            visible: true, minimized: false, renderPaused: false, enabling, masterOn, downBps, upBps));
    }

    private static object BrushFor(string key) => Application.Current.Resources[key];
}

using System.Text.RegularExpressions;

namespace CyberWall.Tests;

/// <summary>
/// WPF keeps a mouse-placed tooltip open inside the convex-hull safe area of
/// its owner and the tooltip itself, so sliding from one segment of the chart
/// time toggle to the next pinned the previous tooltip until the mouse came to
/// a rest. The fix moves the safe area off the hop path: chart tooltips open
/// below their control, and the owners keep a between-show window so the next
/// tooltip opens the moment the old one is dismissed. These tests pin that
/// configuration.
/// </summary>
public class ChartTooltipBehaviorTests
{
    private static string Source(params string[] parts)
    {
        var root = StringsTests.RepositoryRoot();
        return File.ReadAllText(Path.Combine(new[] { root }.Concat(parts).ToArray()));
    }

    private static string StyleBody(string xaml, string key)
    {
        var match = Regex.Match(xaml, $@"<Style x:Key=""{key}""[^>]*>([\s\S]*?)</Style>");
        Assert.True(match.Success, $"The {key} style was not found");
        return match.Groups[1].Value;
    }

    [Fact]
    public void ChartSegmentStylesOpenBelowAndKeepTheQuickSwapWindow()
    {
        var app = Source("src", "CyberWall.UI", "App.xaml");
        foreach (var key in new[] { "ChartSegmentRadioStyle", "ChartPauseButtonStyle" })
        {
            var body = StyleBody(app, key);
            Assert.Contains(@"Property=""ToolTipService.Placement"" Value=""Bottom""", body);
            Assert.True(Regex.IsMatch(body, @"Property=""ToolTipService\.BetweenShowDelay"" Value=""[1-9]\d*"""),
                $"The {key} style must keep a between-show window so its tooltip hands over instantly");
        }
    }

    [Fact]
    public void ChartPillsOpenBelowAndKeepTheQuickSwapWindow()
    {
        var mainWindow = Source("src", "CyberWall.UI", "MainWindow.xaml");
        var traffic = Source("src", "CyberWall.UI", "Views", "TrafficMonitorView.xaml");

        foreach (var (xaml, name) in new[]
        {
            (mainWindow, "FirewallPeakPill"),
            (mainWindow, "FirewallThroughputPill"),
            (traffic, "ChartPeakPill"),
        })
        {
            var start = xaml.IndexOf($"x:Name=\"{name}\"", StringComparison.Ordinal);
            Assert.True(start >= 0, $"{name} was not found");
            var tag = xaml[start..Math.Min(xaml.Length, start + 800)];

            Assert.Contains(@"ToolTipService.Placement=""Bottom""", tag);
            Assert.True(Regex.IsMatch(tag, @"ToolTipService\.BetweenShowDelay=""[1-9]\d*"),
                $"{name} must keep a between-show window so its tooltip hands over instantly");
        }
    }
}

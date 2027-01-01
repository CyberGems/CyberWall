using System.Text.RegularExpressions;

namespace CyberWall.Tests;

/// <summary>
/// WPF's ToolTipService keeps the previous tooltip open while the pointer
/// moves inside the convex-hull safe area of its owner and the tooltip,
/// restarting a short promotion timer on every move, so sliding from "1min"
/// to "5min" on the chart toggle kept showing the "1min" tooltip until the
/// pointer stopped. That heuristic lives in private WPF code with no
/// opt-out, so the chart cluster drives one shared ToolTip directly through
/// the HoverTip attached property, which hands over the instant the pointer
/// lands on a new owner. These tests pin that wiring.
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
    public void TheHoverTipBehaviorDrivesAToolTipFromMouseEnterAndLeave()
    {
        var source = Source("src", "CyberWall.UI", "Controls", "HoverTip.cs");
        Assert.Contains("MouseEnter += OnOwnerEnter", source);
        Assert.Contains("MouseLeave += OnOwnerLeave", source);
        Assert.Contains("PlacementMode.Bottom", source);
        // Leaving an owner hides its tooltip at once, and landing on the next
        // owner shows that one at once rather than after the initial delay.
        Assert.Contains("IsOpen = false", source);
        Assert.Contains("IsOpen = true", source);
    }

    [Fact]
    public void ChartSegmentStylesNoLongerConfigureTheWpfTooltipService()
    {
        var app = Source("src", "CyberWall.UI", "App.xaml");
        foreach (var key in new[] { "ChartSegmentRadioStyle", "ChartPauseButtonStyle" })
        {
            var body = StyleBody(app, key);
            Assert.DoesNotContain("ToolTipService.", body);
        }
    }

    [Fact]
    public void ChartOwnersUseHoverTipInsteadOfWpfTooltips()
    {
        var owners = new[]
        {
            ("MainWindow.xaml.cs", new[]
            {
                "FirewallTime1mBtn", "FirewallTime5mBtn", "FirewallTime10mBtn",
                "FirewallPeakPill", "FirewallPauseChartBtn", "FirewallThroughputPill",
            }),
            ("TrafficMonitorView.xaml.cs", new[]
            {
                "Time1mBtn", "Time5mBtn", "Time10mBtn", "ChartPeakPill", "PauseChartBtn",
            }),
        };

        foreach (var (file, names) in owners)
        {
            var source = Source("src", "CyberWall.UI",
                file == "MainWindow.xaml.cs" ? "MainWindow.xaml.cs" : Path.Combine("Views", file));
            foreach (var name in names)
            {
                Assert.Contains($"HoverTip.SetText({name},", source);
                Assert.DoesNotContain($"{name}.ToolTip =", source);
                Assert.DoesNotContain($"{name}.ToolTip=", source);
            }
        }
    }

    [Fact]
    public void ChartOwnersCarryNoLeftoverToolTipServiceAttributes()
    {
        var mainWindow = Source("src", "CyberWall.UI", "MainWindow.xaml");
        var traffic = Source("src", "CyberWall.UI", "Views", "TrafficMonitorView.xaml");

        foreach (var (xaml, name) in new[]
        {
            (mainWindow, "FirewallPeakPill"),
            (mainWindow, "FirewallThroughputPill"),
            (mainWindow, "FirewallPauseChartBtn"),
            (mainWindow, "FirewallTime1mBtn"),
            (traffic, "ChartPeakPill"),
            (traffic, "PauseChartBtn"),
            (traffic, "Time1mBtn"),
        })
        {
            var start = xaml.IndexOf($"x:Name=\"{name}\"", StringComparison.Ordinal);
            Assert.True(start >= 0, $"{name} was not found");
            var end = xaml.IndexOf('>', start);
            var tag = xaml[start..end];

            Assert.DoesNotContain("ToolTipService.", tag);
            Assert.DoesNotContain("ToolTip=", tag);
        }
    }

    [Fact]
    public void PauseButtonsExposeTheirHoverTipAsTheAccessibleName()
    {
        var mainWindow = Source("src", "CyberWall.UI", "MainWindow.xaml");
        var traffic = Source("src", "CyberWall.UI", "Views", "TrafficMonitorView.xaml");

        foreach (var xaml in new[] { mainWindow, traffic })
        {
            Assert.Contains(
                "AutomationProperties.Name=\"{Binding (ctrl:HoverTip.Text), RelativeSource={RelativeSource Self}}\"",
                xaml);
        }
    }
}

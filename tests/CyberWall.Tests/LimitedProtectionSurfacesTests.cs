using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Markup;
using System.Xml.Linq;
using CyberWall.Common;
using CyberWall.Common.I18n;
using CyberWall.Common.Models;
using CyberWall.Common.Settings;
using CyberWall.UI;
using CyberWall.UI.Dialogs;
using CyberWall.UI.Services;

namespace CyberWall.Tests;

public class LimitedProtectionSurfacesTests
{
    [Theory]
    [InlineData(false, false, true, false, ProtectionState.Limited)]
    [InlineData(false, false, true, true, ProtectionState.Active)]
    [InlineData(false, false, false, false, ProtectionState.Disabled)]
    [InlineData(true, false, false, false, ProtectionState.Enabling)]
    [InlineData(false, true, false, false, ProtectionState.ServiceManaged)]
    public void AllSurfacesShareTheRealEnforcementState(bool enabling, bool owned, bool on, bool real, ProtectionState expected)
    {
        Assert.Equal(expected, ProtectionStateResolver.Resolve(enabling, owned, on, real));
    }

    [Fact]
    public void LimitedTrayTooltipsFitWithoutTruncationInEveryLanguage()
    {
        var previousLanguage = Strings.Current;
        try
        {
            foreach (var language in Languages.All)
            {
                Strings.Current = language;
                var tooltip = TrayTooltipText.Format(TrayService.ResolveTooltip(ProtectionState.Limited));
                Assert.Equal("CyberWall · " + Strings.T("TrayTooltipLimited"), tooltip);
                Assert.DoesNotContain("…", tooltip);
                Assert.True(tooltip.Length <= 63);
                Assert.Equal(Strings.T("TrayTooltipService"), TrayService.ResolveTooltip(ProtectionState.ServiceManaged));
                Assert.Equal(Strings.T("TrayTooltipOff"), TrayService.ResolveTooltip(ProtectionState.Disabled));
                Assert.Equal(Strings.T("ProtectionEnabling"), TrayService.ResolveTooltip(ProtectionState.Enabling));
            }
        }
        finally { Strings.Current = previousLanguage; }
    }

    [Theory]
    [InlineData(ProtectionState.Limited, false)]
    [InlineData(ProtectionState.Disabled, false)]
    [InlineData(ProtectionState.Active, true)]
    [InlineData(ProtectionState.ServiceManaged, true)]
    [InlineData(ProtectionState.Enabling, true)]
    public void AFailedKillswitchDoesNotInventZeroTraffic(ProtectionState state, bool muted)
    {
        Assert.Equal(muted, FloatingTrafficWidget.ShouldMuteTraffic(state, FirewallMode.Killswitch, true, true));
        Assert.True(FloatingTrafficWidget.ShouldMuteTraffic(state, FirewallMode.Ask, false, true));
        Assert.True(FloatingTrafficWidget.ShouldMuteTraffic(state, FirewallMode.Ask, true, false));
        Assert.Equal(state == ProtectionState.Limited ? "BadgeWarnFgBrush" : "BadgeBlockFgBrush",
            FloatingTrafficWidget.ResolveStatusBrushKey(state, true));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FullAndCompactWidgetsShowLimitedProtectionWithRealSpeedsInEveryThemeAndLanguage(bool compact)
    {
        PromptStackWindowTests.RunInSta(() =>
        {
            var settings = typeof(App).GetProperty(nameof(App.Settings), BindingFlags.Static | BindingFlags.Public)!;
            var previousSettings = App.Settings;
            var previousLanguage = Strings.Current;
            settings.SetValue(null, new AppSettings { TrafficWidgetCompactMode = compact });
            var resources = LoadApplicationResources();
            Application.Current.Resources.MergedDictionaries.Add(resources);
            FloatingTrafficWidget? widget = null;
            try
            {
                widget = new FloatingTrafficWidget();
                foreach (var theme in Enum.GetValues<AppTheme>())
                foreach (var language in Languages.All)
                {
                    ThemeManager.Apply(theme);
                    Strings.Current = language;
                    widget.RefreshLanguage();
                    widget.SetFirewallState(ProtectionState.Limited, FirewallMode.Killswitch);
                    typeof(FloatingTrafficWidget).GetField("_snapshot", BindingFlags.Instance | BindingFlags.NonPublic)!
                        .SetValue(widget, new NetworkSpeedSnapshot(2048, 1024, 8192, 4096, "Test adapter", true));
                    typeof(FloatingTrafficWidget).GetField("_online", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(widget, true);
                    typeof(FloatingTrafficWidget).GetMethod("UpdateValues", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(widget, null);
                    var root = (FrameworkElement)widget.Content;
                    root.Measure(new Size(330, double.PositiveInfinity));
                    root.Arrange(new Rect(root.DesiredSize));
                    root.UpdateLayout();

                    Assert.Equal(Strings.T("ProtectionLimited"), widget.HeaderText.Text);
                    Assert.Equal(Strings.T("StatusNoRealBlock"), widget.ProtectionWarningText.Text);
                    Assert.Equal(Visibility.Visible, widget.ProtectionWarningText.Visibility);
                    Assert.Equal(Application.Current.Resources["BadgeWarnFgBrush"], widget.StatusDot.Fill);
                    Assert.Equal(NetworkSpeedService.FormatSpeed(2048), widget.DownValueText.Text);
                    Assert.Equal(NetworkSpeedService.FormatSpeed(1024), widget.UpValueText.Text);
                    Assert.True(widget.ProtectionWarningText.DesiredSize.Width < root.ActualWidth);
                }
                widget.SetFirewallState(ProtectionState.Active, FirewallMode.Ask);
                Assert.Equal(Visibility.Collapsed, widget.ProtectionWarningText.Visibility);
                Assert.Equal("CyberWall", widget.HeaderText.Text);
            }
            finally
            {
                widget?.Close();
                NetworkSpeedService.Instance.Stop();
                Application.Current.Resources.MergedDictionaries.Remove(resources);
                settings.SetValue(null, previousSettings);
                Strings.Current = previousLanguage;
                ThemeManager.Apply(AppTheme.CyberWall);
            }
        });
    }

    internal static ResourceDictionary LoadApplicationResources()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null && !File.Exists(Path.Combine(directory.FullName, "src", "CyberWall.UI", "App.xaml")))
            directory = directory.Parent;
        Assert.NotNull(directory);
        var source = XDocument.Load(Path.Combine(directory.FullName, "src", "CyberWall.UI", "App.xaml"));
        XNamespace presentation = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
        var dictionary = new XElement(presentation + "ResourceDictionary",
            new XAttribute(XNamespace.Xmlns + "x", "http://schemas.microsoft.com/winfx/2006/xaml"),
            source.Root!.Element(presentation + "Application.Resources")!.Elements().Select(element => new XElement(element)));

        // The rebuilt root is a fresh element, so it does not inherit the prefix
        // declarations of the <Application> it was cut from. Any resource that
        // uses one of them (ctrl:SwitchGeometry, i18n:Loc) would fail to parse
        // with "the prefix is not assigned to a namespace". Loose XAML also has
        // no assembly to resolve a bare clr-namespace against, so each one is
        // rewritten with the assembly that owns it.
        foreach (var prefix in source.Root!.Attributes().Where(a => a.IsNamespaceDeclaration))
        {
            var value = prefix.Value;
            if (value.StartsWith("clr-namespace:", StringComparison.Ordinal))
            {
                var ns = value["clr-namespace:".Length..];
                value = ns.Contains("CyberWall.UI", StringComparison.Ordinal)
                    ? $"clr-namespace:{ns};assembly={typeof(CyberWall.UI.MainWindow).Assembly.GetName().Name}"
                    : $"clr-namespace:{ns};assembly={typeof(CyberWall.Common.I18n.Strings).Assembly.GetName().Name}";
            }
            dictionary.SetAttributeValue(prefix.Name, value);
        }

        return (ResourceDictionary)XamlReader.Parse(dictionary.ToString());
    }

    [Fact]
    public void LimitedTrayIconUsesTheWarningColorFromEachTheme()
    {
        PromptStackWindowTests.RunInSta(() =>
        {
            try
            {
                foreach (var theme in Enum.GetValues<AppTheme>())
                {
                    ThemeManager.Apply(theme);
                    var warning = ((SolidColorBrush)Application.Current.Resources["BadgeWarnFgBrush"]).Color;
                    foreach (int size in new[] { 16, 32 })
                    {
                        using var bitmap = AppIconHelper.CreateLimitedShieldIcon(size).ToBitmap();
                        int warningPixels = 0;
                        for (int y = 0; y < bitmap.Height; y++)
                        for (int x = 0; x < bitmap.Width; x++)
                        {
                            var pixel = bitmap.GetPixel(x, y);
                            if (pixel.A > 200 && pixel.R == warning.R && pixel.G == warning.G && pixel.B == warning.B) warningPixels++;
                        }
                        Assert.True(warningPixels > 0, $"{theme} icon at {size}px must contain the theme's warning color.");
                    }
                }
            }
            finally { ThemeManager.Apply(AppTheme.CyberWall); }
        });
    }
}

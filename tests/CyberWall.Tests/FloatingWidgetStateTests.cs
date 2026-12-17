using System.Reflection;
using System.Windows;
using CyberWall.Common.Models;
using CyberWall.Common.Settings;
using CyberWall.UI;
using CyberWall.UI.Dialogs;

namespace CyberWall.Tests;

public class FloatingWidgetStateTests
{
    /// <summary>Pumps the dispatcher so a layout animation can run to its end.</summary>
    private static void Pump(TimeSpan duration)
    {
        var frame = new System.Windows.Threading.DispatcherFrame();
        var timer = new System.Windows.Threading.DispatcherTimer { Interval = duration };
        timer.Tick += (_, _) => { timer.Stop(); frame.Continue = false; };
        timer.Start();
        System.Windows.Threading.Dispatcher.PushFrame(frame);
    }

    /// <summary>
    /// Each view has its own width, and switching views resizes the window to it.
    /// The compact view used to share the full width because WindowChrome ignores a
    /// later Width while SizeToContent is Height; the resize now goes through the
    /// same manual-size step the suite widgets use.
    /// </summary>
    [Fact]
    public void EachWidgetViewKeepsItsOwnWidth()
    {
        PromptStackWindowTests.RunInSta(() =>
        {
            var settings = typeof(App).GetProperty(nameof(App.Settings), BindingFlags.Static | BindingFlags.Public)!;
            var previousSettings = App.Settings;
            settings.SetValue(null, new AppSettings());
            var resources = LimitedProtectionSurfacesTests.LoadApplicationResources();
            Application.Current.Resources.MergedDictionaries.Add(resources);
            FloatingTrafficWidget? widget = null;
            try
            {
                widget = new FloatingTrafficWidget
                {
                    Left = -10000, Top = -10000, ShowActivated = false,
                    WindowStartupLocation = WindowStartupLocation.Manual
                };
                widget.Show();
                widget.UpdateLayout();
                var fullWidth = widget.ActualWidth;

                widget.SetCompactMode(true);
                Pump(TimeSpan.FromMilliseconds(600));
                var compactWidth = widget.ActualWidth;

                widget.SetMiniMode(true);
                Pump(TimeSpan.FromMilliseconds(600));
                var miniWidth = widget.ActualWidth;

                widget.SetCompactMode(false);
                Pump(TimeSpan.FromMilliseconds(600));
                var backToFullWidth = widget.ActualWidth;

                Assert.True(fullWidth > compactWidth, $"compact ({compactWidth}) should be narrower than full ({fullWidth})");
                Assert.True(compactWidth > miniWidth, $"mini ({miniWidth}) should be narrower than compact ({compactWidth})");
                Assert.Equal(fullWidth, backToFullWidth, 1);
            }
            finally
            {
                widget?.Close();
                Application.Current.Resources.MergedDictionaries.Remove(resources);
                settings.SetValue(null, previousSettings);
            }
        });
    }

    [Fact]
    public void TreatsWidgetAsActiveWhileStartupEnableIsRunning()
    {
        var (active, mode) = MainWindow.ResolveWidgetFirewallState(
            isEnabling: true,
            ownedByAnotherHost: false,
            isMasterOn: false,
            configuredMode: FirewallMode.Killswitch,
            serviceMode: FirewallMode.Ask);

        Assert.True(active);
        Assert.Equal(FirewallMode.Killswitch, mode);
    }

    [Fact]
    public void ReportsActiveWhenWindowsServiceOwnsFirewallEngine()
    {
        var (active, mode) = MainWindow.ResolveWidgetFirewallState(
            isEnabling: false,
            ownedByAnotherHost: true,
            isMasterOn: false,
            configuredMode: FirewallMode.Ask,
            serviceMode: FirewallMode.BlockAll);

        Assert.True(active);
        Assert.Equal(FirewallMode.BlockAll, mode);
    }

    [Theory]
    [InlineData(true, FirewallMode.Ask)]
    [InlineData(false, FirewallMode.BlockAll)]
    [InlineData(true, FirewallMode.Killswitch)]
    public void MirrorsLocalEngineStateOnceReady(bool masterOn, FirewallMode serviceMode)
    {
        var (active, mode) = MainWindow.ResolveWidgetFirewallState(
            isEnabling: false,
            ownedByAnotherHost: false,
            isMasterOn: masterOn,
            configuredMode: FirewallMode.Ask,
            serviceMode: serviceMode);

        Assert.Equal(masterOn, active);
        Assert.Equal(serviceMode, mode);
    }

    [Fact]
    public void MiniViewLedBlinksOnTrafficAndSettlesWhenIdle()
    {
        // A busy direction alternates bright and dim, so steady traffic blinks
        // instead of burning solid.
        var pulse = 0.25;
        pulse = FloatingTrafficWidget.NextLedPulse(4096, pulse);
        Assert.Equal(1.0, pulse, 3);
        pulse = FloatingTrafficWidget.NextLedPulse(4096, pulse);
        Assert.Equal(0.45, pulse, 3);
        pulse = FloatingTrafficWidget.NextLedPulse(4096, pulse);
        Assert.Equal(1.0, pulse, 3);

        // Idle ticks decay it in steps until it rests at the dim level.
        pulse = FloatingTrafficWidget.NextLedPulse(0, pulse);
        Assert.Equal(0.65, pulse, 3);
        pulse = FloatingTrafficWidget.NextLedPulse(0, pulse);
        Assert.Equal(0.3, pulse, 3);
        pulse = FloatingTrafficWidget.NextLedPulse(0, pulse);
        Assert.Equal(0.25, pulse, 3);
        // It never drops below the resting level, however long the silence.
        for (var i = 0; i < 10; i++) pulse = FloatingTrafficWidget.NextLedPulse(0, pulse);
        Assert.Equal(0.25, pulse, 3);

        // A trickle below the activity floor does not light it.
        Assert.Equal(0.25, FloatingTrafficWidget.NextLedPulse(0.5, 0.25), 3);
    }
}


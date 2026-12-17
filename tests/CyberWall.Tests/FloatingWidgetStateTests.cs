using CyberWall.Common.Models;
using CyberWall.UI;
using CyberWall.UI.Dialogs;

namespace CyberWall.Tests;

public class FloatingWidgetStateTests
{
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
    public void MiniViewLedFlashesOnTrafficAndSettlesWhenIdle()
    {
        // A busy direction lights the LED at full brightness on the first tick.
        Assert.Equal(1.0, FloatingTrafficWidget.NextLedPulse(4096, 0.2));

        // Idle ticks decay it in steps until it rests at the dim level.
        var pulse = 1.0;
        pulse = FloatingTrafficWidget.NextLedPulse(0, pulse);
        Assert.Equal(0.7, pulse, 3);
        pulse = FloatingTrafficWidget.NextLedPulse(0, pulse);
        Assert.Equal(0.4, pulse, 3);
        pulse = FloatingTrafficWidget.NextLedPulse(0, pulse);
        Assert.Equal(0.2, pulse, 3);
        // It never drops below the resting level, however long the silence.
        for (var i = 0; i < 10; i++) pulse = FloatingTrafficWidget.NextLedPulse(0, pulse);
        Assert.Equal(0.2, pulse, 3);

        // A trickle below the activity floor does not light it.
        Assert.Equal(0.2, FloatingTrafficWidget.NextLedPulse(0.5, 0.2), 3);
    }
}


using CyberWall.UI;

namespace CyberWall.Tests;

/// <summary>
/// The StartMinimized preference must never hide a manual launch. It exists for the
/// logon task, so double-clicking the icon has to show the window even when the
/// setting is on. These cases pin that rule down.
/// </summary>
public class StartupMinimizedTests
{
    private static readonly string[] NoArgs = [];

    [Theory]
    [InlineData("--minimized")]
    [InlineData("--tray")]
    [InlineData("-minimized")]
    [InlineData("/minimized")]
    [InlineData("--MINIMIZED")]
    public void ExplicitFlagMinimizes(string flag)
    {
        Assert.True(App.ShouldStartMinimized([flag], startMinimized: false, onboardingCompleted: true, launchedByTaskScheduler: false));
    }

    [Fact]
    public void LogonTaskWithoutFlagHonorsThePreference()
    {
        Assert.True(App.ShouldStartMinimized(NoArgs, startMinimized: true, onboardingCompleted: true, launchedByTaskScheduler: true));
    }

    [Fact]
    public void LogonTaskWithoutFlagRespectsThePreferenceBeingOff()
    {
        Assert.False(App.ShouldStartMinimized(NoArgs, startMinimized: false, onboardingCompleted: true, launchedByTaskScheduler: true));
    }

    /// <summary>
    /// The important one: a manual launch (Explorer, Start menu, shortcut) is not the
    /// task scheduler, so the preference is ignored and the window is shown.
    /// </summary>
    [Fact]
    public void ManualLaunchIsNeverMinimizedByThePreference()
    {
        Assert.False(App.ShouldStartMinimized(NoArgs, startMinimized: true, onboardingCompleted: true, launchedByTaskScheduler: false));
    }

    [Fact]
    public void ManualLaunchIgnoresUnrelatedArguments()
    {
        Assert.False(App.ShouldStartMinimized(["--something", "file.txt"], startMinimized: true, onboardingCompleted: true, launchedByTaskScheduler: false));
    }

    [Fact]
    public void FirstRunShowsTheWindowEvenFromTheLogonTask()
    {
        Assert.False(App.ShouldStartMinimized(NoArgs, startMinimized: true, onboardingCompleted: false, launchedByTaskScheduler: true));
    }

    [Fact]
    public void FirstRunShowsTheWindowEvenWithAnExplicitFlag()
    {
        Assert.False(App.ShouldStartMinimized(["--minimized"], startMinimized: true, onboardingCompleted: false, launchedByTaskScheduler: false));
    }
}

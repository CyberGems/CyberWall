using System.Text.Json;
using System.Text.Json.Nodes;
using CyberWall.Common.I18n;
using CyberWall.Common.Models;
using CyberWall.Common.Settings;

namespace CyberWall.Tests;

/// <summary>
/// "Restore default settings" must be complete and conservative at the same time: every
/// preference a user can change has to come back, and nothing that identifies the user,
/// describes firewall safety state or belongs to the running session may move.
/// <para>
/// The completeness test compares serialized settings instead of a hand-written property
/// list, so adding a new preference without teaching <c>ResetUserPreferences</c> about it
/// fails the suite instead of silently surviving the reset.
/// </para>
/// </summary>
public class ResetUserPreferencesTests
{
    /// <summary>
    /// Properties the reset deliberately preserves. Everything not listed here is a user
    /// preference and must return to its fresh-install value.
    /// </summary>
    private static readonly HashSet<string> Preserved = new(StringComparer.Ordinal)
    {
        // Identity and safety state.
        nameof(AppSettings.Language),
        nameof(AppSettings.FirewallEnabled),
        nameof(AppSettings.FirewallMode),
        nameof(AppSettings.OnboardingCompleted),
        nameof(AppSettings.ManualBlockDefaultApplied),
        nameof(AppSettings.PolicyRestoreFailed),

        // Preferences that were out of the approved scope for this reset.
        nameof(AppSettings.AutoCheckForUpdates),
        nameof(AppSettings.SkippedUpdateVersion),
        nameof(AppSettings.NotificationsSortBy),
        nameof(AppSettings.AllowedRulesExpanded),
        nameof(AppSettings.BlockedRulesExpanded),
        nameof(AppSettings.TrafficWidgetAlwaysOnTop),
        nameof(AppSettings.TrafficWidgetCompactMode),
        nameof(AppSettings.TrafficWidgetMiniMode),
        nameof(AppSettings.TrafficWidgetShowGraph),
        nameof(AppSettings.TrafficWidgetShowSession),

        // Runtime and session state.
        nameof(AppSettings.RecentSearches),
        nameof(AppSettings.PreferredNetworkAdapterId),
        nameof(AppSettings.PreferredNetworkAdapterName),
        nameof(AppSettings.LastAutoBackupUtc),
        nameof(AppSettings.LastAutoBackupHash),
        nameof(AppSettings.HasSeenTrayPinTip),
        nameof(AppSettings.TrafficWidgetVisible),
        nameof(AppSettings.TrafficWidgetBoundsSaved),
        nameof(AppSettings.TrafficWidgetLeft),
        nameof(AppSettings.TrafficWidgetTop),
        nameof(AppSettings.MainWindowBoundsSaved),
        nameof(AppSettings.MainWindowMonitor),
        nameof(AppSettings.MainWindowLeft),
        nameof(AppSettings.MainWindowTop),
        nameof(AppSettings.MainWindowWidth),
        nameof(AppSettings.MainWindowHeight),
        nameof(AppSettings.MainWindowMaximized),
    };

    [Fact]
    public void ResetReturnsEveryPreferenceToItsFreshInstallValue()
    {
        var fresh = new AppSettings();

        var mutated = new AppSettings
        {
            Theme = AppTheme.Light,
            AccentTint = "magenta",
            NotificationPosition = PopupPosition.TopLeft,
            NotificationMonitor = 2,
            PlaySoundOnPrompt = false,
            CustomSoundPath = @"C:\sounds\custom.wav",
            ToastAppInfoEnabled = false,
            ToastInternetEventsEnabled = false,
            ToastProtectionEventsEnabled = false,
            ToastAutoBlockEnabled = false,
            ShowAppRecommendations = false,
            GlobalHotkey = "Ctrl+Alt+F9",
            WidgetHotkey = "",
            AutoBackupEnabled = false,
            AutoBackupFrequency = BackupFrequency.Weekly,
            BackupRetentionCount = AppSettings.MaxBackupRetention,
            BackupDirectory = @"D:\CyberWall backups",
            RunAtStartup = false,
            StartMinimized = false,
            MinimizeToTrayOnClose = false,
            PopupAutoBlockEnabled = true,
            PopupAutoBlockSeconds = 45,
        };
        mutated.SetFloatingAlertsPause(TimeSpan.FromHours(4));

        mutated.ResetUserPreferences();

        var expected = JsonSerializer.SerializeToNode(fresh)!.AsObject();
        var actual = JsonSerializer.SerializeToNode(mutated)!.AsObject();

        var drift = new List<string>();
        foreach (var (key, value) in expected)
        {
            if (Preserved.Contains(key))
            {
                continue;
            }

            var after = actual[key];
            if (!JsonNode.DeepEquals(value, after))
            {
                drift.Add($"{key} = {after?.ToJsonString() ?? "null"}, expected {value?.ToJsonString() ?? "null"}");
            }
        }

        Assert.True(drift.Count == 0,
            "ResetUserPreferences left these preferences away from their default value:\n  "
            + string.Join("\n  ", drift));
    }

    [Fact]
    public void ResetLeavesIdentitySafetyAndSessionStateUntouched()
    {
        var lastBackup = new DateTime(2026, 11, 20, 3, 15, 0, DateTimeKind.Utc);
        var settings = new AppSettings
        {
            Language = Languages.Spanish,
            FirewallEnabled = false,
            FirewallMode = FirewallMode.Killswitch,
            OnboardingCompleted = true,
            ManualBlockDefaultApplied = true,
            PolicyRestoreFailed = true,

            AutoCheckForUpdates = false,
            SkippedUpdateVersion = "2.5.0",
            NotificationsSortBy = NotificationSortBy.Apps,
            AllowedRulesExpanded = false,
            BlockedRulesExpanded = false,
            TrafficWidgetAlwaysOnTop = false,
            TrafficWidgetCompactMode = true,
            TrafficWidgetMiniMode = true,
            TrafficWidgetShowGraph = false,
            TrafficWidgetShowSession = false,

            PreferredNetworkAdapterId = "{6B2A1F0C-1111-4A2B-9C3D-0E1F2A3B4C5D}",
            PreferredNetworkAdapterName = "Ethernet 2",
            LastAutoBackupUtc = lastBackup,
            LastAutoBackupHash = "9f2c1a",
            HasSeenTrayPinTip = true,
            TrafficWidgetVisible = true,
            TrafficWidgetBoundsSaved = true,
            TrafficWidgetLeft = 40,
            TrafficWidgetTop = 60,
            MainWindowBoundsSaved = true,
            MainWindowMonitor = @"\\.\DISPLAY2",
            MainWindowLeft = 120,
            MainWindowTop = 80,
            MainWindowWidth = 1280,
            MainWindowHeight = 800,
            MainWindowMaximized = true,
        };
        // Written directly: AddRecentSearch persists to the real settings file, and a test
        // must never touch the machine it runs on.
        settings.RecentSearches.Add("steam");
        settings.RecentSearches.Add("discord");

        settings.ResetUserPreferences();

        Assert.Equal("es", settings.Language.Code);
        Assert.False(settings.FirewallEnabled);
        Assert.Equal(FirewallMode.Killswitch, settings.FirewallMode);
        Assert.True(settings.OnboardingCompleted);
        Assert.True(settings.ManualBlockDefaultApplied);
        Assert.True(settings.PolicyRestoreFailed);

        Assert.False(settings.AutoCheckForUpdates);
        Assert.Equal("2.5.0", settings.SkippedUpdateVersion);
        Assert.Equal(NotificationSortBy.Apps, settings.NotificationsSortBy);
        Assert.False(settings.AllowedRulesExpanded);
        Assert.False(settings.BlockedRulesExpanded);
        Assert.False(settings.TrafficWidgetAlwaysOnTop);
        Assert.True(settings.TrafficWidgetCompactMode);
        Assert.True(settings.TrafficWidgetMiniMode);
        Assert.False(settings.TrafficWidgetShowGraph);
        Assert.False(settings.TrafficWidgetShowSession);

        Assert.Equal("{6B2A1F0C-1111-4A2B-9C3D-0E1F2A3B4C5D}", settings.PreferredNetworkAdapterId);
        Assert.Equal("Ethernet 2", settings.PreferredNetworkAdapterName);
        Assert.Equal(lastBackup, settings.LastAutoBackupUtc);
        Assert.Equal("9f2c1a", settings.LastAutoBackupHash);
        Assert.True(settings.HasSeenTrayPinTip);
        Assert.True(settings.TrafficWidgetVisible);
        Assert.True(settings.TrafficWidgetBoundsSaved);
        Assert.Equal(40, settings.TrafficWidgetLeft);
        Assert.Equal(60, settings.TrafficWidgetTop);

        Assert.True(settings.MainWindowBoundsSaved);
        Assert.Equal(@"\\.\DISPLAY2", settings.MainWindowMonitor);
        Assert.Equal(120, settings.MainWindowLeft);
        Assert.Equal(80, settings.MainWindowTop);
        Assert.Equal(1280, settings.MainWindowWidth);
        Assert.Equal(800, settings.MainWindowHeight);
        Assert.True(settings.MainWindowMaximized);

        Assert.Equal(new[] { "steam", "discord" }, settings.RecentSearches);
    }

    [Theory]
    [InlineData(AppSettings.MinBackupRetention)]
    [InlineData(5)]
    [InlineData(AppSettings.MaxBackupRetention)]
    [InlineData(99)]
    public void ResetClampsBackupRetentionBackIntoRange(int stored)
    {
        var settings = new AppSettings { BackupRetentionCount = stored };

        settings.ResetUserPreferences();

        Assert.Equal(AppSettings.DefaultBackupRetention, settings.BackupRetentionCount);
        Assert.InRange(settings.BackupRetentionCount, AppSettings.MinBackupRetention, AppSettings.MaxBackupRetention);
    }

    [Fact]
    public void ResetResumesFloatingAlertsWithoutTouchingCategoryPreferences()
    {
        var settings = new AppSettings
        {
            ToastAppInfoEnabled = false,
            ToastInternetEventsEnabled = false,
        };
        settings.SetFloatingAlertsPause(null);

        settings.ResetUserPreferences();

        Assert.False(settings.FloatingAlertsPausedPermanent);
        Assert.Null(settings.FloatingAlertsPausedUntilUtc);
        Assert.False(settings.IsFloatingAlertsPaused());

        // Nothing left to clear, and the category toggles came back with the rest.
        Assert.False(settings.ClearFloatingAlertsPause());
        Assert.True(settings.ToastAppInfoEnabled);
        Assert.True(settings.ToastInternetEventsEnabled);
    }

    [Fact]
    public void ResetDropsTheCustomBackupFolder()
    {
        var settings = new AppSettings { BackupDirectory = @"E:\Backups\CyberWall" };

        settings.ResetUserPreferences();

        // An empty folder means "use the default location" again.
        Assert.Equal("", settings.BackupDirectory);
    }

    [Fact]
    public void ResetIsIdempotent()
    {
        var settings = new AppSettings
        {
            Theme = AppTheme.Gray,
            GlobalHotkey = "Ctrl+Alt+F8",
            PopupAutoBlockEnabled = true,
        };

        settings.ResetUserPreferences();
        var once = JsonSerializer.Serialize(settings);
        settings.ResetUserPreferences();

        Assert.Equal(once, JsonSerializer.Serialize(settings));
    }
}

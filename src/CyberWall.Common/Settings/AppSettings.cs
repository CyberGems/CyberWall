using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using CyberWall.Common.I18n;
using CyberWall.Common.IO;
namespace CyberWall.Common.Settings;

public enum AppTheme { CyberWall, Gray, Light }

public enum PopupPosition
{
    TopLeft,
    TopCenter,
    TopRight,
    Left,
    Right,
    BottomLeft,
    BottomCenter,
    BottomRight
}

public enum BackupFrequency { OnChange, Daily, Weekly }

public enum NotificationSortBy { Date, Type, Apps }

public sealed class AppSettings
{
    [JsonConverter(typeof(LanguageJsonConverter))]
    public Lang Language { get; set; } = Languages.Default;
    public AppTheme Theme { get; set; } = AppTheme.CyberWall;
    /// <summary>
    /// Accent tint id (see <c>AccentTints</c>). Stored as a string so a profile
    /// from a newer or older build still loads; an unknown id falls back to the
    /// signature cyan instead of failing the whole deserialization.
    /// </summary>
    public string AccentTint { get; set; } = "cyan";
    public bool FirewallEnabled { get; set; } = true;

    [JsonConverter(typeof(FirewallModeConverter))]
    public Models.FirewallMode FirewallMode { get; set; } = Models.FirewallMode.Ask;
    public PopupPosition NotificationPosition { get; set; } = PopupPosition.BottomRight;
    public int NotificationMonitor { get; set; } = -1; // -1 = Active monitor under cursor
    public bool AutoCheckForUpdates { get; set; } = true;
    public string? SkippedUpdateVersion { get; set; }
    // The installer owns the initial startup opt-in and Settings the permanent
    // control. A fresh profile starts with startup off; App.OnStartup reconciles
    // this value with the real Windows registration, so a task created by the
    // installer or an older profile wins over the default.
    public bool RunAtStartup { get; set; }
    public bool StartMinimized { get; set; } = true;
    public bool MinimizeToTrayOnClose { get; set; } = true;
    public bool PlaySoundOnPrompt { get; set; } = true;

    /// <summary>
    /// System-wide shortcut that shows and hides the main window. Empty means disabled.
    /// </summary>
    public string GlobalHotkey { get; set; } = "Alt+Shift+W";

    /// <summary>
    /// System-wide shortcut that shows and hides the floating traffic widget. Empty means disabled.
    /// </summary>
    public string WidgetHotkey { get; set; } = "Alt+Shift+F2";
    public string? CustomSoundPath { get; set; } = null;
    public bool PopupAutoBlockEnabled { get; set; } = false;
    public int PopupAutoBlockSeconds { get; set; } = 300;

    /// <summary>
    /// Existing installations used to auto-block unanswered prompts. This flag lets the
    /// upgrade turn that off exactly once, without undoing a later user choice.
    /// </summary>
    public bool ManualBlockDefaultApplied { get; set; } = false;
    public bool ToastAppInfoEnabled { get; set; } = true;
    public bool ToastInternetEventsEnabled { get; set; } = true;
    public bool ToastProtectionEventsEnabled { get; set; } = true;
    public bool ToastAutoBlockEnabled { get; set; } = true;
    public bool FloatingAlertsPausedPermanent { get; set; } = false;
    public DateTime? FloatingAlertsPausedUntilUtc { get; set; } = null;

    /// <summary>
    /// Normalizes the stored pause expiry timestamp to UTC.
    /// </summary>
    public DateTime? GetFloatingAlertsPauseExpiryUtc()
    {
        if (FloatingAlertsPausedUntilUtc is not DateTime until) return null;
        return until.Kind switch
        {
            DateTimeKind.Utc => until,
            DateTimeKind.Unspecified => DateTime.SpecifyKind(until, DateTimeKind.Utc),
            _ => until.ToUniversalTime()
        };
    }

    /// <summary>
    /// True while regular floating toast alerts are silenced from the tray menu, either
    /// permanently or until the stored UTC expiry timestamp. Interactive permission
    /// prompts and the Notifications panel are never paused.
    /// </summary>
    public bool IsFloatingAlertsPaused(DateTime? nowUtc = null)
    {
        if (FloatingAlertsPausedPermanent) return true;
        var expiry = GetFloatingAlertsPauseExpiryUtc();
        return expiry is DateTime untilUtc && untilUtc > (nowUtc ?? DateTime.UtcNow);
    }

    /// <summary>
    /// Applies a timed or permanent pause for regular floating alerts without altering
    /// the user's granular per-category toast preferences.
    /// </summary>
    public void SetFloatingAlertsPause(TimeSpan? duration, DateTime? nowUtc = null)
    {
        if (duration is { } span && span > TimeSpan.Zero)
        {
            FloatingAlertsPausedUntilUtc = (nowUtc ?? DateTime.UtcNow) + span;
            FloatingAlertsPausedPermanent = false;
        }
        else
        {
            FloatingAlertsPausedUntilUtc = null;
            FloatingAlertsPausedPermanent = true;
        }
    }

    /// <summary>
    /// Clears any active or stale pause for regular floating alerts.
    /// </summary>
    public bool ClearFloatingAlertsPause()
    {
        if (!FloatingAlertsPausedPermanent && FloatingAlertsPausedUntilUtc == null)
            return false;

        FloatingAlertsPausedPermanent = false;
        FloatingAlertsPausedUntilUtc = null;
        return true;
    }

    /// <summary>
    /// Central gate used by regular floating toasts and tray balloons. Critical safety
    /// alerts pass <paramref name="bypassPause"/> as true so they are never suppressed.
    /// </summary>
    public static bool ShouldSuppressRegularFloatingAlert(AppSettings? settings, bool bypassPause = false, DateTime? nowUtc = null)
        => !bypassPause && settings?.IsFloatingAlertsPaused(nowUtc) == true;
    public bool AllowedRulesExpanded { get; set; } = true;
    public bool BlockedRulesExpanded { get; set; } = true;
    public bool SettingsGeneralExpanded { get; set; } = true;
    public bool SettingsLocationExpanded { get; set; } = true;
    public bool SettingsSystemExpanded { get; set; } = true;
    public bool SettingsRulesExpanded { get; set; } = true;
    public bool SettingsBackupsExpanded { get; set; } = true;
    public bool SettingsRestoreDefaultsExpanded { get; set; } = true;
    public List<string> RecentSearches { get; set; } = new();

    public void AddRecentSearch(string query)
    {
        if (string.IsNullOrWhiteSpace(query)) return;
        var trimmed = query.Trim();
        RecentSearches.RemoveAll(s => string.Equals(s, trimmed, StringComparison.OrdinalIgnoreCase));
        RecentSearches.Insert(0, trimmed);
        if (RecentSearches.Count > 3)
        {
            RecentSearches.RemoveRange(3, RecentSearches.Count - 3);
        }
        Save();
    }

    public void ClearRecentSearches()
    {
        RecentSearches.Clear();
        Save();
    }
    public bool MainWindowBoundsSaved { get; set; } = false;
    public string MainWindowMonitor { get; set; } = "";

    // Floating traffic widget (desktop companion window).
    public bool TrafficWidgetVisible { get; set; } = false;
    public bool TrafficWidgetAlwaysOnTop { get; set; } = true;
    public bool TrafficWidgetCompactMode { get; set; } = false;
    /// <summary>The third, smallest widget view: one big speed readout and two activity LEDs.</summary>
    public bool TrafficWidgetMiniMode { get; set; } = false;
    public bool TrafficWidgetShowGraph { get; set; } = true;
    public bool TrafficWidgetShowSession { get; set; } = true;
    public bool HasSeenTrayPinTip { get; set; } = false;
    public bool TrafficWidgetBoundsSaved { get; set; } = false;
    public double TrafficWidgetLeft { get; set; }
    public double TrafficWidgetTop { get; set; }
    public double MainWindowLeft { get; set; }
    public double MainWindowTop { get; set; }
    public double MainWindowWidth { get; set; }
    public double MainWindowHeight { get; set; }
    public bool MainWindowMaximized { get; set; }

    /// <summary>
    /// Set when the firewall policy could not be restored while closing. The next
    /// start warns the user, because the host may be left without connectivity.
    /// </summary>
    public bool PolicyRestoreFailed { get; set; }

    // Automated & manual backups (retention strictly clamped between 1 and 7, default 3).
    public const int MinBackupRetention = 1;
    public const int MaxBackupRetention = 7;
    public const int DefaultBackupRetention = 3;

    private int _backupRetentionCount = DefaultBackupRetention;

    public bool AutoBackupEnabled { get; set; } = true;
    public BackupFrequency AutoBackupFrequency { get; set; } = BackupFrequency.Daily;

    public int BackupRetentionCount
    {
        get => _backupRetentionCount;
        set => _backupRetentionCount = Math.Clamp(value, MinBackupRetention, MaxBackupRetention);
    }

    public string BackupDirectory { get; set; } = "";
    public DateTime? LastAutoBackupUtc { get; set; } = null;
    public string? LastAutoBackupHash { get; set; } = null;

    /// <summary>
    /// Optional ID of the network adapter pinned for traffic speed & telemetry.
    /// Empty means automatic primary-adapter detection.
    /// </summary>
    public string PreferredNetworkAdapterId { get; set; } = "";
    public string PreferredNetworkAdapterName { get; set; } = "";
    public NotificationSortBy NotificationsSortBy { get; set; } = NotificationSortBy.Date;
    public bool ShowAppRecommendations { get; set; } = true;

    /// <summary>
    /// Set true once the first-run welcome guide finishes or is skipped. Existing
    /// installations upgrade with this defaulted to true so they are not interrupted.
    /// </summary>
    public bool OnboardingCompleted { get; set; } = false;

    public static event Action? Saved;

    /// <summary>
    /// Test seam: points the settings file at a throwaway path without touching
    /// the machine-wide profile. The app never sets it.
    /// </summary>
    internal static string? SettingsPathOverride { get; set; }

    private static string Path => SettingsPathOverride
        ?? System.IO.Path.Combine(AppDataPaths.RootDirectory, "settings.json");

    /// <summary>
    /// Copies user preferences from a restored settings snapshot onto this live instance,
    /// preserving transient runtime/session geometry and clamping backup retention bounds.
    /// </summary>
    public void ApplyRestoredPreferences(AppSettings restored)
    {
        Language = restored.Language;
        Theme = restored.Theme;
        FirewallEnabled = restored.FirewallEnabled;
        FirewallMode = restored.FirewallMode;
        NotificationPosition = restored.NotificationPosition;
        NotificationMonitor = restored.NotificationMonitor;
        AutoCheckForUpdates = restored.AutoCheckForUpdates;
        RunAtStartup = restored.RunAtStartup;
        StartMinimized = restored.StartMinimized;
        MinimizeToTrayOnClose = restored.MinimizeToTrayOnClose;
        PlaySoundOnPrompt = restored.PlaySoundOnPrompt;
        GlobalHotkey = restored.GlobalHotkey?.Trim() ?? "";
        WidgetHotkey = restored.WidgetHotkey?.Trim() ?? "";
        CustomSoundPath = restored.CustomSoundPath;
        PopupAutoBlockEnabled = restored.PopupAutoBlockEnabled;
        PopupAutoBlockSeconds = Math.Clamp(restored.PopupAutoBlockSeconds, 10, 3600);
        ToastAppInfoEnabled = restored.ToastAppInfoEnabled;
        ToastInternetEventsEnabled = restored.ToastInternetEventsEnabled;
        ToastProtectionEventsEnabled = restored.ToastProtectionEventsEnabled;
        ToastAutoBlockEnabled = restored.ToastAutoBlockEnabled;
        AllowedRulesExpanded = restored.AllowedRulesExpanded;
        BlockedRulesExpanded = restored.BlockedRulesExpanded;
        SettingsGeneralExpanded = restored.SettingsGeneralExpanded;
        SettingsLocationExpanded = restored.SettingsLocationExpanded;
        SettingsSystemExpanded = restored.SettingsSystemExpanded;
        SettingsRulesExpanded = restored.SettingsRulesExpanded;
        SettingsBackupsExpanded = restored.SettingsBackupsExpanded;
        SettingsRestoreDefaultsExpanded = restored.SettingsRestoreDefaultsExpanded;
        TrafficWidgetAlwaysOnTop = restored.TrafficWidgetAlwaysOnTop;
        TrafficWidgetCompactMode = restored.TrafficWidgetCompactMode;
        TrafficWidgetMiniMode = restored.TrafficWidgetMiniMode;
        TrafficWidgetShowGraph = restored.TrafficWidgetShowGraph;
        TrafficWidgetShowSession = restored.TrafficWidgetShowSession;
        AutoBackupEnabled = restored.AutoBackupEnabled;
        AutoBackupFrequency = restored.AutoBackupFrequency;
        BackupRetentionCount = restored.BackupRetentionCount;
        PreferredNetworkAdapterId = restored.PreferredNetworkAdapterId ?? "";
        PreferredNetworkAdapterName = restored.PreferredNetworkAdapterName ?? "";
        NotificationsSortBy = restored.NotificationsSortBy;
        ShowAppRecommendations = restored.ShowAppRecommendations;

        // Keep existing custom backup folder if the restored one points to a missing drive/root.
        if (!string.IsNullOrWhiteSpace(restored.BackupDirectory))
        {
            var root = System.IO.Path.GetPathRoot(restored.BackupDirectory.Trim());
            if (!string.IsNullOrEmpty(root) && Directory.Exists(root))
            {
                BackupDirectory = restored.BackupDirectory.Trim();
            }
        }
        else
        {
            BackupDirectory = "";
        }
    }

    /// <summary>
    /// Restores the preferences a user can change in Settings to the values a fresh
    /// install ships with.
    /// <para>
    /// Deliberately left alone: the language, the firewall state and mode, the rules
    /// themselves (they live outside settings), the onboarding state, the one-time upgrade
    /// markers, window and widget geometry, the floating widget's display options, the
    /// update-check preference, the notification sort order, the pinned network adapter,
    /// the last backup markers and the search history. Those are identity, safety state or
    /// runtime state, and a preference reset must not silently change them.
    /// </para>
    /// </summary>
    public void ResetUserPreferences()
    {
        // Appearance.
        Theme = AppTheme.CyberWall;
        AccentTint = "cyan";

        // Notifications and sound.
        NotificationPosition = PopupPosition.BottomRight;
        NotificationMonitor = -1;
        PlaySoundOnPrompt = true;
        CustomSoundPath = null;
        ToastAppInfoEnabled = true;
        ToastInternetEventsEnabled = true;
        ToastProtectionEventsEnabled = true;
        ToastAutoBlockEnabled = true;
        ShowAppRecommendations = true;
        ClearFloatingAlertsPause();

        // Shortcuts.
        GlobalHotkey = "Alt+Shift+W";
        WidgetHotkey = "Alt+Shift+F2";

        // Backups.
        AutoBackupEnabled = true;
        AutoBackupFrequency = BackupFrequency.Daily;
        BackupRetentionCount = DefaultBackupRetention;
        BackupDirectory = "";

        // Startup and closing.
        RunAtStartup = false;
        StartMinimized = true;
        MinimizeToTrayOnClose = true;

        // Prompt auto-block.
        PopupAutoBlockEnabled = false;
        PopupAutoBlockSeconds = 300;

        // Settings section layout.
        SettingsGeneralExpanded = true;
        SettingsLocationExpanded = true;
        SettingsSystemExpanded = true;
        SettingsRulesExpanded = true;
        SettingsBackupsExpanded = true;
        SettingsRestoreDefaultsExpanded = true;
    }

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(Path))
            {
                var rawJson = File.ReadAllText(Path);
                var loaded = JsonSerializer.Deserialize<AppSettings>(rawJson) ?? new AppSettings();
                var changed = ApplyManualBlockDefault(loaded);
                changed |= ApplyOnboardingDefault(loaded, rawJson);
                if (changed)
                    loaded.Save();
                return loaded;
            }
        }
        catch { }

        var s = new AppSettings();
        s.ManualBlockDefaultApplied = true;
        s.Language = Languages.FromCulture(System.Globalization.CultureInfo.CurrentUICulture);
        return s;
    }

    /// <summary>
    /// Existing installations created before first-run onboarding existed do not contain
    /// the marker in settings.json; default them to completed once so upgrades stay quiet.
    /// </summary>
    internal static bool ApplyOnboardingDefault(AppSettings settings, string rawJson)
    {
        if (settings.OnboardingCompleted) return false;
        try
        {
            using var doc = JsonDocument.Parse(rawJson);
            if (doc.RootElement.ValueKind == JsonValueKind.Object &&
                !doc.RootElement.TryGetProperty(nameof(OnboardingCompleted), out _))
            {
                settings.OnboardingCompleted = true;
                return true;
            }
        }
        catch { }
        return false;
    }

    /// <summary>
    /// One-time upgrade for settings written before unanswered prompts stopped blocking
    /// by default. A file without the marker is treated as an old install.
    /// </summary>
    internal static bool ApplyManualBlockDefault(AppSettings settings)
    {
        if (settings.ManualBlockDefaultApplied) return false;
        settings.PopupAutoBlockEnabled = false;
        settings.ManualBlockDefaultApplied = true;
        return true;
    }

    public void Save() => TrySave();

    public bool TrySave()
    {
        try
        {
            AtomicFile.WriteAllText(Path, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"AppSettings: could not save settings: {ex.Message}");
            return false;
        }

        try { Saved?.Invoke(); }
        catch (Exception ex) { Debug.WriteLine($"AppSettings: settings saved but subscriber failed: {ex.Message}"); }
        return true;
    }
}

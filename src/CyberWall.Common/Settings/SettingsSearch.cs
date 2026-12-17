using System.Globalization;
using System.Text;

namespace CyberWall.Common.Settings;

/// <summary>
/// One logical setting in the Settings view. The id is also the marker the view
/// uses to show or hide its real controls, so labels, descriptions, options and
/// section names are the only text the search ever reads.
/// </summary>
public sealed record SettingsSearchEntry(
    string Id,
    string SectionKey,
    IReadOnlyList<string> TextKeys,
    IReadOnlyList<string>? OptionKeys = null,
    IReadOnlyList<string>? Literals = null);

/// <summary>
/// Pure matching rules for the Settings search field. The view supplies the
/// active translations and any runtime option labels (monitor names, adapters,
/// backup frequencies); this type stays independent of WPF and of the UI state.
/// </summary>
public static class SettingsSearch
{
    public static readonly IReadOnlyList<SettingsSearchEntry> Entries =
    [
        new("general.language", "SecGeneralAppearance",
            ["OnboardingLanguageLabel", "LanguageDesc"]),
        new("general.theme", "SecGeneralAppearance",
            ["AppThemeLabel", "AppThemeDesc", "ThemeGray", "ThemeLight", "ThemeAppliesInstantly"],
            Literals: ["CyberWall"]),
        new("general.tint", "SecGeneralAppearance",
            ["AccentTintLabel", "AccentTintDesc"],
            OptionKeys: ["cyan", "coral", "blue", "violet", "green", "amber", "rose", "silver"]),
        new("general.welcomeGuide", "SecGeneralAppearance",
            ["ShowWelcomeGuideTitle", "ShowWelcomeGuideDesc", "ShowWelcomeGuide"]),

        new("location.position", "SecLocationAlerts",
            ["NotificationPosition", "NotificationPositionDesc", "PosDesc", "SettingsLocationSharedHdr"]),
        new("location.monitor", "SecLocationAlerts",
            ["NotificationMonitor", "NotificationMonitorDesc", "MonDesc", "SettingsLocationSharedHdr"]),
        new("location.testNotification", "SecLocationAlerts",
            ["TestNotification", "TestNotifDesc", "PreviewPopup", "SettingsLocationSharedHdr"]),
        new("location.promptSound", "SecLocationAlerts",
            ["PromptSoundToggle", "PromptSoundDesc", "SettingsPermissionPromptsHdr", "SettingsPermissionPromptsNote"]),
        new("location.customSound", "SecLocationAlerts",
            ["DefaultSound", "BrowseSound", "ResetSound", "PreviewSound", "PromptSoundDesc", "SettingsPermissionPromptsHdr"]),
        new("toast.appInfo", "SecLocationAlerts",
            ["ToastAppInfoTitle", "ToastAppInfoDesc", "ToastNotificationsHdr", "ToastNotificationsNote"]),
        new("toast.internet", "SecLocationAlerts",
            ["ToastInternetTitle", "ToastInternetDesc", "ToastNotificationsHdr", "ToastNotificationsNote"]),
        new("toast.protection", "SecLocationAlerts",
            ["ToastProtectionTitle", "ToastProtectionDesc", "ToastNotificationsHdr", "ToastNotificationsNote"]),
        new("toast.autoBlock", "SecLocationAlerts",
            ["ToastAutoBlockTitle", "ToastAutoBlockDesc", "ToastNotificationsHdr", "ToastNotificationsNote"]),
        new("location.networkAdapter", "SecLocationAlerts",
            ["NetworkAdapter", "NetworkAdapterDesc", "NetworkAdapterAuto", "NetworkAdapterAutoShort", "NetworkAdapterSwitchTooltip"]),

        new("system.runAtStartup", "SystemHeader",
            ["RunAtStartup", "RunAtStartupDesc", "SysGroupStartup"]),
        new("system.startMinimized", "SystemHeader",
            ["StartMinimized", "StartMinimizedDesc", "SysGroupStartup"]),
        new("system.minimizeToTray", "SystemHeader",
            ["MinimizeToTrayOnClose", "MinimizeToTrayOnCloseDesc", "SysGroupStartup"]),
        new("system.updateNotifications", "SystemHeader",
            ["AutoUpdateTitle", "AutoUpdateDesc", "SysGroupUpdates"]),
        new("system.recommendations", "SystemHeader",
            ["ShowAppRecommendations", "ShowAppRecommendationsDesc", "SysGroupUpdates"]),
        new("system.autoBlock", "SystemHeader",
            ["PopupAutoBlock", "PopupAutoBlockDesc", "SysGroupPrompts"]),
        new("system.autoBlockWait", "SystemHeader",
            ["PopupAutoBlockWait", "PopupAutoBlockDesc", "SysGroupPrompts"]),
        new("system.globalHotkey", "SystemHeader",
            ["GlobalHotkeyTitle", "GlobalHotkeyDesc", "GlobalHotkeyReset", "GlobalHotkeyClear", "GlobalHotkeyCaptureHint",
             "GlobalHotkeyUnavailable", "GlobalHotkeyDuplicate", "SysGroupShortcuts"]),
        new("system.widgetHotkey", "SystemHeader",
            ["WidgetHotkeyTitle", "WidgetHotkeyDesc", "GlobalHotkeyReset", "GlobalHotkeyClear", "GlobalHotkeyCaptureHint",
             "GlobalHotkeyUnavailable", "GlobalHotkeyDuplicate", "SysGroupShortcuts"]),

        new("rules.clearAll", "SecRules",
            ["ClearAllRules", "ClearAllRulesDesc", "ClearAllRulesShort"]),

        new("backups.autoBackup", "SecBackups",
            ["AutoBackupEnabled", "AutoBackupEnabledDesc"]),
        new("backups.frequency", "SecBackups",
            ["AutoBackupFreq", "AutoBackupFreqDesc"]),
        new("backups.retention", "SecBackups",
            ["BackupRetentionCount", "BackupRetentionCountDesc", "BackupRetentionCountDescShort"]),
        new("backups.folder", "SecBackups",
            ["BackupFolder", "BackupFolderDesc", "BackupFolderBrowse", "BackupFolderOpen", "BackupFolderReset", "BackupFolderInvalid"]),
        new("backups.actions", "SecBackups",
            ["BackupNowBtn", "BackupRestoreBtn"]),

        new("restore.defaults", "SecRestoreDefaults",
            ["RestoreDefaultsTitle", "RestoreDefaultsDesc", "RestoreDefaultsBtn"])
    ];

    /// <summary>
    /// Unicode decomposition, combining-mark removal, invariant lowercasing and
    /// whitespace collapsing. Search compares normalized text only, so accents
    /// and case never decide whether a setting is found.
    /// </summary>
    public static string Normalize(string? value)
    {
        var raw = value ?? string.Empty;
        string decomposed;
        try
        {
            decomposed = raw.Normalize(NormalizationForm.FormD);
        }
        catch (ArgumentException)
        {
            decomposed = raw;
        }

        var builder = new StringBuilder(decomposed.Length);
        var pendingSpace = false;

        foreach (var ch in decomposed)
        {
            var category = CharUnicodeInfo.GetUnicodeCategory(ch);
            if (category is UnicodeCategory.NonSpacingMark
                or UnicodeCategory.SpacingCombiningMark
                or UnicodeCategory.EnclosingMark)
            {
                continue;
            }

            if (char.IsWhiteSpace(ch))
            {
                if (builder.Length > 0) pendingSpace = true;
                continue;
            }

            if (pendingSpace)
            {
                builder.Append(' ');
                pendingSpace = false;
            }

            builder.Append(char.ToLowerInvariant(ch));
        }

        return builder.ToString();
    }

    /// <summary>Whitespace-separated tokens of a normalized query, without duplicates.</summary>
    public static IReadOnlyList<string> Tokenize(string? query)
    {
        var normalized = Normalize(query);
        if (normalized.Length == 0) return [];

        var seen = new HashSet<string>(StringComparer.Ordinal);
        var tokens = new List<string>();
        foreach (var token in normalized.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (seen.Add(token)) tokens.Add(token);
        }

        return tokens;
    }

    /// <summary>True when the query is empty or every token appears in at least one text.</summary>
    public static bool Matches(string? query, IEnumerable<string> texts)
    {
        var tokens = Tokenize(query);
        if (tokens.Count == 0) return true;

        var normalized = texts
            .Select(Normalize)
            .Where(text => text.Length > 0)
            .ToList();

        return Matches(tokens, normalized);
    }

    /// <summary>Token-level matcher used after normalization has already happened.</summary>
    public static bool Matches(IReadOnlyList<string> tokens, IReadOnlyList<string> normalizedTexts)
    {
        if (tokens.Count == 0) return true;

        foreach (var token in tokens)
        {
            if (!normalizedTexts.Any(text => text.Contains(token, StringComparison.Ordinal)))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Returns the entries visible for the query, preserving the on-screen order.
    /// An empty or whitespace-only query returns every entry.
    /// </summary>
    public static IReadOnlyList<SettingsSearchEntry> Filter(
        string? query,
        Func<string, string> localize,
        Func<SettingsSearchEntry, IEnumerable<string>>? extraTexts = null)
    {
        var tokens = Tokenize(query);
        if (tokens.Count == 0) return Entries;

        var matches = new List<SettingsSearchEntry>();
        foreach (var entry in Entries)
        {
            var texts = new List<string> { localize(entry.SectionKey) };
            foreach (var key in entry.TextKeys) texts.Add(localize(key));
            if (entry.OptionKeys != null)
            {
                foreach (var key in entry.OptionKeys) texts.Add(localize(key));
            }
            if (entry.Literals != null) texts.AddRange(entry.Literals);
            if (extraTexts != null) texts.AddRange(extraTexts(entry));

            var normalized = texts
                .Where(text => !string.IsNullOrWhiteSpace(text))
                .Select(Normalize)
                .Where(text => text.Length > 0)
                .ToList();

            if (Matches(tokens, normalized)) matches.Add(entry);
        }

        return matches;
    }
}

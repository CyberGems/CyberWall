using System.Globalization;
using System.Text;
using CyberWall.Common.I18n;
using CyberWall.Common.Settings;

namespace CyberWall.UI.Controls;

internal sealed record KeyboardShortcutEntry(
    string Id,
    string Label,
    IReadOnlyList<string> Chords,
    string? EmptyLabel = null);

internal sealed record KeyboardShortcutGroup(
    string Id,
    string Label,
    IReadOnlyList<KeyboardShortcutEntry> Entries);

/// <summary>
/// Single source for the in-app keyboard shortcuts sheet. Fixed combinations mirror
/// <see cref="KeyboardShortcuts"/> and the window handlers; the global hotkeys come from
/// live settings so the sheet never advertises a chord the app no longer listens to.
/// </summary>
internal static class KeyboardShortcutsSheet
{
    internal static IReadOnlyList<KeyboardShortcutGroup> Build(AppSettings settings)
    {
        var globalEntries = new[]
        {
            HotkeyEntry("toggle-window", Strings.T("ShortcutsShowHide"), settings.GlobalHotkey),
            HotkeyEntry("toggle-widget", Strings.T("ShortcutsShowHideWidget"), settings.WidgetHotkey)
        };

        return new[]
        {
            new KeyboardShortcutGroup("general", Strings.T("ShortcutsGroupGeneral"), new[]
            {
                Entry("about", Strings.T("About"), KeyboardShortcuts.About),
                Entry("more", Strings.T("MoreOptions"), KeyboardShortcuts.More),
                Entry("updates", Strings.T("CheckForUpdates"), KeyboardShortcuts.Update),
                Entry("notifications", Strings.T("Notifications"), KeyboardShortcuts.Notifications),
                Entry("widget", Strings.T("ShortcutsShowHideWidget"), KeyboardShortcuts.Widget),
                Entry("close", Strings.T("ShortcutsCloseWindow"), KeyboardShortcuts.Close),
                Entry("minimize", Strings.T("ShortcutsWindowDown"), KeyboardShortcuts.Minimize),
                Entry("maximize", Strings.T("ShortcutsWindowUp"), KeyboardShortcuts.Maximize)
            }),
            new KeyboardShortcutGroup("navigation", Strings.T("ShortcutsGroupNavigation"), new[]
            {
                Entry("firewall", Strings.T("NavFirewall"), KeyboardShortcuts.Firewall),
                Entry("traffic", Strings.T("NavTraffic"), "Ctrl+2", "Ctrl+H"),
                Entry("connections", Strings.T("NavConnections"), "Ctrl+3", "Ctrl+L"),
                Entry("statistics", Strings.T("NavStats"), "Ctrl+4", "Ctrl+I"),
                Entry("settings", Strings.T("NavSettings"), "Ctrl+5", "Ctrl+,")
            }),
            new KeyboardShortcutGroup("global", Strings.T("ShortcutsGroupGlobal"), globalEntries),
            new KeyboardShortcutGroup("rules", Strings.T("ShortcutsGroupRules"), new[]
            {
                Entry("search", Strings.T("ShortcutsFocusSearch"), KeyboardShortcuts.Search),
                Entry("refresh", Strings.T("RefreshRules"), KeyboardShortcuts.Refresh),
                Entry("copy-path", Strings.T("CopyPath"), "Ctrl+C"),
                Entry("copy-exe", Strings.T("CopyExeName"), "Alt+C"),
                Entry("pause", Strings.T("ShortcutsPauseChart"), "Space", "P"),
                Entry("toggle-rule", Strings.T("ShortcutsToggleRule"), "Space"),
                Entry("move", Strings.T("ShortcutsMoveRule"), "↑", "↓"),
                Entry("first-last", Strings.T("ShortcutsFirstLast"), "Home", "End"),
                Entry("switch-grid", Strings.T("ShortcutsSwitchGrid"), "Tab", "Shift+Tab"),
                Entry("search-to-grid", Strings.T("ShortcutsSearchToGrid"), "Enter", "↓", "Tab"),
                Entry("close-search", Strings.T("ShortcutsCloseSearch"), "Esc")
            }),
            new KeyboardShortcutGroup("dialogs", Strings.T("ShortcutsGroupDialogs"), new[]
            {
                Entry("close-layer", Strings.T("ShortcutsCloseLayer"), "Esc"),
                Entry("focus", Strings.T("ShortcutsMoveFocus"), "Tab", "Shift+Tab"),
                Entry("confirm", Strings.T("ShortcutsDefaultAction"), "Enter"),
                Entry("menu-move", Strings.T("ShortcutsMenuNavigate"), "↑", "↓", "←", "→"),
                Entry("menu-activate", Strings.T("ShortcutsMenuActivate"), "Enter", "Space")
            })
        };
    }

    internal static IReadOnlyList<KeyboardShortcutGroup> Filter(
        IReadOnlyList<KeyboardShortcutGroup> groups,
        string? query)
    {
        var needle = Normalize(query);
        if (needle.Length == 0) return groups;

        var filtered = new List<KeyboardShortcutGroup>();
        foreach (var group in groups)
        {
            if (Normalize(group.Label).Contains(needle, StringComparison.Ordinal))
            {
                filtered.Add(group);
                continue;
            }

            var entries = group.Entries.Where(entry =>
                Normalize(entry.Label).Contains(needle, StringComparison.Ordinal)
                || Normalize(entry.EmptyLabel ?? string.Empty).Contains(needle, StringComparison.Ordinal)
                || entry.Chords.Any(chord => Normalize(chord).Contains(needle, StringComparison.Ordinal))).ToArray();
            if (entries.Length > 0)
            {
                filtered.Add(group with { Entries = entries });
            }
        }

        return filtered;
    }

    internal static string Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;
        var decomposed = value.Trim().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        foreach (var rune in decomposed.EnumerateRunes())
        {
            if (Rune.GetUnicodeCategory(rune) == UnicodeCategory.NonSpacingMark) continue;
            builder.Append(rune.ToString().ToLowerInvariant());
        }
        return builder.ToString();
    }

    private static KeyboardShortcutEntry Entry(string id, string label, params string[] chords) =>
        new(id, label, chords);

    private static KeyboardShortcutEntry HotkeyEntry(string id, string label, string? hotkey)
    {
        var trimmed = hotkey?.Trim() ?? string.Empty;
        return trimmed.Length == 0
            ? new KeyboardShortcutEntry(id, label, Array.Empty<string>(), Strings.T("ShortcutsNoHotkey"))
            : new KeyboardShortcutEntry(id, label, new[] { trimmed });
    }
}

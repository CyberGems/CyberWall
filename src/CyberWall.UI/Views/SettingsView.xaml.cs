using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using CyberWall.Common;
using CyberWall.Common.Backups;
using CyberWall.Common.I18n;
using CyberWall.Common.Models;
using CyberWall.Common.Settings;
using CyberWall.UI.Controls;
using CyberWall.UI.Dialogs;
using CyberWall.UI.Localization;
using CyberWall.UI.Popup;
using CyberWall.UI.Services;
using WpfBrush = System.Windows.Media.Brush;
using WpfBrushes = System.Windows.Media.Brushes;
using WpfColor = System.Windows.Media.Color;
using SolidColorBrush = System.Windows.Media.SolidColorBrush;
using UserControl = System.Windows.Controls.UserControl;
using Button = System.Windows.Controls.Button;
using ComboBox = System.Windows.Controls.ComboBox;
using ComboBoxItem = System.Windows.Controls.ComboBoxItem;
using CheckBox = System.Windows.Controls.CheckBox;
using TextBox = System.Windows.Controls.TextBox;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;
using OpenFolderDialog = Microsoft.Win32.OpenFolderDialog;

namespace CyberWall.UI.Views;

public partial class SettingsView : UserControl
{
    private const string DefaultGlobalHotkey = "Alt+Shift+W";
    private const string DefaultWidgetHotkey = "Alt+Shift+F2";

    private readonly AppSettings _s;
    private bool _loading;
    private bool _pauseSubscribed;
    private readonly Dictionary<int, string> _committedHotkeys = new();
    private TextBox? _activeHotkeyBox;
    private bool _suppressSearchChange;
    private bool _searchActive;
    private bool _syncingSections;
    private string _searchQuery = string.Empty;

    /// <summary>Asks the main window to register a shortcut. False means the combination is taken.</summary>
    public event Func<int, string, bool>? HotkeyChangeRequested;

    /// <summary>Asks the host to leave Settings when Escape is pressed with an empty search.</summary>
    public event EventHandler? CloseRequested;

    public bool IsCapturingHotkey => _activeHotkeyBox != null;

    /// <summary>Focuses and selects the settings search field; false while a shortcut recorder owns the keyboard.</summary>
    public bool FocusSearch()
    {
        if (_activeHotkeyBox != null) return false;
        SearchBox.Focus();
        SearchBox.SelectAll();
        return true;
    }

    public SettingsView()
    {
        _s = App.Settings;
        _loading = true;
        InitializeComponent();

        Loaded += (_, _) =>
        {
            if (!_pauseSubscribed)
            {
                FloatingAlertsController.PauseStateChanged += OnPauseStateChanged;
                NetworkSpeedService.Instance.PreferredAdapterChanged += OnPreferredAdapterChanged;
                _pauseSubscribed = true;
            }
            if (_loading)
            {
                LoadCurrentSettings();
            }
            else
            {
                UpdatePauseUiState();
                PopulateNetworkAdapters();
            }
        };

        Unloaded += (_, _) =>
        {
            if (_pauseSubscribed)
            {
                FloatingAlertsController.PauseStateChanged -= OnPauseStateChanged;
                NetworkSpeedService.Instance.PreferredAdapterChanged -= OnPreferredAdapterChanged;
                _pauseSubscribed = false;
            }
        };
    }

    private void OnPauseStateChanged()
    {
        Dispatcher.BeginInvoke(UpdatePauseUiState);
    }

    private void OnPreferredAdapterChanged(string _)
    {
        Dispatcher.BeginInvoke(PopulateNetworkAdapters);
    }

    public void Activate()
    {
        ClearSearch(focusField: false);
        LoadCurrentSettings();
        Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Input, new Action(() =>
        {
            if (IsVisible) FocusSearch();
        }));
    }

    public void Deactivate()
    {
        PromptManager.Instance.DismissPreview();
        _s.Save();
    }

    public void LoadCurrentSettings()
    {
        _loading = true;
        PopulateLanguages();

        switch (_s.Theme)
        {
            case AppTheme.CyberWall:
                CyberWallCard.IsChecked = true;
                break;
            case AppTheme.Gray:
                GrayCard.IsChecked = true;
                break;
            case AppTheme.Light:
                LightCard.IsChecked = true;
                break;
        }

        BuildTintSwatches();
        SelectPositionUi(_s.NotificationPosition);
        PopulateMonitors();
        SoundToggle.IsChecked = _s.PlaySoundOnPrompt;
        ToastAppInfoToggle.IsChecked = _s.ToastAppInfoEnabled;
        ToastInternetToggle.IsChecked = _s.ToastInternetEventsEnabled;
        ToastProtectionToggle.IsChecked = _s.ToastProtectionEventsEnabled;
        ToastAutoBlockToggle.IsChecked = _s.ToastAutoBlockEnabled;
        if (!AppDataPaths.UsesTestProfile && StartupHelper.Reconcile(_s))
        {
            _s.Save();
        }
        StartupToggle.IsChecked = _s.RunAtStartup;
        StartMinimizedToggle.IsChecked = _s.StartMinimized;
        MinimizeToTrayToggle.IsChecked = _s.MinimizeToTrayOnClose;
        UpdateNotificationsToggle.IsChecked = _s.AutoCheckForUpdates;
        ShowRecommendationsToggle.IsChecked = _s.ShowAppRecommendations;
        LoadHotkeyBox(GlobalHotkeyBox, GlobalHotkeyService.MainHotkeyId, _s.GlobalHotkey);
        LoadHotkeyBox(WidgetHotkeyBox, GlobalHotkeyService.WidgetHotkeyId, _s.WidgetHotkey);
        AutoBlockToggle.IsChecked = _s.PopupAutoBlockEnabled;
        PopulateAutoBlockWait();
        UpdateAutoBlockUiState();
        AutoBackupToggle.IsChecked = _s.AutoBackupEnabled;
        PopulateBackupFrequency();
        PopulateBackupRetention();
        BackupFolderBox.Text = BackupService.GetEffectiveDirectory(_s);
        BackupFolderErrorLbl.Visibility = Visibility.Collapsed;
        BackupFeedbackLbl.Visibility = Visibility.Collapsed;
        UpdateTexts();
        UpdatePauseUiState();
        UpdateBackupUiState();
        _loading = false;
    }

    public void NotifyBackupStatusChanged()
    {
        Dispatcher.BeginInvoke(UpdateBackupUiState);
    }

    private void UpdatePauseUiState()
    {
        var desc = FloatingAlertsController.GetPausedBannerDescription(_s);
        bool paused = !string.IsNullOrEmpty(desc);

        ToastPausedBanner.Visibility = paused && !_searchActive ? Visibility.Visible : Visibility.Collapsed;
        if (paused)
        {
            ToastPausedTitleLbl.Text = Strings.T("FloatingAlertsPausedBannerTitle");
            ToastPausedDescLbl.Text = desc;
            ResumeToastBtn.Content = Strings.T("ResumeNow");
        }

        ToastTogglesPanel.IsEnabled = !paused;
        ToastTogglesPanel.Opacity = paused ? 0.5 : 1.0;
    }

    private void ResumeToastBtn_Click(object sender, RoutedEventArgs e)
    {
        FloatingAlertsController.Resume();
    }

    public void RefreshLanguage()
    {
        UpdateTexts();
    }

    private void SelectPositionUi(PopupPosition position)
    {
        var dotInactiveBrush = new SolidColorBrush(WpfColor.FromArgb(64, 128, 128, 128));

        var blocks = new[]
        {
            (PosBlock_TopLeft, PosDot_TopLeft, PopupPosition.TopLeft),
            (PosBlock_TopCenter, PosDot_TopCenter, PopupPosition.TopCenter),
            (PosBlock_TopRight, PosDot_TopRight, PopupPosition.TopRight),
            (PosBlock_Left, PosDot_Left, PopupPosition.Left),
            (PosBlock_Right, PosDot_Right, PopupPosition.Right),
            (PosBlock_BottomLeft, PosDot_BottomLeft, PopupPosition.BottomLeft),
            (PosBlock_BottomCenter, PosDot_BottomCenter, PopupPosition.BottomCenter),
            (PosBlock_BottomRight, PosDot_BottomRight, PopupPosition.BottomRight)
        };

        foreach (var (block, dot, pos) in blocks)
        {
            if (block is null || dot is null) continue;
            if (pos == position)
            {
                block.SetResourceReference(Border.BorderBrushProperty, "AccentBrush");
                block.SetResourceReference(Border.BackgroundProperty, "CardSecondaryBrush");
                dot.SetResourceReference(Border.BackgroundProperty, "AccentBrush");
            }
            else
            {
                block.ClearValue(Border.BorderBrushProperty);
                block.ClearValue(Border.BackgroundProperty);
                dot.Background = dotInactiveBrush;
            }
        }
    }

    private void PositionBlock_Click(object sender, MouseButtonEventArgs e)
    {
        if (sender is not FrameworkElement el || el.Tag is not string tag) return;
        if (!Enum.TryParse<PopupPosition>(tag, out var selected)) return;

        _s.NotificationPosition = selected;
        _s.Save();
        SelectPositionUi(selected);
        TriggerPreviewPopup();
    }

    /// <summary>
    /// Fills the language picker from the registry. The native name is shown so
    /// each option is readable to the person looking for their own language.
    /// </summary>
    private void PopulateLanguages()
    {
        var selected = _s.Language;

        LangBox.Items.Clear();
        foreach (var language in Languages.All)
        {
            LangBox.Items.Add(new ComboBoxItem { Content = language.NativeName, Tag = language });
        }

        for (var i = 0; i < Languages.All.Count; i++)
        {
            if (Languages.All[i].Equals(selected))
            {
                LangBox.SelectedIndex = i;
                break;
            }
        }
    }

    private void PopulateMonitors()
    {
        var wasLoading = _loading;
        _loading = true;
        MonBox.Items.Clear();
        MonBox.Items.Add(new ComboBoxItem { Content = Strings.T("AutomaticMonitor"), Tag = -1 });

        var screens = PopupWindowHelper.GetSortedScreens();
        for (int i = 0; i < screens.Length; i++)
        {
            var scr = screens[i];
            var label = scr.Primary
                ? $"{Strings.T("PrimaryMonitor")} ({scr.Bounds.Width}x{scr.Bounds.Height})"
                : $"{string.Format(Strings.T("MonitorN"), i + 1)} ({scr.Bounds.Width}x{scr.Bounds.Height})";

            MonBox.Items.Add(new ComboBoxItem { Content = label, Tag = i });
        }

        int targetIndex = 0;
        for (int i = 0; i < MonBox.Items.Count; i++)
        {
            if (MonBox.Items[i] is ComboBoxItem cbi && cbi.Tag is int tag && tag == _s.NotificationMonitor)
            {
                targetIndex = i;
                break;
            }
        }
        MonBox.SelectedIndex = targetIndex;
        _loading = wasLoading;
    }

    private void LoadHotkeyBox(TextBox box, int id, string hotkey)
    {
        _committedHotkeys[id] = hotkey;
        box.Text = GlobalHotkeyService.FormatDisplay(hotkey);
        if (id == GlobalHotkeyService.WidgetHotkeyId) WidgetHotkeyErrorLbl.Visibility = Visibility.Collapsed;
        else GlobalHotkeyErrorLbl.Visibility = Visibility.Collapsed;
    }

    private void HotkeyBox_GotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (_loading || sender is not TextBox box) return;

        _activeHotkeyBox = box;
        box.Text = Strings.T("GlobalHotkeyCaptureHint");
        box.SelectAll();
    }

    private void HotkeyBox_LostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (sender is not TextBox box || !ReferenceEquals(box, _activeHotkeyBox)) return;

        _activeHotkeyBox = null;
        box.Text = GlobalHotkeyService.FormatDisplay(_committedHotkeys[HotkeyIdFor(box)]);
    }

    private void HotkeyBox_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (sender is not TextBox box || !ReferenceEquals(box, _activeHotkeyBox)) return;

        e.Handled = true;
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (key == Key.Escape)
        {
            Keyboard.ClearFocus();
            return;
        }

        if (key == Key.None) return;

        if (GlobalHotkeyService.IsReservedKey(key))
        {
            // Alt+Space opens the system menu and Alt+Tab switches windows, so capturing
            // them would fail in confusing ways. Say why nothing was taken.
            RejectCapturedHotkey(box, "GlobalHotkeyUnusable");
            return;
        }

        var modifier = GlobalHotkeyService.GetModifier(key);
        var modifiers = Keyboard.Modifiers | modifier;
        if (modifier != ModifierKeys.None)
        {
            UpdateHotkeyPreview(modifiers);
            return;
        }

        // The main window resolves its own chords before any control sees them,
        // so a global hotkey with the same combination would never fire locally.
        if (modifiers != ModifierKeys.None && KeyboardShortcuts.IsOwnedByMainWindow(key, modifiers))
        {
            RejectCapturedHotkey(box, "GlobalHotkeyWindowOwned");
            return;
        }

        var candidate = GlobalHotkeyService.FormatHotkey(modifiers, key);
        box.Text = candidate;
        if (modifiers == ModifierKeys.None) return;

        TryApplyHotkey(box, candidate);
        Keyboard.ClearFocus();
    }

    /// <summary>
    /// Puts the committed combination back, shows the reason next to the field
    /// and leaves the recorder.
    /// </summary>
    private void RejectCapturedHotkey(TextBox box, string messageKey)
    {
        var id = HotkeyIdFor(box);
        RejectHotkey(box, ErrorLabelFor(id), id, messageKey);
        Keyboard.ClearFocus();
    }

    private void HotkeyBox_PreviewKeyUp(object sender, KeyEventArgs e)
    {
        if (_activeHotkeyBox == null) return;

        var modifier = GlobalHotkeyService.GetModifier(e.Key == Key.System ? e.SystemKey : e.Key);
        if (modifier == ModifierKeys.None) return;

        UpdateHotkeyPreview(Keyboard.Modifiers & ~modifier);
        e.Handled = true;
    }

    private void GlobalHotkeyResetBtn_Click(object sender, RoutedEventArgs e) =>
        ApplyPresetHotkey(GlobalHotkeyBox, DefaultGlobalHotkey);

    private void GlobalHotkeyClearBtn_Click(object sender, RoutedEventArgs e) =>
        ApplyPresetHotkey(GlobalHotkeyBox, "");

    private void WidgetHotkeyResetBtn_Click(object sender, RoutedEventArgs e) =>
        ApplyPresetHotkey(WidgetHotkeyBox, DefaultWidgetHotkey);

    private void WidgetHotkeyClearBtn_Click(object sender, RoutedEventArgs e) =>
        ApplyPresetHotkey(WidgetHotkeyBox, "");

    private void ApplyPresetHotkey(TextBox box, string hotkey)
    {
        if (TryApplyHotkey(box, hotkey))
            box.Text = GlobalHotkeyService.FormatDisplay(hotkey);
    }

    /// <summary>
    /// Sends the captured combination to the main window, which registers it and persists it.
    /// A rejected combination keeps the previous one and shows the reason next to the field:
    /// either the other CyberWall shortcut already owns it, or another application does.
    /// </summary>
    private bool TryApplyHotkey(TextBox box, string hotkey)
    {
        var id = HotkeyIdFor(box);
        var error = ErrorLabelFor(id);
        var otherId = id == GlobalHotkeyService.WidgetHotkeyId
            ? GlobalHotkeyService.MainHotkeyId
            : GlobalHotkeyService.WidgetHotkeyId;

        // Both fields feed one registration table, so the same combination in both is a
        // conflict CyberWall owns. Say so instead of blaming another application.
        if (GlobalHotkeyService.AreEquivalent(hotkey, _committedHotkeys[otherId]))
            return RejectHotkey(box, error, id, "GlobalHotkeyDuplicate");

        if (HotkeyChangeRequested?.Invoke(id, hotkey) == false)
            return RejectHotkey(box, error, id, "GlobalHotkeyUnavailable");

        _committedHotkeys[id] = hotkey;
        if (id == GlobalHotkeyService.WidgetHotkeyId) _s.WidgetHotkey = hotkey;
        else _s.GlobalHotkey = hotkey;

        // Refresh both fields: changing one can clear a conflict shown on the other.
        UpdateHotkeyWarnings();
        return true;
    }

    private bool RejectHotkey(TextBox box, TextBlock error, int id, string messageKey)
    {
        box.Text = GlobalHotkeyService.FormatDisplay(_committedHotkeys[id]);
        error.Text = Strings.T(messageKey);
        error.Visibility = Visibility.Visible;
        return false;
    }

    private TextBlock ErrorLabelFor(int id) =>
        id == GlobalHotkeyService.WidgetHotkeyId ? WidgetHotkeyErrorLbl : GlobalHotkeyErrorLbl;

    /// <summary>
    /// Reports stored state that is not actually live: both fields on the same combination
    /// (the widget one loses, because the main one registers first), or a value that no
    /// longer parses because its key is reserved. Without this, Settings shows a saved
    /// shortcut as if it were registered.
    /// </summary>
    private void UpdateHotkeyWarnings()
    {
        if (!_committedHotkeys.ContainsKey(GlobalHotkeyService.MainHotkeyId) ||
            !_committedHotkeys.ContainsKey(GlobalHotkeyService.WidgetHotkeyId))
        {
            return;
        }

        var main = _committedHotkeys[GlobalHotkeyService.MainHotkeyId];
        var widget = _committedHotkeys[GlobalHotkeyService.WidgetHotkeyId];

        SetHotkeyWarning(GlobalHotkeyErrorLbl, HotkeyWarningFor(main, duplicate: false));
        SetHotkeyWarning(WidgetHotkeyErrorLbl,
            HotkeyWarningFor(widget, GlobalHotkeyService.AreEquivalent(main, widget)));
    }

    private static string? HotkeyWarningFor(string hotkey, bool duplicate)
    {
        if (duplicate) return Strings.T("GlobalHotkeyDuplicate");
        if (string.IsNullOrWhiteSpace(hotkey)) return null;
        return GlobalHotkeyService.TryParseHotkey(hotkey, out _, out _)
            ? null
            : Strings.T("GlobalHotkeyUnusable");
    }

    private static void SetHotkeyWarning(TextBlock label, string? message)
    {
        label.Text = message ?? string.Empty;
        label.Visibility = message == null ? Visibility.Collapsed : Visibility.Visible;
    }

    private int HotkeyIdFor(TextBox box) =>
        ReferenceEquals(box, WidgetHotkeyBox) ? GlobalHotkeyService.WidgetHotkeyId : GlobalHotkeyService.MainHotkeyId;

    private void UpdateHotkeyPreview(ModifierKeys modifiers)
    {
        if (_activeHotkeyBox == null) return;

        _activeHotkeyBox.Text = modifiers == ModifierKeys.None
            ? Strings.T("GlobalHotkeyCaptureHint")
            : GlobalHotkeyService.FormatHotkey(modifiers, Key.None) + " + ...";
    }

    private void UpdateStartupTogglesState()
    {
        var startupOn = StartupToggle.IsChecked == true;
        StartMinimizedRow.IsEnabled = startupOn;
        StartMinimizedRow.Opacity = startupOn ? 1.0 : 0.45;
    }

    private void UpdateTexts()
    {
        TitleLbl.Text = Strings.T("NavSettings");
        SubtitleLbl.Text = Strings.T("SettingsSubtitle");
        SecGeneralLbl.Text = Strings.T("SecGeneralAppearance");
        System.Windows.Automation.AutomationProperties.SetName(GeneralSection, Strings.T("SecGeneralAppearance"));
        System.Windows.Automation.AutomationProperties.SetName(LocationSection, Strings.T("SecLocationAlerts"));
        System.Windows.Automation.AutomationProperties.SetName(SystemSection, Strings.T("SystemHeader"));
        System.Windows.Automation.AutomationProperties.SetName(RulesSection, Strings.T("SecRules"));
        System.Windows.Automation.AutomationProperties.SetName(BackupsSection, Strings.T("SecBackups"));
        System.Windows.Automation.AutomationProperties.SetName(RestoreDefaultsSection, Strings.T("SecRestoreDefaults"));
        LangLbl.Text = Strings.T("OnboardingLanguageLabel");
        LangDescLbl.Text = Strings.T("LanguageDesc");
        ThemeLbl.Text = Strings.T("AppThemeLabel");
        ThemeSubLbl.Text = Strings.T("AppThemeDesc");
        TintLbl.Text = Strings.T("AccentTintLabel");
        TintSubLbl.Text = Strings.T("AccentTintDesc");

        CyberWallCard.RefreshCaption("CyberWall");
        GrayCard.RefreshCaption(Strings.T("ThemeGray"));
        LightCard.RefreshCaption(Strings.T("ThemeLight"));

        foreach (var swatch in TintSwatchHost.Children.OfType<TintSwatchControl>())
        {
            swatch.RefreshLocalization();
        }

        WelcomeGuideTitleLbl.Text = Strings.T("ShowWelcomeGuideTitle");
        WelcomeGuideDescLbl.Text = Strings.T("ShowWelcomeGuideDesc");
        WelcomeGuideBtn.Content = Strings.T("ShowWelcomeGuide");
        SecLocationLbl.Text = Strings.T("SecLocationAlerts");
        LocationSharedHdrLbl.Text = Strings.T("SettingsLocationSharedHdr");
        PermPromptsHdrLbl.Text = Strings.T("SettingsPermissionPromptsHdr");
        PermPromptsNoteLbl.Text = Strings.T("SettingsPermissionPromptsNote");
        PosTitleLbl.Text = Strings.T("NotificationPosition");
        PosDescLbl.Text = Strings.T("PosDesc");
        MonTitleLbl.Text = Strings.T("NotificationMonitor");
        MonDescLbl.Text = Strings.T("MonDesc");
        SoundTitleLbl.Text = Strings.T("PromptSoundToggle");
        SoundDescLbl.Text = Strings.T("PromptSoundDesc");
        BrowseSoundBtn.Content = Strings.T("BrowseSound");
        ResetSoundBtn.Content = Strings.T("ResetSound");
        PreviewSoundBtn.ToolTip = Strings.T("PreviewSound");
        TestTitleLbl.Text = Strings.T("TestNotification");
        TestDescLbl.Text = Strings.T("TestNotifDesc");
        ToastHdrLbl.Text = Strings.T("ToastNotificationsHdr");
        ToastNoteLbl.Text = Strings.T("ToastNotificationsNote");
        ToastAppInfoTitleLbl.Text = Strings.T("ToastAppInfoTitle");
        ToastAppInfoDescLbl.Text = Strings.T("ToastAppInfoDesc");
        ToastInternetTitleLbl.Text = Strings.T("ToastInternetTitle");
        ToastInternetDescLbl.Text = Strings.T("ToastInternetDesc");
        ToastProtectionTitleLbl.Text = Strings.T("ToastProtectionTitle");
        ToastProtectionDescLbl.Text = Strings.T("ToastProtectionDesc");
        ToastAutoBlockTitleLbl.Text = Strings.T("ToastAutoBlockTitle");
        ToastAutoBlockDescLbl.Text = Strings.T("ToastAutoBlockDesc");
        NetworkAdapterTitleLbl.Text = Strings.T("NetworkAdapter");
        NetworkAdapterDescLbl.Text = Strings.T("NetworkAdapterDesc");
        SecSystemLbl.Text = Strings.T("SystemHeader");
        StartupTitleLbl.Text = Strings.T("RunAtStartup");
        StartupDescLbl.Text = Strings.T("RunAtStartupDesc");
        StartMinimizedTitleLbl.Text = Strings.T("StartMinimized");
        StartMinimizedDescLbl.Text = Strings.T("StartMinimizedDesc");
        MinimizeToTrayTitleLbl.Text = Strings.T("MinimizeToTrayOnClose");
        MinimizeToTrayDescLbl.Text = Strings.T("MinimizeToTrayOnCloseDesc");
        UpdateNotificationsTitleLbl.Text = Strings.T("AutoUpdateTitle");
        UpdateNotificationsDescLbl.Text = Strings.T("AutoUpdateDesc");
        ShowRecommendationsTitleLbl.Text = Strings.T("ShowAppRecommendations");
        ShowRecommendationsDescLbl.Text = Strings.T("ShowAppRecommendationsDesc");
        GlobalHotkeyTitleLbl.Text = Strings.T("GlobalHotkeyTitle");
        GlobalHotkeyDescLbl.Text = Strings.T("GlobalHotkeyDesc");
        GlobalHotkeyResetBtn.Content = Strings.T("GlobalHotkeyReset");
        GlobalHotkeyClearBtn.Content = Strings.T("GlobalHotkeyClear");
        GlobalHotkeyResetBtn.ToolTip = Strings.T("GlobalHotkeyReset");
        GlobalHotkeyClearBtn.ToolTip = Strings.T("GlobalHotkeyClear");
        GlobalHotkeyBox.ToolTip = Strings.T("GlobalHotkeyCaptureHint");
        System.Windows.Automation.AutomationProperties.SetName(GlobalHotkeyBox, Strings.T("GlobalHotkeyTitle"));
        WidgetHotkeyTitleLbl.Text = Strings.T("WidgetHotkeyTitle");
        WidgetHotkeyDescLbl.Text = Strings.T("WidgetHotkeyDesc");
        WidgetHotkeyResetBtn.Content = Strings.T("GlobalHotkeyReset");
        WidgetHotkeyClearBtn.Content = Strings.T("GlobalHotkeyClear");
        WidgetHotkeyResetBtn.ToolTip = Strings.T("GlobalHotkeyReset");
        WidgetHotkeyClearBtn.ToolTip = Strings.T("GlobalHotkeyClear");
        WidgetHotkeyBox.ToolTip = Strings.T("GlobalHotkeyCaptureHint");
        System.Windows.Automation.AutomationProperties.SetName(WidgetHotkeyBox, Strings.T("WidgetHotkeyTitle"));
        UpdateHotkeyWarnings();
        AutoBlockTitleLbl.Text = Strings.T("PopupAutoBlock");
        AutoBlockDescLbl.Text = Strings.T("PopupAutoBlockDesc");
        AutoBlockWaitLbl.Text = Strings.T("PopupAutoBlockWait");
        ClearAllTitleLbl.Text = Strings.T("ClearAllRules");
        ClearAllDescLbl.Text = Strings.T("ClearAllRulesDesc");
        ClearAllBtn.Content = Strings.T("ClearAllRulesShort");
        PreviewBtn.Content = Strings.T("PreviewPopup");

        SecBackupsLbl.Text = Strings.T("SecBackups");
        AutoBackupTitleLbl.Text = Strings.T("AutoBackupEnabled");
        AutoBackupDescLbl.Text = Strings.T("AutoBackupEnabledDesc");
        BackupFreqLbl.Text = Strings.T("AutoBackupFreq");
        BackupFreqDescLbl.Text = Strings.T("AutoBackupFreqDesc");
        BackupRetentionLbl.Text = Strings.T("BackupRetentionCount");
        BackupRetentionDescLbl.Text = Strings.T("BackupRetentionCountDesc");
        BackupFolderTitleLbl.Text = Strings.T("BackupFolder");
        BackupFolderDescLbl.Text = Strings.T("BackupFolderDesc");
        BackupFolderBrowseBtn.Content = Strings.T("BackupFolderBrowse");
        BackupFolderOpenBtn.Content = Strings.T("BackupFolderOpen");
        BackupFolderResetBtn.Content = Strings.T("BackupFolderReset");
        BackupNowBtn.Content = Strings.T("BackupNowBtn");
        BackupRestoreBtn.Content = Strings.T("BackupRestoreBtn");

        FooterVerText.Text = $"CyberWall {UpdateService.GetCurrentVersionLabel()}";

        UpdateSoundUiState();
        UpdateStartupTogglesState();
        PopulateMonitors();
        PopulateAutoBlockWait();
        PopulateNetworkAdapters();
        PopulateBackupFrequency();
        PopulateBackupRetention();
        UpdatePauseUiState();
        UpdateBackupUiState();
        ApplySearch();
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_suppressSearchChange) return;
        _searchQuery = SearchBox.Text ?? string.Empty;
        UpdateSearchChrome();
        ApplySearch();
    }

    private void SearchClearBtn_Click(object sender, RoutedEventArgs e) => ClearSearch(focusField: true);

    private void ClearSearch(bool focusField = true)
    {
        _suppressSearchChange = true;
        SearchBox.Text = string.Empty;
        _suppressSearchChange = false;
        _searchQuery = string.Empty;
        UpdateSearchChrome();
        ApplySearch();
        if (focusField)
        {
            SearchBox.Focus();
            SearchBox.SelectAll();
        }
    }

    private void UpdateSearchChrome()
    {
        var hasText = !string.IsNullOrEmpty(SearchBox.Text);
        SearchPlaceholderLbl.Visibility = hasText ? Visibility.Collapsed : Visibility.Visible;
        SearchClearBtn.Visibility = hasText ? Visibility.Visible : Visibility.Collapsed;
    }

    private void SettingsView_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape) return;
        if (TryHandleEscapeKey()) e.Handled = true;
    }

    internal bool TryHandleEscapeKey()
    {
        if (_activeHotkeyBox != null || GlobalHotkeyBox.IsKeyboardFocusWithin || WidgetHotkeyBox.IsKeyboardFocusWithin) return false;
        if (BackupFolderBox.IsKeyboardFocusWithin) return false;
        if (AnyOptionDropDownOpen()) return false;
        if (SearchBox.ContextMenu is { IsOpen: true }) return false;

        if (!string.IsNullOrWhiteSpace(_searchQuery))
        {
            ClearSearch(focusField: true);
            return true;
        }

        CloseRequested?.Invoke(this, EventArgs.Empty);
        return true;
    }

    private bool AnyOptionDropDownOpen() =>
        LangBox.IsDropDownOpen ||
        MonBox.IsDropDownOpen ||
        NetworkAdapterBox.IsDropDownOpen ||
        AutoBlockWaitBox.IsDropDownOpen ||
        BackupFreqBox.IsDropDownOpen ||
        BackupRetentionBox.IsDropDownOpen;

    private IEnumerable<string> ExtraSearchTexts(SettingsSearchEntry entry) => entry.Id switch
    {
        "general.language" => ComboOptionTexts(LangBox),
        "location.monitor" => ComboOptionTexts(MonBox),
        "location.networkAdapter" => ComboOptionTexts(NetworkAdapterBox),
        "system.autoBlockWait" => ComboOptionTexts(AutoBlockWaitBox),
        "backups.frequency" => ComboOptionTexts(BackupFreqBox),
        "backups.retention" => ComboOptionTexts(BackupRetentionBox),
        _ => Array.Empty<string>()
    };

    private static IEnumerable<string> ComboOptionTexts(ComboBox box)
    {
        foreach (var item in box.Items)
        {
            if (item is ComboBoxItem { Content: string text } && !string.IsNullOrWhiteSpace(text))
                yield return text;
        }
    }

    private void ApplySearch()
    {
        var active = SettingsSearch.Tokenize(_searchQuery).Count > 0;
        _searchActive = active;
        var matched = SettingsSearch.Filter(_searchQuery, key => Strings.T(key), ExtraSearchTexts)
            .Select(entry => entry.Id)
            .ToHashSet(StringComparer.Ordinal);

        bool M(string id) => matched.Contains(id);
        Visibility V(string id) => M(id) ? Visibility.Visible : Visibility.Collapsed;
        static Visibility Show(bool visible) => visible ? Visibility.Visible : Visibility.Collapsed;

        // General & Appearance
        LangRow.Visibility = V("general.language");
        ThemeSection.Visibility = V("general.theme");
        TintSection.Visibility = V("general.tint");
        WelcomeGuideRow.Visibility = V("general.welcomeGuide");
        bool lang = M("general.language");
        bool theme = M("general.theme");
        bool tint = M("general.tint");
        bool welcome = M("general.welcomeGuide");
        bool generalAny = lang || theme || tint || welcome;
        AppearanceCard.Visibility = Show(theme || tint);
        AppearanceSep.Visibility = Show(theme && tint);
        GeneralCard.Visibility = Show(generalAny);
        GeneralSection.Visibility = Show(generalAny);
        SecGeneralLbl.Visibility = Show(generalAny);
        LangSep.Visibility = Show(lang && (theme || tint || welcome));
        ThemeSep.Visibility = Show(welcome && (theme || tint));

        // Location & Alerts
        PositionRow.Visibility = V("location.position");
        MonitorRow.Visibility = V("location.monitor");
        TestRow.Visibility = V("location.testNotification");
        SoundRow.Visibility = V("location.promptSound");
        CustomSoundRow.Visibility = V("location.customSound");
        ToastAppInfoRow.Visibility = V("toast.appInfo");
        ToastInternetRow.Visibility = V("toast.internet");
        ToastProtectionRow.Visibility = V("toast.protection");
        ToastAutoBlockRow.Visibility = V("toast.autoBlock");
        NetworkAdapterRow.Visibility = V("location.networkAdapter");
        bool position = M("location.position");
        bool monitor = M("location.monitor");
        bool test = M("location.testNotification");
        bool sound = M("location.promptSound");
        bool customSound = M("location.customSound");
        bool toastApp = M("toast.appInfo");
        bool toastInternet = M("toast.internet");
        bool toastProtection = M("toast.protection");
        bool toastAutoBlock = M("toast.autoBlock");
        bool adapter = M("location.networkAdapter");
        bool sharedLocation = position || monitor || test;
        bool prompts = sound || customSound;
        bool toasts = toastApp || toastInternet || toastProtection || toastAutoBlock;
        bool locationAny = sharedLocation || prompts || toasts || adapter;
        LocationSharedHdrLbl.Visibility = Show(sharedLocation);
        PermPromptsHdrLbl.Visibility = Show(prompts);
        PermPromptsNoteLbl.Visibility = Show(prompts);
        ToastHdrLbl.Visibility = Show(toasts);
        ToastNoteLbl.Visibility = Show(toasts);
        ToastTogglesPanel.Visibility = Show(toasts);
        LocationSep1.Visibility = Show(position && monitor);
        LocationSep2.Visibility = Show(monitor && test);
        LocationSep3.Visibility = Show(sharedLocation && prompts);
        LocationSep4.Visibility = Show(toasts && (sharedLocation || prompts));
        LocationSep5.Visibility = Show(adapter && (sharedLocation || prompts || toasts));
        LocationCard.Visibility = Show(locationAny);
        LocationSection.Visibility = Show(locationAny);
        SecLocationLbl.Visibility = Show(locationAny);
        SecLocationDescLbl.Visibility = SecLocationLbl.Visibility;

        // System & Behavior
        StartupRow.Visibility = V("system.runAtStartup");
        StartMinimizedRow.Visibility = V("system.startMinimized");
        MinimizeToTrayRow.Visibility = V("system.minimizeToTray");
        UpdateNotificationsRow.Visibility = V("system.updateNotifications");
        ShowRecommendationsRow.Visibility = V("system.recommendations");
        AutoBlockRow.Visibility = V("system.autoBlock");
        AutoBlockWaitRow.Visibility = V("system.autoBlockWait");
        GlobalHotkeyBlock.Visibility = V("system.globalHotkey");
        WidgetHotkeyBlock.Visibility = V("system.widgetHotkey");
        bool runAtStartup = M("system.runAtStartup");
        bool startMinimized = M("system.startMinimized");
        bool minimizeToTray = M("system.minimizeToTray");
        bool updateNotifications = M("system.updateNotifications");
        bool recommendations = M("system.recommendations");
        bool autoBlock = M("system.autoBlock");
        bool autoBlockWait = M("system.autoBlockWait");
        bool globalHotkey = M("system.globalHotkey");
        bool widgetHotkey = M("system.widgetHotkey");
        bool startupBlock = runAtStartup || startMinimized || minimizeToTray;
        bool updatesBlock = updateNotifications || recommendations;
        bool promptsBlock = autoBlock || autoBlockWait;
        bool shortcutsBlock = globalHotkey || widgetHotkey;
        SysGroupStartupLbl.Visibility = Show(startupBlock);
        SysGroupUpdatesLbl.Visibility = Show(updatesBlock);
        SysGroupPromptsLbl.Visibility = Show(promptsBlock);
        SysGroupShortcutsLbl.Visibility = Show(shortcutsBlock);
        SysSep1.Visibility = Show(minimizeToTray && (runAtStartup || startMinimized));
        SysSep2.Visibility = Show(updatesBlock && startupBlock);
        SysSep3.Visibility = Show(updateNotifications && recommendations);
        SysSep4.Visibility = Show(promptsBlock && (startupBlock || updatesBlock));
        SysSep5.Visibility = Show(shortcutsBlock && (startupBlock || updatesBlock || promptsBlock));
        SysSep6.Visibility = Show(globalHotkey && widgetHotkey);
        bool systemAny = startupBlock || updatesBlock || promptsBlock || shortcutsBlock;
        SystemCard.Visibility = Show(systemAny);
        SystemSection.Visibility = Show(systemAny);
        SecSystemLbl.Visibility = Show(systemAny);
        SecSystemDescLbl.Visibility = SecSystemLbl.Visibility;

        // Firewall rules
        bool clearRules = M("rules.clearAll");
        ClearAllRow.Visibility = Show(clearRules);
        RulesCard.Visibility = Show(clearRules);
        RulesSection.Visibility = Show(clearRules);
        SecRulesLbl.Visibility = Show(clearRules);
        SecRulesDescLbl.Visibility = SecRulesLbl.Visibility;

        // Backups
        AutoBackupRow.Visibility = V("backups.autoBackup");
        BackupFreqRow.Visibility = V("backups.frequency");
        BackupRetentionRow.Visibility = V("backups.retention");
        BackupFolderSection.Visibility = V("backups.folder");
        BackupActionsRow.Visibility = V("backups.actions");
        bool autoBackup = M("backups.autoBackup");
        bool backupFrequency = M("backups.frequency");
        bool backupRetention = M("backups.retention");
        bool backupFolder = M("backups.folder");
        bool backupActions = M("backups.actions");
        bool backupOptions = backupFrequency || backupRetention;
        AutoBackupOptionsPanel.Visibility = Show(backupOptions);
        BackupsSep1.Visibility = Show(backupFolder && (autoBackup || backupOptions));
        BackupsSep2.Visibility = Show(backupActions && (autoBackup || backupOptions || backupFolder));
        bool backupsAny = autoBackup || backupOptions || backupFolder || backupActions;
        BackupsCard.Visibility = Show(backupsAny);
        BackupsSection.Visibility = Show(backupsAny);
        SecBackupsLbl.Visibility = Show(backupsAny);
        SecBackupsDescLbl.Visibility = SecBackupsLbl.Visibility;

        // Restore defaults
        bool restoreDefaults = M("restore.defaults");
        RestoreDefaultsRow.Visibility = Show(restoreDefaults);
        RestoreDefaultsCard.Visibility = Show(restoreDefaults);
        RestoreDefaultsSection.Visibility = Show(restoreDefaults);
        SecRestoreDefaultsLbl.Visibility = Show(restoreDefaults);
        SecRestoreDefaultsDescLbl.Visibility = SecRestoreDefaultsLbl.Visibility;

        FooterCard.Visibility = Show(!active);
        SearchEmptyPanel.Visibility = Show(active && matched.Count == 0);

        // Search always reveals matching sections; clearing it restores the user's layout.
        _syncingSections = true;
        GeneralSection.IsExpanded = active || _s.SettingsGeneralExpanded;
        LocationSection.IsExpanded = active || _s.SettingsLocationExpanded;
        SystemSection.IsExpanded = active || _s.SettingsSystemExpanded;
        RulesSection.IsExpanded = active || _s.SettingsRulesExpanded;
        BackupsSection.IsExpanded = active || _s.SettingsBackupsExpanded;
        RestoreDefaultsSection.IsExpanded = active || _s.SettingsRestoreDefaultsExpanded;
        _syncingSections = false;
        if (active)
        {
            ToastPausedBanner.Visibility = Visibility.Collapsed;
            var count = matched.Count;
            SearchStatusLbl.Text = Strings.T(count == 1 ? "SettingsSearchResultOne" : "SettingsSearchResultMany", count);
            SearchStatusLbl.Visibility = Visibility.Visible;
        }
        else
        {
            UpdatePauseUiState();
            SearchStatusLbl.Text = string.Empty;
            SearchStatusLbl.Visibility = Visibility.Collapsed;
        }
    }

    private void Section_ExpandedChanged(object sender, RoutedEventArgs e)
    {
        if (_loading || _syncingSections) return;
        if (_searchActive)
        {
            // Results stay visible while a search is active; the saved layout returns on clear.
            _syncingSections = true;
            GeneralSection.IsExpanded = true;
            LocationSection.IsExpanded = true;
            SystemSection.IsExpanded = true;
            RulesSection.IsExpanded = true;
            BackupsSection.IsExpanded = true;
            RestoreDefaultsSection.IsExpanded = true;
            _syncingSections = false;
            return;
        }

        _s.SettingsGeneralExpanded = GeneralSection.IsExpanded;
        _s.SettingsLocationExpanded = LocationSection.IsExpanded;
        _s.SettingsSystemExpanded = SystemSection.IsExpanded;
        _s.SettingsRulesExpanded = RulesSection.IsExpanded;
        _s.SettingsBackupsExpanded = BackupsSection.IsExpanded;
        _s.SettingsRestoreDefaultsExpanded = RestoreDefaultsSection.IsExpanded;
        _s.Save();
    }

    private void UpdateSoundUiState()
    {
        var soundOn = _s.PlaySoundOnPrompt;
        SoundToggle.IsChecked = soundOn;
        CustomSoundRow.IsEnabled = soundOn;
        CustomSoundRow.Opacity = soundOn ? 1.0 : 0.45;
        if (string.IsNullOrWhiteSpace(_s.CustomSoundPath))
        {
            SoundPathDisplay.Text = Strings.T("DefaultSound");
            ResetSoundBtn.Visibility = Visibility.Collapsed;
        }
        else
        {
            SoundPathDisplay.Text = Path.GetFileName(_s.CustomSoundPath);
            ResetSoundBtn.Visibility = Visibility.Visible;
        }
    }

    private void SoundToggle_Click(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _s.PlaySoundOnPrompt = SoundToggle.IsChecked == true;
        _s.Save();
        UpdateSoundUiState();
    }

    private void ToastToggle_Click(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _s.ToastAppInfoEnabled = ToastAppInfoToggle.IsChecked == true;
        _s.ToastInternetEventsEnabled = ToastInternetToggle.IsChecked == true;
        _s.ToastProtectionEventsEnabled = ToastProtectionToggle.IsChecked == true;
        _s.ToastAutoBlockEnabled = ToastAutoBlockToggle.IsChecked == true;
        _s.Save();
    }

    private void BrowseSound_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new Microsoft.Win32.OpenFileDialog
        {
            Title = Strings.T("CustomSound"),
            Filter = Strings.T("SoundFilter"),
            CheckFileExists = true
        };
        var parentWindow = Window.GetWindow(this);
        if (dlg.ShowDialog(parentWindow) == true)
        {
            _s.CustomSoundPath = dlg.FileName;
            _s.Save();
            UpdateSoundUiState();
            PromptSoundService.PreviewSound(_s.CustomSoundPath);
        }
    }

    private void ResetSound_Click(object sender, RoutedEventArgs e)
    {
        _s.CustomSoundPath = null;
        _s.Save();
        UpdateSoundUiState();
        PromptSoundService.PreviewSound(null);
    }

    private void PreviewSound_Click(object sender, RoutedEventArgs e)
    {
        PromptSoundService.PreviewSound(_s.CustomSoundPath);
    }

    private void ClearAllRules_Click(object sender, RoutedEventArgs e)
    {
        var parentWindow = Window.GetWindow(this);
        var dlg = new ConfirmDialog(Strings.T("ClearAllRules"), Strings.T("ClearAllRulesConfirm"),
            iconType: ConfirmIconType.Trash) { Owner = parentWindow };
        if (ModalBackdrop.ShowModal(dlg, dlg.TriggerAttention, suppressBeep: false) == true)
        {
            if (parentWindow is MainWindow mw)
            {
                mw.ClearAllRulesFromSettings();
            }
        }
    }

    private void RestoreDefaultsBtn_Click(object sender, RoutedEventArgs e)
    {
        var parentWindow = Window.GetWindow(this);
        var dlg = new ConfirmDialog(Strings.T("RestoreDefaultsTitle"), Strings.T("RestoreDefaultsConfirm"),
            iconType: ConfirmIconType.Warning) { Owner = parentWindow };
        if (ModalBackdrop.ShowModal(dlg, dlg.TriggerAttention, suppressBeep: false) != true) return;

        if (parentWindow is MainWindow mw)
        {
            mw.RestoreDefaultSettingsFromSettings();
        }
    }

    private void StartupToggle_Click(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        var enabled = StartupToggle.IsChecked == true;
        StartupHelper.SetStartupEnabled(enabled, _s.StartMinimized);
        var actual = AppDataPaths.UsesTestProfile ? enabled : StartupHelper.IsStartupEnabled();
        _s.RunAtStartup = actual;
        _s.Save();
        if (StartupToggle.IsChecked != actual)
        {
            _loading = true;
            try { StartupToggle.IsChecked = actual; }
            finally { _loading = false; }
        }
        UpdateStartupTogglesState();
    }

    private void StartMinimizedToggle_Click(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _s.StartMinimized = StartMinimizedToggle.IsChecked == true;
        _s.Save();
        if (StartupToggle.IsChecked == true)
        {
            StartupHelper.SetStartupEnabled(true, _s.StartMinimized);
        }
    }

    private void MinimizeToTrayToggle_Click(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _s.MinimizeToTrayOnClose = MinimizeToTrayToggle.IsChecked == true;
        _s.Save();
        if (Window.GetWindow(this) is MainWindow mw)
        {
            mw.UpdateCloseButtonTooltip();
        }
    }

    private void UpdateNotificationsToggle_Click(object sender, RoutedEventArgs e)
    {
        _s.AutoCheckForUpdates = UpdateNotificationsToggle.IsChecked == true;
        _s.Save();
    }

    private void ShowRecommendationsToggle_Click(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _s.ShowAppRecommendations = ShowRecommendationsToggle.IsChecked == true;
        _s.Save();
    }

    private static readonly (int Seconds, string Key)[] AutoBlockWaitOptions =
    {
        (30, "PopupAutoBlock30s"),
        (60, "PopupAutoBlock1m"),
        (120, "PopupAutoBlock2m"),
        (300, "PopupAutoBlock5m"),
        (600, "PopupAutoBlock10m"),
        (900, "PopupAutoBlock15m"),
        (1800, "PopupAutoBlock30m")
    };

    private void PopulateAutoBlockWait()
    {
        var wasLoading = _loading;
        _loading = true;
        AutoBlockWaitBox.Items.Clear();
        foreach (var (secs, key) in AutoBlockWaitOptions)
            AutoBlockWaitBox.Items.Add(new ComboBoxItem { Content = Strings.T(key), Tag = secs });

        var want = _s.PopupAutoBlockSeconds;
        int best = 3;
        int bestDiff = int.MaxValue;
        for (int i = 0; i < AutoBlockWaitBox.Items.Count; i++)
        {
            if (AutoBlockWaitBox.Items[i] is not ComboBoxItem { Tag: int secs }) continue;
            var d = Math.Abs(secs - want);
            if (d >= bestDiff) continue;
            bestDiff = d;
            best = i;
        }
        AutoBlockWaitBox.SelectedIndex = best;
        _loading = wasLoading;
    }

    private void UpdateAutoBlockUiState()
    {
        // The timeout always applies: it either blocks (auto-block on) or hides the
        // prompt so it can be asked again (auto-block off).
        AutoBlockWaitRow.IsEnabled = true;
        AutoBlockWaitRow.Opacity = 1;

        ToastAutoBlockRow.IsEnabled = _s.PopupAutoBlockEnabled;
        ToastAutoBlockRow.Opacity = _s.PopupAutoBlockEnabled ? 1 : 0.45;
    }

    private void AutoBlockToggle_Click(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _s.PopupAutoBlockEnabled = AutoBlockToggle.IsChecked == true;
        _s.Save();
        UpdateAutoBlockUiState();
    }

    private void AutoBlockWaitBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading) return;
        if (AutoBlockWaitBox.SelectedItem is ComboBoxItem { Tag: int secs })
        {
            _s.PopupAutoBlockSeconds = secs;
            _s.Save();
        }
    }

    private void TriggerPreviewPopup()
    {
        PromptManager.Instance.ShowPreview(_s.NotificationPosition, _s.NotificationMonitor);
    }

    private void PreviewBtn_Click(object sender, RoutedEventArgs e)
    {
        TriggerPreviewPopup();
    }

    private void Lang_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_loading) return;
        if (LangBox.SelectedItem is not ComboBoxItem { Tag: Lang language }) return;
        _s.Language = language;
        Strings.Current = language;
        Loc.Instance.Refresh();
        _s.Save();
        UpdateTexts();
        if (Window.GetWindow(this) is MainWindow mw)
        {
            mw.RefreshLanguage();
        }
    }

    private void ThemeCard_Checked(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        if (sender is ThemeCard card)
        {
            _s.Theme = card.ThemeMode;
            ThemeManager.Apply(_s.Theme, _s.AccentTint);
            _s.Save();
            SelectPositionUi(_s.NotificationPosition);
        }
    }

    private bool _tintSwatchesBuilt;

    /// <summary>
    /// Builds one radio swatch per tint. GroupName keeps them exclusive and the
    /// Checked handler saves the pick, the same pattern the theme cards use.
    /// </summary>
    private void BuildTintSwatches()
    {
        if (_tintSwatchesBuilt) return;
        _tintSwatchesBuilt = true;

        foreach (var tint in AccentTints.All)
        {
            var swatch = new TintSwatchControl
            {
                Tag = tint.Id,
                GroupName = "AccentTintGroup",
                IsChecked = string.Equals(tint.Id, _s.AccentTint, StringComparison.OrdinalIgnoreCase),
                Margin = new Thickness(0, 0, 10, 0),
            };
            swatch.SetResourceReference(FocusVisualStyleProperty, "SuiteFocusVisual");
            swatch.RefreshLocalization();
            swatch.Checked += TintSwatch_Checked;
            TintSwatchHost.Children.Add(swatch);
        }
    }

    private void TintSwatch_Checked(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        if (sender is not TintSwatchControl { Tag: string id }) return;
        if (string.Equals(id, _s.AccentTint, StringComparison.OrdinalIgnoreCase)) return;

        _s.AccentTint = id;
        ThemeManager.Apply(_s.Theme, id);
        _s.Save();
    }

    private void MonBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading) return;
        if (MonBox.SelectedItem is ComboBoxItem cbi && cbi.Tag is int mon)
        {
            _s.NotificationMonitor = mon;
            _s.Save();
            TriggerPreviewPopup();
        }
    }

    private void PopulateNetworkAdapters()
    {
        var wasLoading = _loading;
        _loading = true;
        try
        {
            NetworkAdapterBox.Items.Clear();
            NetworkAdapterBox.Items.Add(new ComboBoxItem
            {
                Content = Strings.T("NetworkAdapterAuto"),
                Tag = (Id: string.Empty, Name: string.Empty)
            });

            var adapters = NetworkSpeedService.Instance.GetSelectableAdapters();
            var savedId = _s.PreferredNetworkAdapterId ?? string.Empty;
            int selectedIndex = 0;
            bool foundSaved = false;

            foreach (var adapter in adapters)
            {
                var label = adapter.IsUp
                    ? adapter.DisplayName
                    : Strings.T("NetworkAdapterDisconnected", adapter.DisplayName);
                int idx = NetworkAdapterBox.Items.Add(new ComboBoxItem
                {
                    Content = label,
                    Tag = (Id: adapter.Id, Name: adapter.DisplayName)
                });
                if (!string.IsNullOrEmpty(savedId) &&
                    string.Equals(adapter.Id, savedId, StringComparison.OrdinalIgnoreCase))
                {
                    selectedIndex = idx;
                    foundSaved = true;
                }
            }

            if (!string.IsNullOrEmpty(savedId) && !foundSaved)
            {
                var fallbackName = string.IsNullOrWhiteSpace(_s.PreferredNetworkAdapterName)
                    ? savedId
                    : _s.PreferredNetworkAdapterName;
                selectedIndex = NetworkAdapterBox.Items.Add(new ComboBoxItem
                {
                    Content = Strings.T("NetworkAdapterDisconnected", fallbackName),
                    Tag = (Id: savedId, Name: fallbackName)
                });
            }

            NetworkAdapterBox.SelectedIndex = selectedIndex;
        }
        finally
        {
            _loading = wasLoading;
        }
    }

    private void NetworkAdapterBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading) return;
        if (NetworkAdapterBox.SelectedItem is ComboBoxItem { Tag: ValueTuple<string, string> selection })
        {
            _s.PreferredNetworkAdapterId = selection.Item1;
            _s.PreferredNetworkAdapterName = selection.Item2;
            _s.Save();
            NetworkSpeedService.Instance.SetPreferredAdapter(selection.Item1, selection.Item2);
        }
    }

    private void PopulateBackupFrequency()
    {
        var wasLoading = _loading;
        _loading = true;
        BackupFreqBox.Items.Clear();
        BackupFreqBox.Items.Add(new ComboBoxItem { Content = Strings.T("BackupFreqDaily"), Tag = BackupFrequency.Daily });
        BackupFreqBox.Items.Add(new ComboBoxItem { Content = Strings.T("BackupFreqWeekly"), Tag = BackupFrequency.Weekly });
        BackupFreqBox.Items.Add(new ComboBoxItem { Content = Strings.T("BackupFreqOnChange"), Tag = BackupFrequency.OnChange });

        BackupFreqBox.SelectedIndex = _s.AutoBackupFrequency switch
        {
            BackupFrequency.Weekly => 1,
            BackupFrequency.OnChange => 2,
            _ => 0
        };
        _loading = wasLoading;
    }

    private void PopulateBackupRetention()
    {
        var wasLoading = _loading;
        _loading = true;
        BackupRetentionBox.Items.Clear();

        int current = Math.Clamp(_s.BackupRetentionCount, AppSettings.MinBackupRetention, AppSettings.MaxBackupRetention);
        int selectedIdx = 0;

        for (int i = AppSettings.MinBackupRetention; i <= AppSettings.MaxBackupRetention; i++)
        {
            string label = i == 1
                ? Strings.T("BackupRetentionCopyOne")
                : i == AppSettings.DefaultBackupRetention
                    ? string.Format(Strings.T("BackupRetentionDefaultFmt"), i)
                    : string.Format(Strings.T("BackupRetentionCopiesFmt"), i);

            BackupRetentionBox.Items.Add(new ComboBoxItem { Content = label, Tag = i });
            if (i == current)
            {
                selectedIdx = BackupRetentionBox.Items.Count - 1;
            }
        }

        BackupRetentionBox.SelectedIndex = selectedIdx;
        _loading = wasLoading;
    }

    private void UpdateBackupUiState()
    {
        bool autoEnabled = AutoBackupToggle.IsChecked == true;
        AutoBackupOptionsPanel.IsEnabled = autoEnabled;
        AutoBackupOptionsPanel.Opacity = autoEnabled ? 1.0 : 0.5;

        var effectiveDir = BackupService.GetEffectiveDirectory(_s);
        var defaultDir = Path.GetFullPath(BackupService.DefaultBackupDirectory);
        BackupFolderResetBtn.IsEnabled = !string.Equals(effectiveDir, defaultDir, StringComparison.OrdinalIgnoreCase);

        DateTime? latestUtc = _s.LastAutoBackupUtc;
        try
        {
            var newestEntry = BackupService.ListBackups(_s).FirstOrDefault(b => b.IsValid);
            if (newestEntry != null && (latestUtc == null || newestEntry.CreatedUtc > latestUtc.Value))
            {
                latestUtc = newestEntry.CreatedUtc;
            }
        }
        catch { }

        BackupLastStatusLbl.Text = latestUtc is DateTime utc
            ? string.Format(Strings.T("BackupLastFmt"), utc.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss"))
            : Strings.T("BackupNever");
    }

    private void AutoBackupToggle_Click(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _s.AutoBackupEnabled = AutoBackupToggle.IsChecked == true;
        _s.Save();
        UpdateBackupUiState();

        if (_s.AutoBackupEnabled && Window.GetWindow(this) is MainWindow mw)
        {
            mw.TriggerAutoBackupSoon();
        }
    }

    private void BackupFreqBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading) return;
        if (BackupFreqBox.SelectedItem is ComboBoxItem { Tag: BackupFrequency freq })
        {
            _s.AutoBackupFrequency = freq;
            _s.Save();
            if (_s.AutoBackupEnabled && Window.GetWindow(this) is MainWindow mw)
            {
                mw.TriggerAutoBackupSoon();
            }
        }
    }

    private void BackupRetentionBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading) return;
        if (BackupRetentionBox.SelectedItem is ComboBoxItem { Tag: int count })
        {
            _s.BackupRetentionCount = count;
            _s.Save();
        }
    }

    private void ApplyBackupFolder(string candidatePath)
    {
        if (!BackupService.ValidateWritableDirectory(candidatePath, out var err))
        {
            BackupFolderErrorLbl.Text = string.Format(Strings.T("BackupFolderInvalid"), err ?? "");
            BackupFolderErrorLbl.Visibility = Visibility.Visible;
            BackupFolderBox.Text = BackupService.GetEffectiveDirectory(_s);
            return;
        }

        BackupFolderErrorLbl.Visibility = Visibility.Collapsed;
        var full = Path.GetFullPath(candidatePath.Trim());
        var defaultFull = Path.GetFullPath(BackupService.DefaultBackupDirectory);
        _s.BackupDirectory = string.Equals(full, defaultFull, StringComparison.OrdinalIgnoreCase) ? "" : full;
        _s.Save();
        BackupFolderBox.Text = BackupService.GetEffectiveDirectory(_s);
        UpdateBackupUiState();

        if (_s.AutoBackupEnabled && Window.GetWindow(this) is MainWindow mw)
        {
            mw.TriggerAutoBackupSoon();
        }
    }

    private void BackupFolderBox_LostFocus(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        var current = BackupService.GetEffectiveDirectory(_s);
        var entered = BackupFolderBox.Text?.Trim() ?? "";
        if (!string.Equals(entered, current, StringComparison.OrdinalIgnoreCase))
        {
            ApplyBackupFolder(entered);
        }
    }

    private void BackupFolderBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            ApplyBackupFolder(BackupFolderBox.Text ?? "");
            Keyboard.ClearFocus();
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            BackupFolderErrorLbl.Visibility = Visibility.Collapsed;
            BackupFolderBox.Text = BackupService.GetEffectiveDirectory(_s);
            Keyboard.ClearFocus();
            e.Handled = true;
        }
    }

    private void BackupFolderBrowseBtn_Click(object sender, RoutedEventArgs e)
    {
        var current = BackupService.GetEffectiveDirectory(_s);
        var dlg = new OpenFolderDialog
        {
            Title = Strings.T("BackupBrowseFolderTitle"),
            InitialDirectory = Directory.Exists(current)
                ? current
                : Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData)
        };

        if (dlg.ShowDialog(Window.GetWindow(this)) == true && !string.IsNullOrWhiteSpace(dlg.FolderName))
        {
            ApplyBackupFolder(dlg.FolderName);
        }
    }

    private void BackupFolderOpenBtn_Click(object sender, RoutedEventArgs e)
    {
        var dir = BackupService.GetEffectiveDirectory(_s);
        try
        {
            Directory.CreateDirectory(dir);
            Process.Start(new ProcessStartInfo("explorer.exe", $"\"{dir}\"") { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            BackupFolderErrorLbl.Text = string.Format(Strings.T("BackupFolderInvalid"), ex.Message);
            BackupFolderErrorLbl.Visibility = Visibility.Visible;
        }
    }

    private void BackupFolderResetBtn_Click(object sender, RoutedEventArgs e)
    {
        ApplyBackupFolder(BackupService.DefaultBackupDirectory);
    }

    private void BackupNowBtn_Click(object sender, RoutedEventArgs e)
    {
        if (Window.GetWindow(this) is not MainWindow mw) return;

        var result = mw.CreateManualBackupFromSettings();
        if (result.Success && !string.IsNullOrWhiteSpace(result.FilePath))
        {
            BackupFeedbackLbl.SetResourceReference(TextBlock.ForegroundProperty, "BadgeAllowFgBrush");
            BackupFeedbackLbl.Text = string.Format(Strings.T("BackupCreatedMsg"), Path.GetFileName(result.FilePath));
        }
        else
        {
            BackupFeedbackLbl.SetResourceReference(TextBlock.ForegroundProperty, "BadgeWarnFgBrush");
            BackupFeedbackLbl.Text = string.Format(Strings.T("BackupCreateFailedMsg"), result.ErrorMessage ?? "");
        }

        BackupFeedbackLbl.Visibility = Visibility.Visible;
        UpdateBackupUiState();
    }

    private void BackupRestoreBtn_Click(object sender, RoutedEventArgs e)
    {
        if (Window.GetWindow(this) is not MainWindow mw) return;

        var dlg = new BackupRestoreDialog(_s) { Owner = mw };
        if (ModalBackdrop.ShowModal(dlg, dlg.TriggerAttention, suppressBeep: false) == true && dlg.SelectedDocument != null)
        {
            mw.RestoreFromBackup(dlg.SelectedDocument, dlg.RestoreRules, dlg.RestoreSettings);
            LoadCurrentSettings();
            BackupFeedbackLbl.SetResourceReference(TextBlock.ForegroundProperty, "BadgeAllowFgBrush");
            BackupFeedbackLbl.Text = Strings.T("BackupRestoredSuccess");
            BackupFeedbackLbl.Visibility = Visibility.Visible;
        }
    }

    private void WelcomeGuideBtn_Click(object sender, RoutedEventArgs e)
    {
        if (Window.GetWindow(this) is MainWindow mw)
        {
            mw.ShowOnboarding(isReplay: true);
        }
    }
}

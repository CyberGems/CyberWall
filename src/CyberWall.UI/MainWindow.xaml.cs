using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using CyberWall.Common;
using CyberWall.Common.Backups;
using CyberWall.Common.Geo;
using CyberWall.Common.I18n;
using CyberWall.Common.Models;
using CyberWall.Common.Notifications;
using CyberWall.Common.Settings;
using CyberWall.Service.Engine;
using CyberWall.UI.Controls;
using CyberWall.UI.Converters;
using CyberWall.UI.Dialogs;
using CyberWall.UI.Popup;
using CyberWall.UI.Localization;
using CyberWall.UI.Services;
using System.Windows.Automation;
using System.Windows.Controls.Primitives;
using MenuItem = System.Windows.Controls.MenuItem;
using ContextMenu = System.Windows.Controls.ContextMenu;
using RadioButton = System.Windows.Controls.RadioButton;
using Brush = System.Windows.Media.Brush;
using Color = System.Windows.Media.Color;

namespace CyberWall.UI;

public enum MainTab
{
    Firewall,
    TrafficMonitor,
    ConnectionsLog,
    Statistics,
    Settings,
    About,
    Notifications,
    Dashboard
}

public partial class MainWindow : Window
{
    public MainTab CurrentTab { get; private set; } = MainTab.Firewall;

    // Mirror UI-thread visibility/tab state into volatile fields so background telemetry callbacks
    // never touch WPF DependencyProperties (IsVisible / WindowState) off the UI thread.
    private volatile bool _isWindowForeground;
    private volatile int _currentTabOrdinal = (int)MainTab.Firewall;

    private void RefreshUiVisibilityFlags()
    {
        _isWindowForeground = IsVisible && WindowState != WindowState.Minimized;
    }

    public void SelectTab(MainTab tab)
    {
        if (tab == MainTab.About)
        {
            ShowAboutDialog();
            return;
        }

        CurrentTab = tab;
        _currentTabOrdinal = (int)tab;

        TabFirewallBtn.IsChecked = tab == MainTab.Firewall;
        TabTrafficBtn.IsChecked = tab == MainTab.TrafficMonitor;
        TabConnectionsBtn.IsChecked = tab == MainTab.ConnectionsLog;
        TabStatsBtn.IsChecked = tab == MainTab.Statistics;

        FirewallTabContent.Visibility = tab == MainTab.Firewall ? Visibility.Visible : Visibility.Collapsed;
        TrafficMonitorTabContent.Visibility = tab == MainTab.TrafficMonitor ? Visibility.Visible : Visibility.Collapsed;
        ConnectionsLogTabContent.Visibility = tab == MainTab.ConnectionsLog ? Visibility.Visible : Visibility.Collapsed;
        StatisticsTabContent.Visibility = tab == MainTab.Statistics ? Visibility.Visible : Visibility.Collapsed;
        SettingsTabContent.Visibility = tab == MainTab.Settings ? Visibility.Visible : Visibility.Collapsed;
        NotificationsTabContent.Visibility = tab == MainTab.Notifications ? Visibility.Visible : Visibility.Collapsed;

        // Update Tab Icon highlights
        TabFirewallIcon.SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty, tab == MainTab.Firewall ? "AccentBrush" : "SubTextBrush");
        TabTrafficIcon.SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty, tab == MainTab.TrafficMonitor ? "AccentBrush" : "SubTextBrush");
        TabConnectionsIcon.SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty, tab == MainTab.ConnectionsLog ? "AccentBrush" : "SubTextBrush");
        TabStatsIcon.SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty, tab == MainTab.Statistics ? "AccentBrush" : "SubTextBrush");

        if (SettingsBtn != null)
            SettingsBtn.Tag = tab == MainTab.Settings ? "Active" : null;

        if (NotifBtn != null)
            NotifBtn.Tag = tab == MainTab.Notifications ? "Active" : null;

        if (tab != MainTab.Settings && tab != MainTab.About && tab != MainTab.Notifications)
            _previousTab = tab;

        // Lifecycle hooks
        if (tab == MainTab.Firewall)
        {
            UpdateFirewallTelemetry();
            OnActivityUpdated();
        }

        if (tab == MainTab.TrafficMonitor)
            TrafficMonitorTabContent.Activate();
        else
            TrafficMonitorTabContent.Deactivate();

        if (tab == MainTab.ConnectionsLog)
            ConnectionsLogTabContent.Activate();
        else
            ConnectionsLogTabContent.Deactivate();

        if (tab == MainTab.Statistics)
            StatisticsTabContent.Activate();
        else
            StatisticsTabContent.Deactivate();

        if (tab == MainTab.Settings)
            SettingsTabContent.Activate();
        else
            SettingsTabContent.Deactivate();

        if (tab == MainTab.Notifications)
        {
            NotificationsTabContent.Activate();
            UpdateNotifBadge();
        }
        else
        {
            NotificationsTabContent.Deactivate();
        }
    }

    public void Tab_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement elem && elem.Tag is string tag)
        {
            switch (tag)
            {
                case "Firewall":
                    SelectTab(MainTab.Firewall);
                    break;
                case "Traffic":
                    SelectTab(MainTab.TrafficMonitor);
                    break;
                case "Connections":
                    SelectTab(MainTab.ConnectionsLog);
                    break;
                case "Stats":
                    SelectTab(MainTab.Statistics);
                    break;
                case "Settings":
                    SelectTab(MainTab.Settings);
                    break;
            }
        }
    }
    private readonly FirewallService _svc = new();
    private readonly NotificationStore _notifications = new();
    private List<AppRule> _all = new();
    private bool _loading;
    private bool _isEnabling;
    private bool _updatingStatus;
    private bool _layoutRestored;
    private readonly Dictionary<string, string> _lastRemoteByApp = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, List<string>> _recentCountriesByApp = new(StringComparer.OrdinalIgnoreCase);
    private TrayService? _tray;
    private System.Windows.Shell.TaskbarItemInfo? _taskbarInfo;
    private Dialogs.TrayPinTipWindow? _trayPinTipWindow;
    private DispatcherTimer? _trayPinTipTimer;
    private Dialogs.OnboardingWindow? _onboardingWindow;
    private Dialogs.FloatingTrafficWidget? _trafficWidget;
    private readonly GlobalHotkeyService _hotkeys = new();
    private IntPtr _windowHandle;

    // The update pill follows the theme instead of freezing the CyberWall navy:
    // the XAML sets the resting look and the hover handlers swap resource brushes.
    private static readonly Geometry PauseGeometry = Geometry.Parse("M 6 4 H 8 V 16 H 6 Z M 12 4 H 14 V 16 H 12 Z");
    private static readonly Geometry PlayGeometry = Geometry.Parse("M 7 4 L 17 10 L 7 16 Z");

    private int _firewallTimeWindowSeconds = 60;
    private bool _isFirewallChartPaused;
    private bool _rulesColumnSyncQueued;
    private DispatcherTimer? _alertsPauseExpiryTimer;
    private BackupCoordinator? _backupCoordinator;

    static MainWindow()
    {
        PauseGeometry.Freeze();
        PlayGeometry.Freeze();
    }

    public MainWindow()
    {
        InitializeComponent();
        NotificationsTabContent.BackRequested += (_, _) => SelectTab(_previousTab);
        SettingsTabContent.HotkeyChangeRequested += ApplyHotkeyChange;
        SettingsTabContent.CloseRequested += (_, _) =>
        {
            if (CurrentTab == MainTab.Settings) SelectTab(_previousTab);
        };

        // Register here instead of OnSourceInitialized: when the app starts minimized the
        // window is never shown, so the shortcuts have to create the handle on their own.
        // A combination another app already owns stays unregistered; Settings reports it.
        _hotkeys.HotkeyPressed += OnGlobalHotkeyPressed;
        _hotkeys.RegisterBoth(this, App.Settings.GlobalHotkey, App.Settings.WidgetHotkey);
        NotificationsTabContent.Initialize(
            _notifications,
            async path =>
            {
                await Task.Run(() => _svc.SetVerdict(path, Verdict.Allow, true));
                RefreshRules(SearchBox.Text);
            },
            async path =>
            {
                await Task.Run(() => _svc.SetVerdict(path, Verdict.Block, true));
                RefreshRules(SearchBox.Text);
            },
            () =>
            {
                if (MasterToggle.IsChecked != true)
                    MasterToggle.IsChecked = true;
                else
                    _notifications.PurgeObsoleteProtectionOffNotifications();
            },
            OpenUpdateFromNotification,
            onBeforeActivate: CleanPendingDecisionNotifications,
            isProtectionOn: () => _svc.IsMasterOn,
            isOnline: () => ConnectivityService.Instance.IsOnline);
        CyberWallWindowChrome.Apply(this, 12);
        Icon = AppIconHelper.CreateShieldImageSource(64);
        _loading = true;
        Strings.Current = App.Settings.Language;
        ThemeManager.Apply(App.Settings.Theme, App.Settings.AccentTint);
        PromptManager.Instance.Initialize(_svc, this);
        _svc.OnAskConnection += OnAskConnection;
        _svc.OnUnknownBlocked += OnUnknownBlocked;
        _svc.OnBlockedActivity += OnBlockedActivity;
        _svc.OnAllowedActivity += OnAllowedActivity;
        _notifications.Changed += () => Dispatcher.BeginInvoke(UpdateNotifBadge);
        AllowedExpander.IsExpanded = App.Settings.AllowedRulesExpanded;
        BlockedExpander.IsExpanded = App.Settings.BlockedRulesExpanded;
        UpdateExpanderRowHeights();
        RefreshRules();
        RefreshLanguage();
        if (App.Settings.FirewallEnabled)
        {
            _isEnabling = true;
            Task.Run(() =>
            {
                var ok = _svc.Enable(App.Settings.FirewallMode);
                _isEnabling = false;
                if (!ok && _svc.OwnedByAnotherHost)
                {
                    Dispatcher.BeginInvoke(StartOwnershipRetry);
                }
                else
                {
                    Dispatcher.BeginInvoke(UpdateStatus);
                }
            });
        }
        UpdateStatus();
        Closing += (_, _) =>
        {
            if (AllowedExpander != null && BlockedExpander != null)
            {
                App.Settings.AllowedRulesExpanded = AllowedExpander.IsExpanded;
                App.Settings.BlockedRulesExpanded = BlockedExpander.IsExpanded;
                App.Settings.Save();
            }
            WindowLayoutPersistence.Save(this, App.Settings);
        };
        _tray = new TrayService(this, _svc);
        ScheduleTrayPinTip();
        _backupCoordinator = new BackupCoordinator(_svc, App.Settings);
        _backupCoordinator.BackupCompleted += _ => SettingsTabContent?.NotifyBackupStatusChanged();
        GeoCountry.Updated += OnGeoUpdated;
        GeoCountry.Warm();
        ProcessTrafficTracker.Instance.ActivityUpdated += OnActivityUpdated;
        ProcessTrafficTracker.Instance.Start();
        NetworkSpeedService.Instance.SetPreferredAdapter(App.Settings.PreferredNetworkAdapterId, App.Settings.PreferredNetworkAdapterName);
        NetworkSpeedService.Instance.SpeedUpdated += OnNetworkSpeedUpdated;
        NetworkSpeedService.Instance.PreferredAdapterChanged += OnPreferredAdapterChanged;
        NetworkSpeedService.Instance.Start();
        RenderStabilityManager.Instance.RenderPausedChanged += OnRenderPausedChanged;
        RenderStabilityManager.Instance.SoftwareFallbackActivated += OnSoftwareFallbackActivated;
        ConnectivityService.Instance.Start(_notifications);
        AppInfoMonitorService.Instance.Start(_notifications, _svc);
        PathToIconConverter.IconChanged += OnAppIconChanged;
        FloatingAlertsController.PauseStateChanged += OnFloatingAlertsPauseStateChanged;
        UpdateAvailableButtonState();
        UpdateNotifPauseIndicator();
        MenuToggleHelper.Attach(MoreBtn, MoreOptionsMenu);
        if (SearchIconBtn != null && RecentSearchesMenu != null)
            MenuToggleHelper.Attach(SearchIconBtn, RecentSearchesMenu, beforeOpen: () => PopulateRecentSearchesMenu(RecentSearchesMenu));
        Closed += (_, _) =>
        {
            _backupCoordinator?.Dispose();
            _alertsPauseExpiryTimer?.Stop();
            FloatingAlertsController.PauseStateChanged -= OnFloatingAlertsPauseStateChanged;
            TopBandwidthFlyout.Close();
            ProtectionStatusPanel.CloseDetails();
            CloseUpdateFlow();
            _trayPinTipTimer?.Stop();
            try { _trayPinTipWindow?.Close(); } catch { }
            try { _onboardingWindow?.Close(); } catch { }
            PathToIconConverter.IconChanged -= OnAppIconChanged;
            AppInfoMonitorService.Instance.Stop();
            ConnectivityService.Instance.Stop();
            _hotkeys.HotkeyPressed -= OnGlobalHotkeyPressed;
            _hotkeys.Dispose();
            ProcessTrafficTracker.Instance.ActivityUpdated -= OnActivityUpdated;
            ProcessTrafficTracker.Instance.Stop();
            NetworkSpeedService.Instance.SpeedUpdated -= OnNetworkSpeedUpdated;
            NetworkSpeedService.Instance.PreferredAdapterChanged -= OnPreferredAdapterChanged;
            RenderStabilityManager.Instance.RenderPausedChanged -= OnRenderPausedChanged;
            RenderStabilityManager.Instance.SoftwareFallbackActivated -= OnSoftwareFallbackActivated;
            RenderStabilityManager.Instance.UnregisterWindow(_windowHandle);
            _windowHandle = IntPtr.Zero;
            GeoCountry.Updated -= OnGeoUpdated;
            _svc.OnAllowedActivity -= OnAllowedActivity;
            if (!_svc.OwnedByAnotherHost)
            {
                // Only the owner of the engine persists the protection state. The Windows
                // service keeps enforcing the last state the user chose.
                App.Settings.FirewallEnabled = _svc.IsMasterOn;
                App.Settings.FirewallMode = _svc.Mode;
                App.Settings.Save();
            }
            if (!_svc.Disable())
            {
                // The firewall policy could not be restored while closing. The next start
                // tells the user how to recover, because the host may be left without
                // outbound connectivity.
                App.Settings.PolicyRestoreFailed = true;
                App.Settings.Save();
            }
            _svc.Dispose();
        };
        StateChanged += (_, _) =>
        {
            RefreshUiVisibilityFlags();
            Dispatcher.InvokeAsync(UpdateMaximizeButtonIcon);
            UpdateStatusDotState();
        };
        IsVisibleChanged += (_, _) =>
        {
            RefreshUiVisibilityFlags();
            UpdateStatusDotState();
        };
        UpdateMaximizeButtonIcon();
        Loaded += (_, _) =>
        {
            RefreshUiVisibilityFlags();
            if (!_layoutRestored)
            {
                WindowLayoutPersistence.Restore(this, App.Settings, UpdateMaximizeButtonIcon);
                _layoutRestored = true;
            }
            UpdateFirewallTelemetry();
            TopBandwidthFlyout.QuickBlockRequested += appPath =>
            {
                _svc.SetVerdict(appPath, Verdict.Block, true, null);
                RefreshRules();
            };
            TopBandwidthFlyout.ShowHistoryRequested += () =>
            {
                SelectTab(MainTab.TrafficMonitor);
            };
            TrafficMonitorTabContent.QuickBlockRequested += appPath =>
            {
                _svc.SetVerdict(appPath, Verdict.Block, true, null);
                RefreshRules();
            };
            UpdateNotifBadge();
            CheckForUpdatesOnStartup();
            WarnAboutFailedPolicyRestore();
            if (App.Settings.TrafficWidgetVisible) SetTrafficWidgetVisible(true);
            else UpdateWidgetButtonState(false);

            if (!App.Settings.OnboardingCompleted)
            {
                Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded, new Action(() =>
                {
                    if (!App.Settings.OnboardingCompleted)
                        ShowOnboarding(isReplay: false);
                }));
            }
        };
        PreviewMouseDown += (_, _) => NotifyActiveModalAttention();
        _loading = false;
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var source = PresentationSource.FromVisual(this) as HwndSource;
        if (source != null)
        {
            _windowHandle = source.Handle;
            source.AddHook(WndProc);
            RenderStabilityManager.Instance.RegisterWindow(_windowHandle);
        }

        if (!_layoutRestored)
        {
            WindowLayoutPersistence.Restore(this, App.Settings, UpdateMaximizeButtonIcon);
            _layoutRestored = true;
        }
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        RenderStabilityManager.Instance.HandleWindowMessage(msg, wParam);
        const int WM_DPICHANGED = 0x02E0;
        const int WM_MOUSEACTIVATE = 0x0021;
        const int WM_SETCURSOR = 0x0020;
        const int WM_LBUTTONDOWN = 0x0201;
        const int WM_NCLBUTTONDOWN = 0x00A1;
        const int WM_RBUTTONDOWN = 0x0204;
        const int WM_NCRBUTTONDOWN = 0x00A4;

        if (msg == WM_DPICHANGED)
        {
            // WPF applies the suggested DPI rectangle first. Then fit the restored
            // window to the target monitor's working area in its new DPI context.
            Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle, new Action(() =>
            {
                if (WorkAreaMaximize.IsFilled(this))
                    WorkAreaMaximize.Fill(this);
                else
                    WindowLayoutPersistence.KeepOnCurrentWorkArea(this);
            }));
        }

        if (App.WM_SHOW_MAIN_WINDOW != 0 && msg == App.WM_SHOW_MAIN_WINDOW)
        {
            Dispatcher.BeginInvoke(() =>
            {
                Show();
                if (WindowState == WindowState.Minimized)
                    WindowState = WindowState.Normal;
                Activate();
                Focus();
            });
            handled = true;
            return IntPtr.Zero;
        }

        if (msg == WM_MOUSEACTIVATE)
        {
            NotifyActiveModalAttention();
        }
        else if (msg == WM_SETCURSOR)
        {
            int mouseMsg = (int)((long)lParam >> 16) & 0xFFFF;
            if (mouseMsg is WM_LBUTTONDOWN or WM_NCLBUTTONDOWN or WM_RBUTTONDOWN or WM_NCRBUTTONDOWN)
            {
                NotifyActiveModalAttention();
            }
        }

        return IntPtr.Zero;
    }

    private void NotifyActiveModalAttention()
    {
        try
        {
            foreach (Window owned in OwnedWindows)
            {
                if (owned.IsVisible)
                {
                    if (owned is IModalAttentionWindow maw)
                    {
                        maw.TriggerAttention();
                    }
                }
            }
        }
        catch { }
    }

    public void RefreshLanguage()
    {
        bool isLanguageSwitch = !_loading;
        // Re-read every string bound in XAML before the code-set texts run.
        Loc.Instance.Refresh();
        Title = "CyberWall";
        // TitleText keeps its two-tone inline Runs defined in XAML.
        WfpBadgeText.Text = Strings.T("WfpEngineBadge");
        SubtitleText.Text = Strings.T("AppSubtitle");
        if (BrandingPanel != null)
        {
            BrandingPanel.ToolTip = HotkeyToolTipContent.WithShortcut(Strings.T("WindowAbout"), KeyboardShortcuts.About);
            AutomationProperties.SetName(BrandingPanel, Strings.T("WindowAbout"));
            AutomationProperties.SetAcceleratorKey(BrandingPanel, KeyboardShortcuts.About);
        }
        FooterStatusText.Text = Strings.T("StatusFooter", Strings.T(IsElevated ? "FooterAdminActive" : "FooterAdminLimited"));
        UpdateNotifPauseIndicator();
        AutomationProperties.SetName(NotifBtn, Strings.T("Notifications"));
        AutomationProperties.SetAcceleratorKey(NotifBtn, KeyboardShortcuts.Notifications);
        if (WidgetBtn != null)
        {
            WidgetBtn.ToolTip = HotkeyToolTipContent.WithShortcut(Strings.T("FloatingWidgetTooltip"), KeyboardShortcuts.Widget);
            AutomationProperties.SetName(WidgetBtn, Strings.T("NetworkWidgetMenu"));
            AutomationProperties.SetAcceleratorKey(WidgetBtn, KeyboardShortcuts.Widget);
        }
        SettingsBtn.ToolTip = HotkeyToolTipContent.WithShortcut(Strings.T("NavSettingsTooltip"), KeyboardShortcuts.Settings);
        AutomationProperties.SetName(SettingsBtn, Strings.T("Settings"));
        AutomationProperties.SetAcceleratorKey(SettingsBtn, KeyboardShortcuts.Settings);
        MoreBtn.ToolTip = HotkeyToolTipContent.WithShortcut(Strings.T("MoreOptions"), KeyboardShortcuts.More);
        AutomationProperties.SetName(MoreBtn, Strings.T("MoreOptions"));
        AutomationProperties.SetAcceleratorKey(MoreBtn, KeyboardShortcuts.More);
        if (MoreOptionsMenu != null)
        {
            MoreDonateItem.Header = Strings.T("Donate");
            MoreRefreshItem.Header = Strings.T("RefreshRules");
            MoreTrafficHistoryItem.Header = Strings.T("TrafficMonitorMenu");
            MoreWidgetItem.Header = Strings.T("NetworkWidgetMenu");
            MoreWidgetItem.InputGestureText = KeyboardShortcuts.Widget;
            MoreLogItem.Header = Strings.T("ConnectionLogMenu");
            MoreStatsItem.Header = Strings.T("TrafficStatsMenu");
            MoreSettingsItem.Header = Strings.T("MoreSettings");
            MoreResetWindowSizeItem.Header = Strings.T("ResetWindowSize");
            MoreHelpItem.Header = Strings.T("Help");
            MoreShortcutsItem.Header = Strings.T("ShortcutsSheetTitle");
            MoreDocsItem.Header = Strings.T("OnlineDocs");
            MoreFaqItem.Header = Strings.T("Faq");
            MoreChangelogItem.Header = Strings.T("Changelog");
            MoreIssuesItem.Header = Strings.T("ReportIssue");
            MoreDiagItem.Header = Strings.T("CopyDiagInfo");
            MoreStarItem.Header = Strings.T("GitHubStar");
            MoreWebsiteItem.Header = Strings.T("Website");
            MoreTrayPinItem.Header = Strings.T("TrayMenuPinTip");
            MoreCheckUpdatesItem.Header = Strings.T("CheckForUpdates");
            MoreAboutItem.Header = Strings.T("AboutCyberWall");
            MoreAboutItem.InputGestureText = KeyboardShortcuts.About;
            MoreExitItem.Header = Strings.T("ExitApp");
        }
        TabFirewallText.Text = Strings.T("NavFirewall");
        AutomationProperties.SetName(TabFirewallBtn, TabFirewallText.Text);
        AutomationProperties.SetAcceleratorKey(TabFirewallBtn, KeyboardShortcuts.Firewall);
        TabFirewallBtn.ToolTip = HotkeyToolTipContent.WithShortcut(Strings.T("NavFirewallTooltip"), KeyboardShortcuts.Firewall);
        TabTrafficText.Text = Strings.T("NavTraffic");
        AutomationProperties.SetName(TabTrafficBtn, TabTrafficText.Text);
        AutomationProperties.SetAcceleratorKey(TabTrafficBtn, KeyboardShortcuts.TrafficMonitor);
        TabTrafficBtn.ToolTip = HotkeyToolTipContent.WithShortcut(Strings.T("NavTrafficTooltip"), KeyboardShortcuts.TrafficMonitor);
        TabConnectionsText.Text = Strings.T("NavConnections");
        AutomationProperties.SetName(TabConnectionsBtn, TabConnectionsText.Text);
        AutomationProperties.SetAcceleratorKey(TabConnectionsBtn, KeyboardShortcuts.ConnectionsLog);
        TabConnectionsBtn.ToolTip = HotkeyToolTipContent.WithShortcut(Strings.T("NavConnectionsTooltip"), KeyboardShortcuts.ConnectionsLog);
        TabStatsText.Text = Strings.T("NavStats");
        AutomationProperties.SetName(TabStatsBtn, TabStatsText.Text);
        AutomationProperties.SetAcceleratorKey(TabStatsBtn, KeyboardShortcuts.Statistics);
        TabStatsBtn.ToolTip = HotkeyToolTipContent.WithShortcut(Strings.T("NavStatsTooltip"), KeyboardShortcuts.Statistics);

        TrafficMonitorTabContent?.RefreshLanguage();
        ConnectionsLogTabContent?.RefreshLanguage();
        StatisticsTabContent?.RefreshLanguage();
        SettingsTabContent?.RefreshLanguage();
        _aboutWindow?.RefreshLanguage();
        NotificationsTabContent?.RefreshLanguage();
        ModeLbl.Text = Strings.T("Mode");
        SearchPlaceholder.Text = Strings.T("SearchPlaceholder");
        var rangeLabel = _firewallTimeWindowSeconds switch
        {
            <= 60 => "60s",
            <= 300 => "5 min",
            _ => "10 min"
        };
        FirewallChartTitleText.Text = $"{Strings.T("TrafficTelemetryTitle")} ({rangeLabel})";
        FirewallTime1mBtn.Content = Strings.T("ChartTime1m");
        HoverTip.SetText(FirewallTime1mBtn, Strings.T("ChartTime1mTooltip"));
        FirewallTime5mBtn.Content = Strings.T("ChartTime5m");
        HoverTip.SetText(FirewallTime5mBtn, Strings.T("ChartTime5mTooltip"));
        FirewallTime10mBtn.Content = Strings.T("ChartTime10m");
        HoverTip.SetText(FirewallTime10mBtn, Strings.T("ChartTime10mTooltip"));
        HoverTip.SetText(FirewallPeakPill, Strings.T("ChartScaleTooltip"));
        HoverTip.SetText(FirewallPauseChartBtn, _isFirewallChartPaused ? Strings.T("ChartResumeTooltip") : Strings.T("ChartPauseTooltip"));
        HoverTip.SetText(FirewallThroughputPill, Strings.T("TopConsumersHeader"));
        FirewallTrafficGraph?.RefreshLanguage();
        UpdateFirewallScaleText();
        TopBandwidthFlyout.RefreshLanguage();
        _trafficWidget?.RefreshLanguage();
        _tray?.RefreshLanguage();
        _updateNotice?.RefreshLocalization();
        _trayPinTipWindow?.RefreshLocalization();
        UpdateAvailableButtonState();
        if (RulesLoadingTitle != null) RulesLoadingTitle.Text = Strings.T("RulesLoadingTitle");
        if (RulesLoadingSub != null) RulesLoadingSub.Text = Strings.T("RulesLoadingSub");

        UpdateColumnHeaders();

        if (CountryFilterChip != null && !string.IsNullOrEmpty(_countryFilter))
        {
            CountryFilterChip.ToolTip = string.Format(Strings.T("CountryFilterActive"), _countryFilter.ToUpperInvariant()) + " · " + Strings.T("ClearCountryFilterHint");
        }

        InvalidateAllTooltips();
        OnActivityUpdated();
        if (isLanguageSwitch)
        {
            RefreshRules();
        }

        UpdateExpanderHeaders();
        var m = IndexFromMode(_svc.Mode);
        _loading = true;
        ModeBox.Items.Clear();
        ModeBox.Items.Add(new ComboBoxItem { Content = Strings.T("ModeAsk"), Tag = Strings.T("ModeAskShort") });
        ModeBox.Items.Add(new ComboBoxItem { Content = Strings.T("ModeBlockAll"), Tag = Strings.T("ModeBlockAllShort") });
        ModeBox.Items.Add(new ComboBoxItem { Content = Strings.T("ModeKillswitch"), Tag = Strings.T("ModeKillswitchShort") });
        ModeBox.SelectedIndex = m;
        _loading = false;
        UpdateMaximizeButtonIcon();
        UpdateCloseButtonTooltip();
        UpdateStatus();
    }

    public void UpdateCloseButtonTooltip()
    {
        if (CloseBtn == null) return;
        bool toTray = App.Settings.MinimizeToTrayOnClose;
        var closeLabel = Strings.T(toTray ? "CloseToTray" : "CloseApp");
        // The X and Alt+F4 share one action (see ExecuteTitleBarShortcut), so the
        // chip stays visible in both tray modes instead of leaving the button bare.
        CloseBtn.ToolTip = HotkeyToolTipContent.WithShortcut(closeLabel, KeyboardShortcuts.Close);
        AutomationProperties.SetName(CloseBtn, closeLabel);
        AutomationProperties.SetAcceleratorKey(CloseBtn, KeyboardShortcuts.Close);

        if (MinimizeBtn != null)
        {
            var minLabel = Strings.T("Minimize");
            // With the window maximized Win+Down restores it, so the minimize
            // button no longer advertises that gesture.
            MinimizeBtn.ToolTip = IsWindowMaximized
                ? minLabel
                : HotkeyToolTipContent.WithShortcut(minLabel, KeyboardShortcuts.Minimize);
            AutomationProperties.SetName(MinimizeBtn, minLabel);
            AutomationProperties.SetAcceleratorKey(MinimizeBtn, KeyboardShortcuts.Minimize);
        }
    }

    private bool IsWindowMaximized => WorkAreaMaximize.IsFilled(this) || WindowState == WindowState.Maximized;

    private void UpdateMaximizeButtonIcon()
    {
        if (MaximizeBtn == null || MaximizeIconPath == null) return;
        bool isMaximized = IsWindowMaximized;
        if (MinimizeBtn != null)
        {
            MinimizeBtn.ToolTip = isMaximized
                ? Strings.T("Minimize")
                : HotkeyToolTipContent.WithShortcut(Strings.T("Minimize"), KeyboardShortcuts.Minimize);
        }
        var label = Strings.T(isMaximized ? "Restore" : "Maximize");
        MaximizeBtn.ToolTip = HotkeyToolTipContent.WithShortcut(label, isMaximized ? KeyboardShortcuts.Restore : KeyboardShortcuts.Maximize);
        AutomationProperties.SetName(MaximizeBtn, label);
        AutomationProperties.SetAcceleratorKey(MaximizeBtn, KeyboardShortcuts.Maximize);
        MaximizeIconPath.Data = Geometry.Parse(isMaximized
            ? "M 6 2 L 6 6 L 2 6 M 6 6 L 2.5 2.5 M 8 12 L 8 8 L 12 8 M 8 8 L 11.5 11.5"
            : "M 3 7 L 3 3 L 7 3 M 3 3 L 6.5 6.5 M 11 7 L 11 11 L 7 11 M 11 11 L 7.5 7.5");
    }

    public void ClearAllRulesFromSettings()
    {
        _backupCoordinator?.CreateSafetyBackup(BackupReason.PreClear);
        _svc.ClearAllRules();
        RefreshRules(SearchBox.Text);
    }

    /// <summary>
    /// Restores the user preferences and applies every one that is live: the theme, the
    /// shortcuts and the logon task. Firewall state is not part of the reset, so the
    /// service is left untouched on purpose.
    /// </summary>
    public void RestoreDefaultSettingsFromSettings()
    {
        App.Settings.ResetUserPreferences();
        App.Settings.Save();

        _hotkeys.RegisterBoth(this, App.Settings.GlobalHotkey, App.Settings.WidgetHotkey);
        ThemeManager.Apply(App.Settings.Theme, App.Settings.AccentTint);
        StartupHelper.SetStartupEnabled(App.Settings.RunAtStartup, App.Settings.StartMinimized);

        // Reload the page from the settings that were just written, then repaint the
        // surfaces that mirror them outside Settings. RefreshLanguage already repaints
        // the floating-alerts pause indicator.
        SettingsTabContent?.LoadCurrentSettings();
        RefreshLanguage();
        UpdateStatus();
        UpdateCloseButtonTooltip();
    }

    public BackupCreateResult CreateManualBackupFromSettings()
    {
        return _backupCoordinator?.CreateManualBackup()
            ?? BackupService.CreateBackup(_svc.Store.All, App.Settings, BackupReason.Manual, UpdateService.GetCurrentVersionLabel());
    }

    public void TriggerAutoBackupSoon()
    {
        _backupCoordinator?.TriggerAutoCheckSoon();
    }

    public void RestoreFromBackup(BackupDocument doc, bool restoreRules, bool restoreSettings)
    {
        if (doc == null) return;

        // Always snapshot the live state before applying any backup.
        _backupCoordinator?.CreateSafetyBackup(BackupReason.PreRestore);

        if (restoreRules && doc.Payload.Rules != null)
        {
            _svc.ReplaceAllRules(doc.Payload.Rules);
        }

        if (restoreSettings && doc.Payload.Settings != null)
        {
            App.Settings.ApplyRestoredPreferences(doc.Payload.Settings);
            App.Settings.Save();
            NetworkSpeedService.Instance.SetPreferredAdapter(App.Settings.PreferredNetworkAdapterId, App.Settings.PreferredNetworkAdapterName);

            // The restored shortcuts differ from the registered ones; swap them in place
            // instead of asking the user to restart.
            _hotkeys.RegisterBoth(this, App.Settings.GlobalHotkey, App.Settings.WidgetHotkey);

            Strings.Current = App.Settings.Language;
            ThemeManager.Apply(App.Settings.Theme, App.Settings.AccentTint);
            StartupHelper.SetStartupEnabled(App.Settings.RunAtStartup, App.Settings.StartMinimized);
            AllowedExpander.IsExpanded = App.Settings.AllowedRulesExpanded;
            BlockedExpander.IsExpanded = App.Settings.BlockedRulesExpanded;
            UpdateExpanderRowHeights();

            if (!_svc.OwnedByAnotherHost)
            {
                if (App.Settings.FirewallEnabled)
                {
                    if (!_svc.IsMasterOn)
                        _svc.Enable(App.Settings.FirewallMode);
                    else if (_svc.Mode != App.Settings.FirewallMode)
                        _svc.SetMode(App.Settings.FirewallMode);
                }
                else if (_svc.IsMasterOn)
                {
                    _svc.Disable();
                }
            }
        }

        RefreshRules(SearchBox.Text);
        RefreshLanguage();
        UpdateStatus();
        UpdateCloseButtonTooltip();
        UpdateNotifPauseIndicator();
    }

    public void RefreshStatusFromExternal()
    {
        UpdateStatus();
        UpdateCloseButtonTooltip();
    }

    public void ExitApplication()
    {
        _tray?.RequestExit();
    }

    private void ScheduleTrayPinTip(double delaySeconds = 1.8)
    {
        if (!App.Settings.OnboardingCompleted || App.Settings.HasSeenTrayPinTip) return;
        _trayPinTipTimer?.Stop();
        _trayPinTipTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(delaySeconds) };
        _trayPinTipTimer.Tick += (_, _) =>
        {
            _trayPinTipTimer?.Stop();
            _trayPinTipTimer = null;
            if (App.Settings.OnboardingCompleted && !App.Settings.HasSeenTrayPinTip)
                ShowTrayPinTip(automatic: true);
        };
        _trayPinTipTimer.Start();
    }

    internal void ShowOnboarding(bool isReplay)
    {
        if (_onboardingWindow != null && _onboardingWindow.IsVisible)
        {
            _onboardingWindow.Activate();
            return;
        }

        if (!IsVisible)
        {
            Show();
        }

        var dlg = new Dialogs.OnboardingWindow(languageChanged =>
        {
            if (languageChanged)
            {
                RefreshLanguage();
                SettingsTabContent?.RefreshLanguage();
            }
            UpdateStatus();
            SettingsTabContent?.LoadCurrentSettings();
        });

        _onboardingWindow = dlg;
        try
        {
            if (IsLoaded && IsVisible)
            {
                dlg.Owner = this;
                ModalBackdrop.ShowModal(dlg);
            }
            else
            {
                dlg.ShowDialog();
            }
        }
        finally
        {
            if (ReferenceEquals(_onboardingWindow, dlg))
                _onboardingWindow = null;
        }

        // The dialog saves live changes and the completion flag on every exit
        // path. Apply the firewall mode chosen there; startup belongs to the
        // installer and Settings and is never touched by onboarding.
        if (!_svc.OwnedByAnotherHost)
        {
            if (App.Settings.FirewallEnabled)
            {
                if (!_svc.IsMasterOn)
                    _svc.Enable(App.Settings.FirewallMode);
                else if (_svc.Mode != App.Settings.FirewallMode)
                    _svc.SetMode(App.Settings.FirewallMode);
            }
            else if (_svc.IsMasterOn)
            {
                _svc.Disable();
            }
        }

        if (!isReplay && App.Settings.OnboardingCompleted && !App.Settings.HasSeenTrayPinTip)
        {
            ScheduleTrayPinTip(1.5);
        }

        RefreshLanguage();
        UpdateStatus();
        UpdateCloseButtonTooltip();
        SettingsTabContent?.LoadCurrentSettings();
    }

    internal void ShowTrayPinTip(bool automatic)
    {
        System.Drawing.Rectangle? trayIconRect =
            TrayService.TryGetIconScreenRect(out var iconRect) ? iconRect : null;
        if (_trayPinTipWindow != null && _trayPinTipWindow.IsVisible)
        {
            _trayPinTipWindow.Present(activate: !automatic, trayIconRect);
            return;
        }

        try { _trayPinTipWindow?.Close(); } catch { }
        var tip = new Dialogs.TrayPinTipWindow(automatic);
        tip.Closed += (_, _) =>
        {
            if (ReferenceEquals(_trayPinTipWindow, tip))
                _trayPinTipWindow = null;
        };
        _trayPinTipWindow = tip;
        tip.Present(activate: !automatic, trayIconRect);
    }

    private bool _isBrandingPressed;
    private System.Windows.Point _brandingDownPos;

    private void BrandingPanel_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Left) return;
        _brandingDownPos = e.GetPosition(this);
        _isBrandingPressed = true;
        BrandingPanel.CaptureMouse();
        e.Handled = true;
    }

    private void BrandingPanel_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (!_isBrandingPressed) return;
        if (e.LeftButton != MouseButtonState.Pressed)
        {
            _isBrandingPressed = false;
            if (BrandingPanel.IsMouseCaptured) BrandingPanel.ReleaseMouseCapture();
            return;
        }

        var current = e.GetPosition(this);
        if (Math.Abs(current.X - _brandingDownPos.X) >= SystemParameters.MinimumHorizontalDragDistance ||
            Math.Abs(current.Y - _brandingDownPos.Y) >= SystemParameters.MinimumVerticalDragDistance)
        {
            _isBrandingPressed = false;
            if (BrandingPanel.IsMouseCaptured) BrandingPanel.ReleaseMouseCapture();
            if (WorkAreaMaximize.IsFilled(this))
            {
                WorkAreaMaximize.Restore(this);
                UpdateMaximizeButtonIcon();
            }
            DragMove();
        }
    }

    private void BrandingPanel_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!_isBrandingPressed) return;
        _isBrandingPressed = false;
        var inside = new Rect(0, 0, BrandingPanel.ActualWidth, BrandingPanel.ActualHeight)
            .Contains(e.GetPosition(BrandingPanel));
        if (BrandingPanel.IsMouseCaptured) BrandingPanel.ReleaseMouseCapture();
        e.Handled = true;

        if (inside)
        {
            ShowAboutDialog();
        }
    }

    private void BrandingPanel_LostMouseCapture(object sender, System.Windows.Input.MouseEventArgs e)
    {
        _isBrandingPressed = false;
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
        {
            WorkAreaMaximize.Toggle(this);
            UpdateMaximizeButtonIcon();
            return;
        }
        if (e.ButtonState == MouseButtonState.Pressed)
        {
            if (WorkAreaMaximize.IsFilled(this))
            {
                WorkAreaMaximize.Restore(this);
                UpdateMaximizeButtonIcon();
            }
            DragMove();
        }
    }

    private void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void Maximize_Click(object sender, RoutedEventArgs e)
    {
        WorkAreaMaximize.Toggle(this);
        UpdateMaximizeButtonIcon();
    }
    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    private void OnAskConnection(ConnectionEvent ev)
    {
        RememberLastRemote(ev, isBlocked: false);
        AppInfoMonitorService.Instance.CheckApp(ev.AppPath);
        PromptManager.Instance.Enqueue(ev);
    }

    private void OnUnknownBlocked(ConnectionEvent ev)
    {
        Dispatcher.BeginInvoke(() =>
        {
            RememberLastRemote(ev, isBlocked: true);
            AppInfoMonitorService.Instance.CheckApp(ev.AppPath);
            _notifications.Add(AppNotificationKind.SilentBlock, ev.AppPath, ev.DisplayName,
                string.IsNullOrEmpty(ev.RemoteAddress) ? null : $"{ev.RemoteAddress}:{ev.RemotePort}");
        });
    }

    private void OnBlockedActivity(ConnectionEvent ev)
    {
        Dispatcher.BeginInvoke(() =>
        {
            RememberLastRemote(ev, isBlocked: true);
            AppInfoMonitorService.Instance.CheckApp(ev.AppPath);
        });
    }

    private void OnAllowedActivity(ConnectionEvent ev)
    {
        Dispatcher.BeginInvoke(() =>
        {
            RememberLastRemote(ev, isBlocked: false);
        });
    }

    internal void RecordAutoBlock(ConnectionEvent ev)
    {
        RememberLastRemote(ev, isBlocked: true);
        _notifications.Add(AppNotificationKind.AutoBlocked, ev.AppPath, ev.DisplayName,
            string.IsNullOrEmpty(ev.RemoteAddress) ? null : $"{ev.RemoteAddress}:{ev.RemotePort}");
        _tray?.NotifyAutoBlock(ev.DisplayName);
        if (App.Settings.ToastAutoBlockEnabled)
        {
            AutoBlockToast.ShowToast(ev, () =>
            {
                _svc.SetVerdict(ev.AppPath, Verdict.Allow, true, ev);
                _notifications.MarkRelatedRead(AppNotificationKind.AutoBlocked, ev.AppPath);
                RefreshRules(SearchBox.Text);
            });
        }
    }

    /// <summary>
    /// Records an app that was left undecided. It gets no rule and stays pending;
    /// the notification lets the user allow or block it later from the panel.
    /// </summary>
    internal void RecordPendingDecision(ConnectionEvent ev)
    {
        _notifications.Add(AppNotificationKind.PendingDecision, ev.AppPath, ev.DisplayName,
            string.IsNullOrEmpty(ev.RemoteAddress) ? null : $"{ev.RemoteAddress}:{ev.RemotePort}");
    }

    internal void ClearPendingDecision(string appPath)
    {
        _notifications.RemoveRelated(AppNotificationKind.PendingDecision, appPath);
    }

    private void OnFloatingAlertsPauseStateChanged()
    {
        Dispatcher.BeginInvoke(UpdateNotifPauseIndicator);
    }

    private void UpdateNotifPauseIndicator()
    {
        var pauseLabel = FloatingAlertsController.GetPausedStatusLabel(App.Settings);
        bool isPaused = !string.IsNullOrEmpty(pauseLabel);

        if (NotifPausedDot != null)
            NotifPausedDot.Visibility = isPaused ? Visibility.Visible : Visibility.Collapsed;

        if (NotifBtn != null)
        {
            var baseLabel = Strings.T("Notifications");
            var tipText = isPaused ? $"{baseLabel} ({pauseLabel})" : baseLabel;
            NotifBtn.ToolTip = HotkeyToolTipContent.WithShortcut(tipText, KeyboardShortcuts.Notifications);
        }

        if (isPaused && !App.Settings.FloatingAlertsPausedPermanent)
        {
            if (_alertsPauseExpiryTimer == null)
            {
                _alertsPauseExpiryTimer = new DispatcherTimer(DispatcherPriority.Background)
                {
                    Interval = TimeSpan.FromSeconds(15)
                };
                _alertsPauseExpiryTimer.Tick += (_, _) =>
                {
                    if (!App.Settings.IsFloatingAlertsPaused())
                    {
                        _alertsPauseExpiryTimer.Stop();
                        FloatingAlertsController.Resume();
                    }
                    else
                    {
                        UpdateNotifPauseIndicator();
                    }
                };
            }
            if (!_alertsPauseExpiryTimer.IsEnabled)
                _alertsPauseExpiryTimer.Start();
        }
        else
        {
            _alertsPauseExpiryTimer?.Stop();
        }
    }

    private int _lastNotifCount;
    private void UpdateNotifBadge()
    {
        UpdateAvailableButtonState();
        if (NotifBadge == null || NotifBadgeText == null) return;
        var count = _notifications.UnreadCount;
        if (count <= 0)
        {
            NotifBadge.Visibility = Visibility.Collapsed;
            _lastNotifCount = 0;
            return;
        }
        NotifBadgeText.Text = count > 99 ? "99+" : count.ToString();
        NotifBadge.Visibility = Visibility.Visible;
        if (count > _lastNotifCount)
        {
            TriggerNotifPulse();
        }
        _lastNotifCount = count;
    }

    private void TriggerNotifPulse()
    {
        if (NotifBadge != null)
        {
            var scale = new ScaleTransform(1.0, 1.0);
            NotifBadge.RenderTransformOrigin = new System.Windows.Point(0.5, 0.5);
            NotifBadge.RenderTransform = scale;

            var anim = new DoubleAnimationUsingKeyFrames
            {
                Duration = TimeSpan.FromMilliseconds(650),
                KeyFrames = new DoubleKeyFrameCollection
                {
                    new EasingDoubleKeyFrame(1.0, KeyTime.FromTimeSpan(TimeSpan.Zero)),
                    new EasingDoubleKeyFrame(1.35, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(220)), new QuadraticEase { EasingMode = EasingMode.EaseOut }),
                    new EasingDoubleKeyFrame(0.92, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(420)), new QuadraticEase { EasingMode = EasingMode.EaseInOut }),
                    new EasingDoubleKeyFrame(1.0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(650)), new QuadraticEase { EasingMode = EasingMode.EaseOut }),
                }
            };
            scale.BeginAnimation(ScaleTransform.ScaleXProperty, anim);
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, anim);
        }

        if (NotifBellPath != null)
        {
            var rotate = new RotateTransform(0);
            NotifBellPath.RenderTransformOrigin = new System.Windows.Point(0.5, 0.15);
            NotifBellPath.RenderTransform = rotate;

            var swingAnim = new DoubleAnimationUsingKeyFrames
            {
                Duration = TimeSpan.FromMilliseconds(650),
                KeyFrames = new DoubleKeyFrameCollection
                {
                    new EasingDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.Zero)),
                    new EasingDoubleKeyFrame(-12, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(120)), new QuadraticEase { EasingMode = EasingMode.EaseOut }),
                    new EasingDoubleKeyFrame(10, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(260)), new QuadraticEase { EasingMode = EasingMode.EaseInOut }),
                    new EasingDoubleKeyFrame(-6, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(390)), new QuadraticEase { EasingMode = EasingMode.EaseInOut }),
                    new EasingDoubleKeyFrame(3, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(510)), new QuadraticEase { EasingMode = EasingMode.EaseInOut }),
                    new EasingDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(650)), new QuadraticEase { EasingMode = EasingMode.EaseOut }),
                }
            };
            rotate.BeginAnimation(RotateTransform.AngleProperty, swingAnim);
        }
    }

    private void CleanPendingDecisionNotifications()
    {
        // Pending items are only meaningful while the app still has no verdict.
        foreach (var pending in _notifications.All.Where(n => n.Kind == AppNotificationKind.PendingDecision).ToList())
        {
            if (string.IsNullOrWhiteSpace(pending.AppPath)) continue;
            if (_svc.Store.TryGet(pending.AppPath, out _) || _svc.TryGetSession(pending.AppPath, 0, out _))
                _notifications.Remove(pending.Id);
        }
    }

    public void ShowNotifications()
    {
        ShowMainWindow();
        SelectTab(MainTab.Notifications);
    }

    private void Notifications_Click(object sender, RoutedEventArgs e)
    {
        if (sender == NotifBtn && CurrentTab == MainTab.Notifications)
        {
            SelectTab(_previousTab);
            return;
        }
        ShowNotifications();
    }

    private void UpdateAvailableButtonState()
    {
        bool hasUpdate = _activeUpdateResult is { IsUpdateAvailable: true } ||
                         _notifications.All.Any(n => n.Kind == AppNotificationKind.UpdateAvailable);

        if (UpdateAvailableBtn == null) return;

        // The control owns its label, tooltip, accessible name and hover zoom, exactly like the
        // one CyberManager uses; the window only hands it the pending version.
        var versionLabel = hasUpdate ? _activeUpdateResult?.LatestVersionLabel : null;
        if (hasUpdate && string.IsNullOrEmpty(versionLabel))
        {
            var n = _notifications.All.FirstOrDefault(x => x.Kind == AppNotificationKind.UpdateAvailable);
            versionLabel = n?.Detail;
        }
        UpdateAvailableBtn.SetUpdate(hasUpdate ? versionLabel : null);
    }

    private void UpdateAvailableBtn_UpdateRequested(object? sender, EventArgs e) => OpenUpdateFromNotification();

    private string _sortBy = "DisplayName";
    private bool _sortAsc = true;

    private void OnGeoUpdated() => Task.Run(() =>
    {
        ConnectionLogGeo.Resolve(ConnectionLogReader.Refresh(), force: true);
        Dispatcher.BeginInvoke(() => RefreshRules(SearchBox?.Text));
    });

    private int _refreshGeneration;
    private DispatcherTimer? _refreshRulesDebounceTimer;
    private string? _pendingFilter;
    private string? _countryFilter;

    internal void RefreshRules(string? filter = null)
    {
        _pendingFilter = filter ?? SearchBox?.Text;
        if (_refreshRulesDebounceTimer == null)
        {
            _refreshRulesDebounceTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(40) };
            _refreshRulesDebounceTimer.Tick += (_, _) =>
            {
                _refreshRulesDebounceTimer.Stop();
                _ = ExecuteRefreshRulesAsync(_pendingFilter);
            };
        }
        _refreshRulesDebounceTimer.Stop();
        _refreshRulesDebounceTimer.Start();
    }

    private void ExecuteRefreshRules(string? filter = null) => _ = ExecuteRefreshRulesAsync(filter);

    private async Task ExecuteRefreshRulesAsync(string? filter = null)
    {
        int gen = Interlocked.Increment(ref _refreshGeneration);

        bool isInitialLoad = (BlockedGrid.ItemsSource == null && AllowedGrid.ItemsSource == null);
        if (isInitialLoad)
        {
            if (RulesLoadingOverlay != null) RulesLoadingOverlay.Visibility = Visibility.Visible;
            if (AllowedSectionBorder != null) AllowedSectionBorder.Visibility = Visibility.Collapsed;
            if (BlockedSectionBorder != null) BlockedSectionBorder.Visibility = Visibility.Collapsed;
        }

        if (RulesLoadingBar != null)
        {
            RulesLoadingBar.Visibility = Visibility.Visible;
        }

        var storeRules = _svc.Store.All.ToList();
        _all = storeRules;

        var sortBy = _sortBy;
        var sortAsc = _sortAsc;
        var countryFilter = _countryFilter;
        var lastRemoteDict = new Dictionary<string, string>(_lastRemoteByApp, StringComparer.OrdinalIgnoreCase);
        var recentCountriesDict = new Dictionary<string, List<string>>(_recentCountriesByApp.Count, StringComparer.OrdinalIgnoreCase);
        foreach (var kvp in _recentCountriesByApp)
        {
            recentCountriesDict[kvp.Key] = new List<string>(kvp.Value);
        }

        try
        {
            var (blockedRows, allowedRows) = await Task.Run(() =>
            {
                var last = LastRemoteByApp();
                foreach (var entry in lastRemoteDict)
                {
                    if (last.TryGetValue(entry.Key, out var existingIp))
                    {
                        var existingGeo = GeoCountry.Lookup(existingIp);
                        var newGeo = GeoCountry.Lookup(entry.Value);
                        if (existingGeo.HasCountry && !newGeo.HasCountry)
                            continue;
                    }
                    last[entry.Key] = entry.Value;
                }

                var q = string.IsNullOrWhiteSpace(filter)
                    ? storeRules
                    : storeRules.Where(r => r.DisplayName.Contains(filter, StringComparison.OrdinalIgnoreCase) ||
                                            r.AppPath.Contains(filter, StringComparison.OrdinalIgnoreCase)).ToList();

                if (!string.IsNullOrEmpty(countryFilter))
                {
                    q = q.Where(r => MatchesCountryFilter(r, countryFilter, last, recentCountriesDict)).ToList();
                }

                static bool MatchesCountryFilter(AppRule r, string targetIso, Dictionary<string, string> lastIps, Dictionary<string, List<string>> recents)
                {
                    var norm = AppRule.Normalize(r.AppPath);
                    if (recents.TryGetValue(norm, out var rList) && rList.Any(c => string.Equals(c, targetIso, StringComparison.OrdinalIgnoreCase)))
                        return true;

                    string? ip = null;
                    if (!lastIps.TryGetValue(r.AppPath, out ip))
                    {
                        var fn = Path.GetFileName(r.AppPath);
                        if (!string.IsNullOrEmpty(fn)) lastIps.TryGetValue(fn, out ip);
                    }
                    var geo = GeoCountry.Lookup(ip);
                    if (geo.HasCountry && string.Equals(geo.Iso2, targetIso, StringComparison.OrdinalIgnoreCase))
                        return true;

                    var activity = ProcessTrafficTracker.Instance.GetActivity(r.AppPath, r.Verdict);
                    var ep = activity.LastEndpoint ?? activity.LastBlockedEndpoint;
                    if (!string.IsNullOrEmpty(ep))
                    {
                        var liveIp = NetworkEndpoint.ExtractAddress(ep);
                        var liveGeo = GeoCountry.Lookup(liveIp);
                        if (liveGeo.HasCountry && string.Equals(liveGeo.Iso2, targetIso, StringComparison.OrdinalIgnoreCase))
                            return true;
                    }

                    return false;
                }

                // Prewarm icon cache in background thread so UI binding never blocks on disk/shell I/O
                PathToIconConverter.Prewarm(q.Select(r => r.AppPath));

                static int GetSearchRank(AppRule r, string searchTerm)
                {
                    var name = r.DisplayName;
                    var exeName = Path.GetFileName(r.AppPath);

                    if (string.Equals(name, searchTerm, StringComparison.OrdinalIgnoreCase))
                        return 0; // Exact match on DisplayName
                    if (!string.IsNullOrEmpty(exeName) && string.Equals(exeName, searchTerm, StringComparison.OrdinalIgnoreCase))
                        return 1; // Exact match on executable filename
                    if (name.StartsWith(searchTerm, StringComparison.OrdinalIgnoreCase))
                        return 2; // DisplayName starts with search term
                    if (!string.IsNullOrEmpty(exeName) && exeName.StartsWith(searchTerm, StringComparison.OrdinalIgnoreCase))
                        return 3; // Executable filename starts with search term
                    if (name.Contains(searchTerm, StringComparison.OrdinalIgnoreCase))
                        return 4; // DisplayName contains search term
                    if (!string.IsNullOrEmpty(exeName) && exeName.Contains(searchTerm, StringComparison.OrdinalIgnoreCase))
                        return 5; // Executable filename contains search term

                    return 6; // Path / folder match only
                }

                var searchFilter = filter?.Trim();
                var hasSearchFilter = !string.IsNullOrEmpty(searchFilter);

                IEnumerable<AppRule> SortRules(IEnumerable<AppRule> items)
                {
                    if (hasSearchFilter)
                    {
                        if (sortBy is "Activity" or "IsActiveTraffic" or "ActivityLevel" or "Bandwidth")
                        {
                            return sortAsc
                                ? items.OrderBy(r => GetSearchRank(r, searchFilter!))
                                       .ThenByDescending(r => ProcessTrafficTracker.Instance.GetActivity(r.AppPath, r.Verdict).TotalBps)
                                       .ThenByDescending(r => (int)ProcessTrafficTracker.Instance.GetActivity(r.AppPath, r.Verdict).Level)
                                       .ThenBy(r => r.DisplayName)
                                : items.OrderBy(r => GetSearchRank(r, searchFilter!))
                                       .ThenBy(r => ProcessTrafficTracker.Instance.GetActivity(r.AppPath, r.Verdict).TotalBps)
                                       .ThenBy(r => (int)ProcessTrafficTracker.Instance.GetActivity(r.AppPath, r.Verdict).Level)
                                       .ThenBy(r => r.DisplayName);
                        }

                        Func<AppRule, object> searchKey = sortBy switch
                        {
                            "AppPath" => r => r.AppPath,
                            "Direction" => r => (int)r.EffectiveInboundVerdict * 2 + (int)r.EffectiveOutboundVerdict,
                            "Country" => r =>
                            {
                                string? ip = null;
                                try
                                {
                                    last.TryGetValue(AppRule.Normalize(r.AppPath), out ip);
                                    ip ??= last.GetValueOrDefault(r.AppPath);
                                }
                                catch
                                {
                                    last.TryGetValue(r.AppPath, out ip);
                                }
                                var geo = GeoCountry.Lookup(ip);
                                if (!geo.HasCountry)
                                {
                                    var activity = ProcessTrafficTracker.Instance.GetActivity(r.AppPath, r.Verdict);
                                    var ep = activity.LastEndpoint ?? activity.LastBlockedEndpoint;
                                    if (!string.IsNullOrEmpty(ep))
                                    {
                                        var liveIp = NetworkEndpoint.ExtractAddress(ep);
                                        var liveGeo = GeoCountry.Lookup(liveIp);
                                        if (liveGeo.HasCountry) geo = liveGeo;
                                    }
                                }
                                return CountryDisplay.Label(geo);
                            },
                            _ => r => r.DisplayName
                        };

                        return sortAsc
                            ? items.OrderBy(r => GetSearchRank(r, searchFilter!)).ThenBy(searchKey)
                            : items.OrderBy(r => GetSearchRank(r, searchFilter!)).ThenByDescending(searchKey);
                    }

                    if (sortBy is "Activity" or "IsActiveTraffic" or "ActivityLevel" or "Bandwidth")
                    {
                        return sortAsc
                            ? items.OrderByDescending(r => ProcessTrafficTracker.Instance.GetActivity(r.AppPath, r.Verdict).TotalBps)
                                   .ThenByDescending(r => (int)ProcessTrafficTracker.Instance.GetActivity(r.AppPath, r.Verdict).Level)
                                   .ThenByDescending(r => ProcessTrafficTracker.Instance.GetActivity(r.AppPath, r.Verdict).ActiveSockets)
                                   .ThenBy(r => r.DisplayName)
                            : items.OrderBy(r => ProcessTrafficTracker.Instance.GetActivity(r.AppPath, r.Verdict).TotalBps)
                                   .ThenBy(r => (int)ProcessTrafficTracker.Instance.GetActivity(r.AppPath, r.Verdict).Level)
                                   .ThenBy(r => r.DisplayName);
                    }

                    Func<AppRule, object> key = sortBy switch
                    {
                        "AppPath" => r => r.AppPath,
                        "Direction" => r => (int)r.EffectiveInboundVerdict * 2 + (int)r.EffectiveOutboundVerdict,
                        "Country" => r =>
                        {
                            string? ip = null;
                            try
                            {
                                last.TryGetValue(AppRule.Normalize(r.AppPath), out ip);
                                ip ??= last.GetValueOrDefault(r.AppPath);
                            }
                            catch
                            {
                                last.TryGetValue(r.AppPath, out ip);
                            }
                            var geo = GeoCountry.Lookup(ip);
                            if (!geo.HasCountry)
                            {
                                var activity = ProcessTrafficTracker.Instance.GetActivity(r.AppPath, r.Verdict);
                                var ep = activity.LastEndpoint ?? activity.LastBlockedEndpoint;
                                if (!string.IsNullOrEmpty(ep))
                                {
                                    var liveIp = NetworkEndpoint.ExtractAddress(ep);
                                    var liveGeo = GeoCountry.Lookup(liveIp);
                                    if (liveGeo.HasCountry) geo = liveGeo;
                                }
                            }
                            return CountryDisplay.Label(geo);
                        },
                        _ => r => r.DisplayName
                    };
                    return sortAsc ? items.OrderBy(key) : items.OrderByDescending(key);
                }

                var blocked = SortRules(q.Where(r => r.Verdict == Verdict.Block)).Select(r => ToRow(r, last)).ToList();
                var allowed = SortRules(q.Where(r => r.Verdict == Verdict.Allow)).Select(r => ToRow(r, last)).ToList();
                return (blocked, allowed);
            });

            if (gen != _refreshGeneration) return;

            BlockedGrid.ItemsSource = blockedRows;
            AllowedGrid.ItemsSource = allowedRows;
            UpdateExpanderHeaders();

            if (CountryFilterChip != null && CountryFilterChipText != null)
            {
                if (!string.IsNullOrEmpty(countryFilter))
                {
                    CountryFilterChip.Visibility = Visibility.Visible;
                    CountryFilterChipText.Text = countryFilter.ToUpperInvariant();
                    CountryFilterChip.ToolTip = string.Format(Strings.T("CountryFilterActive"), countryFilter.ToUpperInvariant()) + " · " + Strings.T("ClearCountryFilterHint");
                }
                else
                {
                    CountryFilterChip.Visibility = Visibility.Collapsed;
                }
            }

            int matchCount = blockedRows.Count + allowedRows.Count;
            if (string.IsNullOrWhiteSpace(filter) && string.IsNullOrEmpty(countryFilter))
            {
                if (SearchMatchBadge != null) SearchMatchBadge.Visibility = Visibility.Collapsed;
            }
            else
            {
                if (SearchMatchBadge != null && SearchMatchText != null)
                {
                    SearchMatchBadge.Visibility = Visibility.Visible;
                    SearchMatchText.Text = matchCount == 1
                        ? string.Format(Strings.T("SearchMatchSingle"), matchCount)
                        : string.Format(Strings.T("SearchMatchPlural"), matchCount);
                }
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"ExecuteRefreshRulesAsync error: {ex}");
        }
        finally
        {
            if (gen == _refreshGeneration)
            {
                if (RulesLoadingBar != null) RulesLoadingBar.Visibility = Visibility.Collapsed;
                if (RulesLoadingOverlay != null) RulesLoadingOverlay.Visibility = Visibility.Collapsed;
                if (AllowedSectionBorder != null) AllowedSectionBorder.Visibility = Visibility.Visible;
                if (BlockedSectionBorder != null) BlockedSectionBorder.Visibility = Visibility.Visible;
                if (AllowedExpander != null) AllowedExpander.IsExpanded = App.Settings.AllowedRulesExpanded;
                if (BlockedExpander != null) BlockedExpander.IsExpanded = App.Settings.BlockedRulesExpanded;
                UpdateExpanderRowHeights();
            }
        }
    }

    private void UpdateExpanderHeaders()
    {
        if (AllowedExpander != null)
            AllowedExpander.Header = Strings.T("AllowedHeader", _all.Count(r => r.Verdict == Verdict.Allow));
        if (BlockedExpander != null)
            BlockedExpander.Header = Strings.T("BlockedHeader", _all.Count(r => r.Verdict == Verdict.Block));
    }

    private void RememberLastRemote(ConnectionEvent ev, bool isBlocked = false)
    {
        if (string.IsNullOrWhiteSpace(ev.RemoteAddress) ||
            !System.Net.IPAddress.TryParse(ev.RemoteAddress, out _))
            return;

        try
        {
            var normKey = AppRule.Normalize(ev.AppPath);
            var newGeo = GeoCountry.Lookup(ev.RemoteAddress);

            // Prioritize public external country IPs: do not overwrite a known country IP with a local/private IP
            if (_lastRemoteByApp.TryGetValue(normKey, out var existingIp))
            {
                var existingGeo = GeoCountry.Lookup(existingIp);
                if (existingGeo.HasCountry && !newGeo.HasCountry)
                {
                    ProcessTrafficTracker.Instance.RecordActivity(ev.AppPath, ev.RemoteAddress, ev.RemotePort, isBlocked);
                    return;
                }
            }

            _lastRemoteByApp[normKey] = ev.RemoteAddress;
        }
        catch
        {
            _lastRemoteByApp[ev.AppPath] = ev.RemoteAddress;
        }

        ProcessTrafficTracker.Instance.RecordActivity(ev.AppPath, ev.RemoteAddress, ev.RemotePort, isBlocked);
        var resolvedGeo = GeoCountry.Lookup(ev.RemoteAddress);
        if (resolvedGeo.HasCountry && !string.IsNullOrEmpty(resolvedGeo.Iso2))
        {
            var appKey = AppRule.Normalize(ev.AppPath);
            if (!_recentCountriesByApp.TryGetValue(appKey, out var cList))
            {
                cList = new List<string>();
                _recentCountriesByApp[appKey] = cList;
            }
            cList.RemoveAll(c => string.Equals(c, resolvedGeo.Iso2, StringComparison.OrdinalIgnoreCase));
            cList.Insert(0, resolvedGeo.Iso2);
            if (cList.Count > 3) cList.RemoveRange(3, cList.Count - 3);

            UpdateRowGeoIfMatching(AllowedGrid, ev.AppPath, resolvedGeo, cList);
            UpdateRowGeoIfMatching(BlockedGrid, ev.AppPath, resolvedGeo, cList);
        }
        else if (resolvedGeo.HasCountry)
        {
            UpdateRowGeoIfMatching(AllowedGrid, ev.AppPath, resolvedGeo, null);
            UpdateRowGeoIfMatching(BlockedGrid, ev.AppPath, resolvedGeo, null);
        }
    }

    private static void UpdateRowGeoIfMatching(System.Windows.Controls.DataGrid? grid, string appPath, GeoResult geo, IReadOnlyList<string>? recent)
    {
        if (grid?.ItemsSource is IEnumerable<AppRuleRow> rows)
        {
            var norm = AppRule.Normalize(appPath);
            foreach (var r in rows)
            {
                if (string.Equals(r.AppPath, appPath, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(AppRule.Normalize(r.AppPath), norm, StringComparison.OrdinalIgnoreCase))
                {
                    r.UpdateGeo(geo, recent);
                    break;
                }
            }
        }
    }

    private AppRuleRow ToRow(AppRule rule, Dictionary<string, string> last)
    {
        string? ip = null;
        if (!last.TryGetValue(rule.AppPath, out ip))
        {
            var fileName = Path.GetFileName(rule.AppPath);
            if (!string.IsNullOrEmpty(fileName))
            {
                last.TryGetValue(fileName, out ip);
            }
        }

        var geo = GeoCountry.Lookup(ip);
        if (!geo.HasCountry)
        {
            // If stored IP is local or unknown, check if live activity has a public internet destination
            var activity = ProcessTrafficTracker.Instance.GetActivity(rule.AppPath, rule.Verdict);
            var liveEp = activity.LastEndpoint ?? activity.LastBlockedEndpoint;
            if (!string.IsNullOrEmpty(liveEp))
            {
                var liveIp = NetworkEndpoint.ExtractAddress(liveEp);
                var liveGeo = GeoCountry.Lookup(liveIp);
                if (liveGeo.HasCountry)
                {
                    geo = liveGeo;
                }
            }
        }

        var norm = AppRule.Normalize(rule.AppPath);
        _recentCountriesByApp.TryGetValue(norm, out var recentList);
        var isFilterActive = !string.IsNullOrEmpty(_countryFilter) &&
            ((geo.HasCountry && string.Equals(_countryFilter, geo.Iso2, StringComparison.OrdinalIgnoreCase)) ||
             (recentList != null && recentList.Any(c => string.Equals(c, _countryFilter, StringComparison.OrdinalIgnoreCase))));

        var row = new AppRuleRow
        {
            Rule = rule,
            Geo = geo,
            IsCountryFilterActive = isFilterActive,
            RecentCountries = recentList != null ? recentList.ToArray() : (geo.HasCountry && !string.IsNullOrEmpty(geo.Iso2) ? [geo.Iso2] : null)
        };
        row.UpdateActivity(ProcessTrafficTracker.Instance);
        return row;
    }

    private void InvalidateAllTooltips()
    {
        if (AllowedGrid?.ItemsSource is IEnumerable<AppRuleRow> allowed)
            foreach (var r in allowed) r.InvalidateTooltip();
        if (BlockedGrid?.ItemsSource is IEnumerable<AppRuleRow> blocked)
            foreach (var r in blocked) r.InvalidateTooltip();
    }

    private bool CanDispatchActivityUpdate =>
        _isWindowForeground && _currentTabOrdinal == (int)MainTab.Firewall;

    private bool IsActivityGridVisible =>
        IsVisible && WindowState != WindowState.Minimized && CurrentTab == MainTab.Firewall;

    private bool IsFirewallTelemetryVisible =>
        IsActivityGridVisible && !RenderStabilityManager.Instance.IsRenderPaused;

    /// <summary>
    /// True while one of the rules grids owns the keyboard focus. The window
    /// sees the key first, so this is what lets Space reach the grid and toggle
    /// the focused rule instead of pausing the chart. Both Space and P are
    /// checked: the grid reserves the pair, so leaving P to the chart would make
    /// two neighbouring keys do different things inside the same list.
    /// </summary>
    /// <summary>
    /// Whether this process holds the administrator token the firewall engine
    /// needs. Read once: an elevated process cannot drop the role at runtime.
    /// </summary>
    internal static bool IsElevated { get; } =
        new System.Security.Principal.WindowsPrincipal(System.Security.Principal.WindowsIdentity.GetCurrent())
            .IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);

    private bool IsRulesGridFocused() =>
        (AllowedGrid?.IsKeyboardFocusWithin == true) || (BlockedGrid?.IsKeyboardFocusWithin == true);

    /// <summary>
    /// Whether Space or P should pause the live chart. Kept pure so the rule can
    /// be pinned without building the window: a text field, the rules grid and
    /// any focused control that owns the key keep it, and the window handler
    /// runs before all of them.
    /// </summary>
    internal static bool ShouldToggleChartPause(Key key, ModifierKeys modifiers, bool isTextField, bool isRulesGrid, bool focusedControlOwnsKey) =>
        (key is Key.Space or Key.P) &&
        modifiers == ModifierKeys.None &&
        !isTextField &&
        !isRulesGrid &&
        !focusedControlOwnsKey;

    /// <summary>
    /// Whether the focused element uses Space (button activation) or P
    /// (drop-down type-ahead) itself. The window preview handler sees the key
    /// first, so it has to step aside for these controls.
    /// </summary>
    internal static bool FocusedControlOwnsPauseKey(object? focusedElement) =>
        focusedElement is System.Windows.Controls.Primitives.ButtonBase
            or System.Windows.Controls.ComboBox
            or System.Windows.Controls.ComboBoxItem
            or System.Windows.Controls.ListBoxItem;

    internal void OnActivityUpdated()
    {
        if (!Dispatcher.CheckAccess())
        {
            if (!CanDispatchActivityUpdate) return;
            Dispatcher.BeginInvoke(() =>
            {
                if (IsActivityGridVisible) OnActivityUpdated();
            });
            return;
        }

        if (!IsActivityGridVisible) return;

        if (AllowedGrid.ItemsSource is IEnumerable<AppRuleRow> allowedRows)
        {
            foreach (var row in allowedRows)
            {
                row.UpdateActivity(ProcessTrafficTracker.Instance);
            }
        }

        if (BlockedGrid.ItemsSource is IEnumerable<AppRuleRow> blockedRows)
        {
            foreach (var row in blockedRows)
            {
                row.UpdateActivity(ProcessTrafficTracker.Instance);
            }
        }
    }

    private void OnAppIconChanged(string appPath)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(() => OnAppIconChanged(appPath));
            return;
        }

        if (AllowedGrid.ItemsSource is IEnumerable<AppRuleRow> allowedRows)
        {
            foreach (var row in allowedRows)
            {
                if (string.Equals(row.AppPath, appPath, StringComparison.OrdinalIgnoreCase))
                {
                    row.RefreshIcon();
                }
            }
        }

        if (BlockedGrid.ItemsSource is IEnumerable<AppRuleRow> blockedRows)
        {
            foreach (var row in blockedRows)
            {
                if (string.Equals(row.AppPath, appPath, StringComparison.OrdinalIgnoreCase))
                {
                    row.RefreshIcon();
                }
            }
        }
    }

    private static Dictionary<string, string> LastRemoteByApp()
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            var entries = ConnectionLogReader.Refresh();
            ConnectionLogGeo.Resolve(entries);

            foreach (var entry in entries)
            {
                try
                {
                    if (string.IsNullOrEmpty(entry.RemoteAddress)) continue;
                    var key = entry.AppPath;
                    if (string.IsNullOrEmpty(key)) continue;

                    var newGeo = entry.Geo.HasCountry ? entry.Geo : GeoCountry.Lookup(entry.RemoteAddress);
                    if (map.TryGetValue(key, out var existingIp))
                    {
                        var existingGeo = GeoCountry.Lookup(existingIp);
                        if (existingGeo.HasCountry && !newGeo.HasCountry)
                            continue;
                    }

                    map[key] = entry.RemoteAddress;

                    var fileName = Path.GetFileName(key);
                    if (!string.IsNullOrEmpty(fileName))
                    {
                        if (!map.TryGetValue(fileName, out var existingFnIp) || !GeoCountry.Lookup(existingFnIp).HasCountry)
                        {
                            map[fileName] = entry.RemoteAddress;
                        }
                    }
                }
                catch { }
            }
        }
        catch { }
        return map;
    }

    /// <summary>
    /// Retries to take over the engine while the Windows service still owns it.
    /// The service steps aside as soon as it detects this window, so the takeover
    /// normally succeeds within a few seconds.
    /// </summary>
    private void StartOwnershipRetry()
    {
        _ = Task.Run(async () =>
        {
            for (var attempt = 0; attempt < 30; attempt++)
            {
                await Task.Delay(TimeSpan.FromSeconds(2));

                if (!App.Settings.FirewallEnabled) return;
                if (_svc.Enable(App.Settings.FirewallMode))
                {
                    _ = Dispatcher.BeginInvoke(() =>
                    {
                        RefreshRules();
                        UpdateStatus();
                    });
                    return;
                }
            }
        });
    }

    /// <summary>Index of each mode in the mode selector, kept apart from the enum values.</summary>
    private const int ModeIndexAsk = 0;
    private const int ModeIndexBlockAll = 1;
    private const int ModeIndexKillswitch = 2;

    private static FirewallMode ModeFromIndex(int index) => index switch
    {
        ModeIndexBlockAll => FirewallMode.BlockAll,
        ModeIndexKillswitch => FirewallMode.Killswitch,
        _ => FirewallMode.Ask
    };

    private static int IndexFromMode(FirewallMode mode) => mode switch
    {
        FirewallMode.BlockAll => ModeIndexBlockAll,
        FirewallMode.Killswitch => ModeIndexKillswitch,
        _ => ModeIndexAsk
    };

    /// <summary>
    /// Warns the user when the firewall policy could not be restored the last time
    /// CyberWall closed. Without this warning the host can stay without connectivity
    /// and the cause is not obvious.
    /// </summary>
    private void WarnAboutFailedPolicyRestore()
    {
        if (!App.Settings.PolicyRestoreFailed) return;

        App.Settings.PolicyRestoreFailed = false;
        App.Settings.Save();

        ConfirmDialog.Show(
            this,
            Strings.T("ProtectionRestoreFailedTitle"),
            Strings.T("ProtectionRestoreFailedDesc"),
            Strings.T("Ok"),
            string.Empty,
            ConfirmIconType.Warning);
    }

    /// <summary>
    /// Keeps the elevation explanation in the expanded status details on every refresh.
    /// </summary>
    internal static string ComposeStatusLine(string status, bool elevated) =>
        elevated ? status : status + "  ⚠️ " + Strings.T("RunAsAdminHint");

    internal ProtectionState CurrentProtectionState => ProtectionStateResolver.Resolve(
        _isEnabling, _svc.OwnedByAnotherHost, _svc.IsMasterOn, _svc.Wfp.IsRealBlock);

    /// <summary>
    /// Brush key for the taskbar overlay, or null when the overlay stays hidden.
    /// Healthy protection, owned here or by the service, keeps the plain app icon;
    /// every other state paints its badge.
    /// </summary>
    internal static string? TaskbarOverlayBrushKey(ProtectionState state) =>
        state is ProtectionState.Active or ProtectionState.ServiceManaged
            ? null
            : ProtectionStatusView.BrushKeyFor(state);

    /// <summary>
    /// Paints the protection state on the taskbar button. Windows shows an overlay there, so
    /// a minimized window still reports whether the firewall is enforcing the policy. The
    /// overlay is cleared while protection is healthy to keep the plain app icon.
    /// </summary>
    internal void UpdateTaskbarOverlay(ProtectionState state)
    {
        try
        {
            ApplyTaskbarOverlay(state, ref _taskbarInfo, info => TaskbarItemInfo = info);
        }
        catch { }
    }

    internal static void ApplyTaskbarOverlay(
        ProtectionState state,
        ref System.Windows.Shell.TaskbarItemInfo? taskbarInfo,
        Action<System.Windows.Shell.TaskbarItemInfo> attach)
    {
        var brushKey = TaskbarOverlayBrushKey(state);
        if (brushKey is null)
        {
            if (taskbarInfo != null) taskbarInfo.Overlay = null;
            return;
        }

        if (taskbarInfo == null)
        {
            taskbarInfo = new System.Windows.Shell.TaskbarItemInfo();
            attach(taskbarInfo);
        }
        taskbarInfo.Overlay = AppIconHelper.CreateStateBadgeImageSource(brushKey);
    }

    private void UpdateStatus()
    {
        _updatingStatus = true;
        try
        {
            ProtectionStatusPanel.ApplyPresentation(ProtectionStatusView.Resolve(
                _isEnabling, _svc.OwnedByAnotherHost, _svc.IsMasterOn, _svc.Wfp.IsRealBlock, IsElevated, _svc.Mode));
            if (_isEnabling)
            {
                MasterToggle.IsChecked = true;
                MasterToggle.IsEnabled = false;
                ModeBox.IsEnabled = false;
                StopStatusDotAnimation();
                _trafficWidget?.SetFirewallState(CurrentProtectionState, App.Settings.FirewallMode);
                _tray?.UpdateState();
                return;
            }

            MasterToggle.IsEnabled = true;

            if (_svc.OwnedByAnotherHost)
            {
                // The Windows service owns the engine, this instance must not touch the firewall.
                MasterToggle.IsChecked = false;
                MasterToggle.IsEnabled = false;
                ModeBox.IsEnabled = false;
                // The service does enforce the policy, so the traffic surfaces must report
                // protection as active: traffic keeps flowing and speeds are real.
                _trafficWidget?.SetFirewallState(CurrentProtectionState, _svc.Mode);
                _tray?.UpdateState();
                return;
            }

            var on = _svc.IsMasterOn;
            MasterToggle.IsChecked = on;
            ModeBox.IsEnabled = on;
            _trafficWidget?.SetFirewallState(CurrentProtectionState, _svc.Mode);
            _tray?.UpdateState();
        }
        finally
        {
            _updatingStatus = false;
        }
    }

    internal void OnNetworkSpeedUpdated(NetworkSpeedSnapshot snapshot)
    {
        if (!Dispatcher.CheckAccess())
        {
            if (!CanDispatchActivityUpdate || RenderStabilityManager.Instance.IsRenderPaused) return;
            Dispatcher.BeginInvoke(() =>
            {
                if (IsFirewallTelemetryVisible)
                    UpdateFirewallTelemetry(snapshot);
            });
            return;
        }

        if (!IsFirewallTelemetryVisible) return;
        UpdateFirewallTelemetry(snapshot);
    }

    private void OnRenderPausedChanged(bool paused)
    {
        if (paused)
        {
            StopStatusDotAnimation();
            return;
        }

        if (IsFirewallTelemetryVisible)
        {
            UpdateFirewallTelemetry();
            OnActivityUpdated();
        }
    }

    private void OnSoftwareFallbackActivated()
    {
        if (HeroShadowBackdrop != null)
        {
            HeroShadowBackdrop.Effect = null;
        }
    }

    /// <summary>
    /// The status LED pulses only with real traffic and settled protection;
    /// while protection is still activating the dot stays steady.
    /// </summary>
    internal static bool ShouldPulseStatusDot(
        bool visible, bool minimized, bool renderPaused, bool enabling, bool masterOn, double downloadBps, double uploadBps) =>
        visible && !minimized && !renderPaused && !enabling && masterOn
        && (downloadBps > 500 || uploadBps > 500);

    private bool _isStatusDotPulsing;
    private void UpdateStatusDotAnimation(NetworkSpeedSnapshot snapshot)
    {
        if (ProtectionStatusPanel.StatusDot == null) return;
        var hasActiveTraffic = ShouldPulseStatusDot(
            IsVisible, WindowState == WindowState.Minimized, RenderStabilityManager.Instance.IsRenderPaused,
            _isEnabling, _svc.IsMasterOn, snapshot.DownloadBps, snapshot.UploadBps);

        if (hasActiveTraffic && !_isStatusDotPulsing)
        {
            _isStatusDotPulsing = true;
            var anim = new System.Windows.Media.Animation.DoubleAnimation
            {
                From = 1.0,
                To = 0.45,
                Duration = TimeSpan.FromMilliseconds(700),
                AutoReverse = true,
                RepeatBehavior = System.Windows.Media.Animation.RepeatBehavior.Forever,
                EasingFunction = new System.Windows.Media.Animation.SineEase { EasingMode = System.Windows.Media.Animation.EasingMode.EaseInOut }
            };
            ProtectionStatusPanel.StatusDot.BeginAnimation(UIElement.OpacityProperty, anim);
        }
        else if (!hasActiveTraffic && _isStatusDotPulsing)
        {
            StopStatusDotAnimation();
        }
    }

    private void StopStatusDotAnimation()
    {
        if (ProtectionStatusPanel.StatusDot == null || !_isStatusDotPulsing) return;
        _isStatusDotPulsing = false;
        ProtectionStatusPanel.StatusDot.BeginAnimation(UIElement.OpacityProperty, null);
        ProtectionStatusPanel.StatusDot.Opacity = 1.0;
    }

    private void UpdateStatusDotState()
    {
        if (!IsVisible || WindowState == WindowState.Minimized || RenderStabilityManager.Instance.IsRenderPaused)
        {
            StopStatusDotAnimation();
        }
        else if (CurrentTab == MainTab.Firewall)
        {
            UpdateFirewallTelemetry();
            OnActivityUpdated();
        }
    }

    private void UpdateFirewallTelemetry(NetworkSpeedSnapshot? snapshot = null)
    {
        snapshot ??= NetworkSpeedService.Instance.CurrentSnapshot;
        var history = NetworkSpeedService.Instance.GetHistory(_firewallTimeWindowSeconds);

        FirewallDownSpeedText.Text = NetworkSpeedService.FormatSpeed(snapshot.DownloadBps);
        FirewallUpSpeedText.Text = NetworkSpeedService.FormatSpeed(snapshot.UploadBps);

        if (!_isFirewallChartPaused)
        {
            FirewallTrafficGraph?.UpdateData(history, snapshot);
        }

        UpdateFirewallScaleText();
        UpdateStatusDotAnimation(snapshot);
    }

    private void OnPreferredAdapterChanged(string _)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(() => OnPreferredAdapterChanged(_));
            return;
        }

        var snapshot = NetworkSpeedService.Instance.CurrentSnapshot;
        FirewallTrafficGraph?.Reset(snapshot);
        UpdateFirewallTelemetry(snapshot);
    }

    private void UpdateFirewallScaleText()
    {
        double scale = FirewallTrafficGraph?.CurrentMaxScale ?? 0;
        string formatted = NetworkSpeedService.FormatSpeed(scale);
        FirewallPeakRateText.Text = $"▲ {Strings.T("ChartScaleLabel", formatted)}";
    }

    private void FirewallTimeWindow_Click(object sender, RoutedEventArgs e)
    {
        if (sender is RadioButton btn && int.TryParse(btn.Tag?.ToString(), out int seconds))
        {
            _firewallTimeWindowSeconds = seconds;
            var rangeLabel = _firewallTimeWindowSeconds switch
            {
                <= 60 => "60s",
                <= 300 => "5 min",
                _ => "10 min"
            };
            FirewallChartTitleText.Text = $"{Strings.T("TrafficTelemetryTitle")} ({rangeLabel})";
            var snapshot = NetworkSpeedService.Instance.CurrentSnapshot;
            var history = NetworkSpeedService.Instance.GetHistory(_firewallTimeWindowSeconds);
            FirewallTrafficGraph?.SwitchTimeframe(seconds, history, snapshot);
            UpdateFirewallScaleText();
        }
    }

    public void ToggleFirewallPause()
    {
        FirewallPauseChartBtn_Click(FirewallPauseChartBtn, new RoutedEventArgs());
    }

    private void FirewallPauseChartBtn_Click(object sender, RoutedEventArgs e)
    {
        _isFirewallChartPaused = !_isFirewallChartPaused;
        if (FirewallTrafficGraph != null)
        {
            FirewallTrafficGraph.IsPaused = _isFirewallChartPaused;
        }

        FirewallPauseBtnIcon.Data = _isFirewallChartPaused ? PlayGeometry : PauseGeometry;
        FirewallPauseBtnIcon.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, _isFirewallChartPaused ? "AccentBrush" : "SubTextBrush");
        HoverTip.SetText(FirewallPauseChartBtn, _isFirewallChartPaused ? Strings.T("ChartResumeTooltip") : Strings.T("ChartPauseTooltip"));
    }

    private void FirewallThroughputPill_Click(object sender, MouseButtonEventArgs e)
    {
        TopBandwidthFlyout.Toggle(FirewallThroughputPill);
    }

    private void MasterToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading || _updatingStatus || _isEnabling) return;
        if (_svc.OwnedByAnotherHost)
        {
            // Another host owns the engine, the toggle is not actionable here.
            UpdateStatus();
            return;
        }
        if (MasterToggle.IsChecked == true)
        {
            var m = ModeFromIndex(ModeBox.SelectedIndex);

            // The saved allow rules are re-created before the default-deny starts,
            // which takes a few seconds with a large rule set: the enable runs in the
            // background while the UI shows the enabling state.
            _isEnabling = true;
            UpdateStatus();
            Task.Run(() =>
            {
                _svc.Enable(m);
                _isEnabling = false;
                Dispatcher.BeginInvoke(() =>
                {
                    _notifications.PurgeObsoleteProtectionOffNotifications();
                    if (App.Settings.ToastProtectionEventsEnabled)
                    {
                        AppInfoToast.ShowToast(Strings.T("NotifProtectionOn"), Strings.T("NotifProtectionOnDesc"), appPath: null, ToastBadgeType.Success);
                    }
                    UpdateStatus();
                });
            });

            // The user's decision is persisted right away: the persisted state is the
            // intent the next start enables from, exactly like the startup flow.
            App.Settings.FirewallEnabled = true;
            App.Settings.FirewallMode = m;
            App.Settings.Save();
            return;
        }

        if (!_svc.Disable())
        {
            AppInfoToast.ShowToast(
                Strings.T("ProtectionRestoreFailedTitle"),
                Strings.T("ProtectionRestoreFailedDesc"),
                appPath: null,
                ToastBadgeType.Danger,
                bypassPause: true);
        }
        _notifications.Add(AppNotificationKind.ProtectionOff);
        if (App.Settings.ToastProtectionEventsEnabled)
        {
            AppInfoToast.ShowToast(Strings.T("NotifProtectionOffTitle"), Strings.T("NotifProtectionOffDesc"), appPath: null, ToastBadgeType.Warning);
        }
        App.Settings.FirewallEnabled = _svc.IsMasterOn;
        App.Settings.FirewallMode = _svc.Mode;
        App.Settings.Save();
        UpdateStatus();
    }

    private void ModeBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading) return;
        var m = ModeFromIndex(ModeBox.SelectedIndex);
        if (_svc.IsMasterOn)
        {
            _svc.SetMode(m);
        }
        // The chosen mode is stored even when the protection is off, so it is still
        // there when the protection is turned back on.
        App.Settings.FirewallMode = m;
        App.Settings.Save();
        UpdateStatus();
    }

    private void RulesColumnHeader_Click(object sender, MouseButtonEventArgs e)
    {
        if (sender is not FrameworkElement header || header.Tag is not string sortBy)
            return;

        if (_sortBy == sortBy)
            _sortAsc = !_sortAsc;
        else
        {
            _sortBy = sortBy;
            _sortAsc = true;
        }

        UpdateColumnHeaders();
        RefreshRules(SearchBox.Text);
        e.Handled = true;
    }

    private void UpdateColumnHeaders()
    {
        var progHdr = Strings.T("Program") + (_sortBy == "DisplayName" ? (_sortAsc ? " ▾" : " ▴") : "");
        var pathHdr = Strings.T("Path") + (_sortBy == "AppPath" ? (_sortAsc ? " ▾" : " ▴") : "");
        var actHdr = Strings.T("Action");
        var dirHdr = Strings.T("Direction") + (_sortBy == "Direction" ? (_sortAsc ? " ▾" : " ▴") : "");
        var countryHdr = Strings.T("Country") + (_sortBy == "Country" ? (_sortAsc ? " ▾" : " ▴") : "");
        var activityHdr = Strings.T("ActivityHeader") + (_sortBy is "Activity" or "IsActiveTraffic" or "Bandwidth" ? (_sortAsc ? " ▾" : " ▴") : "");

        ActivityHeaderText.Text = activityHdr;
        ProgramHeaderText.Text = progHdr;
        PathHeaderText.Text = pathHdr;
        ActionHeaderText.Text = actHdr;
        CountryHeaderText.Text = countryHdr;
        DirectionHeaderText.Text = dirHdr;
        if (AllowColState != null) AllowColState.Header = Strings.T("State");
        if (BlockColState != null) BlockColState.Header = Strings.T("State");

        if (StateHeaderBorder != null)
        {
            StateHeaderBorder.ToolTip = Strings.T("SearchRulesTooltip");
            AutomationProperties.SetName(StateHeaderBorder, Strings.T("State"));
        }

        if (SearchClearBtn != null)
        {
            SearchClearBtn.ToolTip = Strings.T("CloseSearchTooltip");
        }

        if (SearchIconBtn != null)
        {
            SearchIconBtn.ToolTip = Strings.T("RecentSearchesTooltip");
        }

        if (ActivityHeaderBorder != null)
        {
            ActivityHeaderBorder.ToolTip = Strings.T("ActivitySortTooltip");
        }

        AllowColActivity.Header = activityHdr;
        AllowColProg.Header = progHdr;
        AllowColPath.Header = pathHdr;
        AllowColAction.Header = actHdr;
        AllowColCountry.Header = countryHdr;
        AllowColDir.Header = dirHdr;

        BlockColActivity.Header = activityHdr;
        BlockColProg.Header = progHdr;
        BlockColPath.Header = pathHdr;
        BlockColAction.Header = actHdr;
        BlockColCountry.Header = countryHdr;
        BlockColDir.Header = dirHdr;
    }

    private static void ExecuteSearchOnline(AppRule r)
    {
        var exeName = Path.GetFileName(r.AppPath);
        var displayName = !string.IsNullOrWhiteSpace(r.DisplayName) ? r.DisplayName.Trim() : Path.GetFileNameWithoutExtension(r.AppPath);
        string query;
        if (string.Equals(exeName, displayName, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(Path.GetFileNameWithoutExtension(exeName), displayName, StringComparison.OrdinalIgnoreCase))
        {
            query = $"{exeName} {Path.GetFileNameWithoutExtension(exeName)}";
        }
        else
        {
            query = $"{exeName} {displayName}";
        }

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = $"https://www.google.com/search?q={Uri.EscapeDataString(query)}",
                UseShellExecute = true
            });
        }
        catch { }
    }

    private void QuickSearch_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement btn) return;
        var r = btn.Tag as AppRule ?? (btn.Tag as AppRuleRow)?.Rule;
        if (r != null) ExecuteSearchOnline(r);
    }

    private void OpenEditRule(AppRule rule, GeoResult? geo = null)
    {
        if (geo == null)
        {
            var last = LastRemoteByApp();
            foreach (var entry in _lastRemoteByApp)
                last[entry.Key] = entry.Value;
            string? ip = null;
            try { last.TryGetValue(AppRule.Normalize(rule.AppPath), out ip); } catch { }
            ip ??= last.GetValueOrDefault(rule.AppPath);
            geo = GeoCountry.Lookup(ip);
        }

        var norm = AppRule.Normalize(rule.AppPath);
        _recentCountriesByApp.TryGetValue(norm, out var recentList);
        var initialList = recentList != null ? recentList.ToArray() : (geo is { HasCountry: true, Iso2: { } iso } ? [iso] : null);
        var dlg = new EditRuleDialog(rule, geo, initialList) { Owner = this };
        if (ModalBackdrop.ShowModal(dlg, dlg.TriggerAttention, suppressBeep: false) == true)
        {
            _svc.UpdateRule(rule.AppPath, dlg.InboundVerdict, dlg.OutboundVerdict);
            RefreshRules(SearchBox.Text);
        }
    }

    private void QuickEdit_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement btn) return;
        var row = btn.Tag as AppRuleRow;
        var r = row?.Rule ?? btn.Tag as AppRule;
        if (r != null) OpenEditRule(r, row?.Geo);
    }

    private void DirectionBadge_Click(object sender, MouseButtonEventArgs e)
    {
        if (sender is not FrameworkElement elem) return;
        var row = elem.Tag as AppRuleRow;
        var r = row?.Rule ?? elem.Tag as AppRule;
        if (r != null)
        {
            e.Handled = true;
            OpenEditRule(r, row?.Geo);
        }
    }

    private void RulesGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement elem)
        {
            var row = elem.DataContext as AppRuleRow;
            var r = row?.Rule ?? elem.DataContext as AppRule;
            if (r != null)
            {
                e.Handled = true;
                OpenEditRule(r, row?.Geo);
            }
        }
    }

    private void ContextEditRule_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem item) return;
        var row = item.DataContext as AppRuleRow ?? (item.Tag as AppRuleRow);
        var r = row?.Rule ?? item.DataContext as AppRule ?? (item.Tag as AppRule);
        if (r == null && AllowedGrid.SelectedItem is AppRuleRow selRow) { row = selRow; r = selRow.Rule; }
        if (r == null && BlockedGrid.SelectedItem is AppRuleRow selBlockRow) { row = selBlockRow; r = selBlockRow.Rule; }
        if (r != null) OpenEditRule(r, row?.Geo);
    }

    private void ContextSearch_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem item) return;
        var r = item.DataContext as AppRule ?? (item.DataContext as AppRuleRow)?.Rule ?? (item.Tag as AppRule) ?? (item.Tag as AppRuleRow)?.Rule;
        if (r == null && (AllowedGrid.SelectedItem as AppRuleRow)?.Rule is { } selRow) r = selRow;
        if (r == null && (BlockedGrid.SelectedItem as AppRuleRow)?.Rule is { } selBlockRow) r = selBlockRow;
        if (r != null) ExecuteSearchOnline(r);
    }

    private System.Windows.Threading.DispatcherTimer? _copyFeedbackTimer;

    private void ShowCopyFeedback(string text)
    {
        if (CopyFeedbackPill == null || CopyFeedbackText == null) return;
        CopyFeedbackText.Text = text;
        CopyFeedbackPill.Visibility = Visibility.Visible;
        CopyFeedbackPill.BeginAnimation(UIElement.OpacityProperty, null);
        CopyFeedbackPill.Opacity = 1.0;

        if (_copyFeedbackTimer == null)
        {
            _copyFeedbackTimer = new System.Windows.Threading.DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(1800)
            };
            _copyFeedbackTimer.Tick += (_, _) =>
            {
                _copyFeedbackTimer.Stop();
                var anim = new System.Windows.Media.Animation.DoubleAnimation(1.0, 0.0, TimeSpan.FromMilliseconds(200));
                anim.Completed += (_, _) => CopyFeedbackPill.Visibility = Visibility.Collapsed;
                CopyFeedbackPill.BeginAnimation(UIElement.OpacityProperty, anim);
            };
        }
        _copyFeedbackTimer.Stop();
        _copyFeedbackTimer.Start();
    }

    private void ContextCopy_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem item) return;
        var r = item.DataContext as AppRule ?? (item.DataContext as AppRuleRow)?.Rule ?? (item.Tag as AppRule) ?? (item.Tag as AppRuleRow)?.Rule;
        if (r == null && (AllowedGrid.SelectedItem as AppRuleRow)?.Rule is { } selRow) r = selRow;
        if (r == null && (BlockedGrid.SelectedItem as AppRuleRow)?.Rule is { } selBlockRow) r = selBlockRow;
        var path = r?.AppPath;
        if (string.IsNullOrEmpty(path)) return;
        try { System.Windows.Clipboard.SetText(path); } catch { }
        var disp = path.Length > 45 ? path[..20] + "…" + path[^22..] : path;
        ShowCopyFeedback($"{Strings.T("CopiedPrefix")}: {disp}");
    }

    private void ContextCopyExeName_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem item) return;
        var r = item.DataContext as AppRule ?? (item.DataContext as AppRuleRow)?.Rule ?? (item.Tag as AppRule) ?? (item.Tag as AppRuleRow)?.Rule;
        if (r == null && (AllowedGrid.SelectedItem as AppRuleRow)?.Rule is { } selRow) r = selRow;
        if (r == null && (BlockedGrid.SelectedItem as AppRuleRow)?.Rule is { } selBlockRow) r = selBlockRow;
        var exe = System.IO.Path.GetFileName(r?.AppPath);
        if (string.IsNullOrEmpty(exe)) return;
        try { System.Windows.Clipboard.SetText(exe); } catch { }
        ShowCopyFeedback($"{Strings.T("CopiedPrefix")}: {exe}");
    }

    private void ContextFolder_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem item) return;
        var r = item.DataContext as AppRule ?? (item.DataContext as AppRuleRow)?.Rule ?? (item.Tag as AppRule) ?? (item.Tag as AppRuleRow)?.Rule;
        if (r == null && (AllowedGrid.SelectedItem as AppRuleRow)?.Rule is { } selRow) r = selRow;
        if (r == null && (BlockedGrid.SelectedItem as AppRuleRow)?.Rule is { } selBlockRow) r = selBlockRow;
        ShellFolderHelper.OpenFolderAndSelect(r?.AppPath);
    }

    private void ContextRemove_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem item) return;
        var r = item.DataContext as AppRule ?? (item.DataContext as AppRuleRow)?.Rule ?? (item.Tag as AppRule) ?? (item.Tag as AppRuleRow)?.Rule;
        if (r == null && (AllowedGrid.SelectedItem as AppRuleRow)?.Rule is { } selRow) r = selRow;
        if (r == null && (BlockedGrid.SelectedItem as AppRuleRow)?.Rule is { } selBlockRow) r = selBlockRow;
        if (r == null) return;
        var dlg = new ConfirmDialog(r.DisplayName, r.AppPath) { Owner = this };
        if (ModalBackdrop.ShowModal(dlg, dlg.TriggerAttention, suppressBeep: false) == true)
        {
            _svc.RemoveRule(r.AppPath);
            RefreshRules(SearchBox.Text);
        }
    }

    private void QuickCopy_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement btn) return;
        var r = btn.Tag as AppRule ?? (btn.Tag as AppRuleRow)?.Rule;
        var path = r?.AppPath;
        if (string.IsNullOrEmpty(path)) return;
        try
        {
            System.Windows.Clipboard.SetText(path);
        }
        catch { }
    }

    private void QuickFolder_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement btn) return;
        var r = btn.Tag as AppRule ?? (btn.Tag as AppRuleRow)?.Rule;
        ShellFolderHelper.OpenFolderAndSelect(r?.AppPath);
    }

    private void QuickRemove_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement btn) return;
        var r = btn.Tag as AppRule ?? (btn.Tag as AppRuleRow)?.Rule;
        if (r == null) return;
        var dlg = new ConfirmDialog(r.DisplayName, r.AppPath) { Owner = this };
        if (ModalBackdrop.ShowModal(dlg, dlg.TriggerAttention, suppressBeep: false) == true)
        {
            _svc.RemoveRule(r.AppPath);
            RefreshRules(SearchBox.Text);
        }
    }

    private void RuleToggle_Click(object sender, RoutedEventArgs e)
    {
        if (sender is System.Windows.Controls.CheckBox cb)
        {
            var r = cb.DataContext as AppRule ?? (cb.DataContext as AppRuleRow)?.Rule;
            if (r == null) return;
            var allow = cb.IsChecked == true;
            _svc.SetVerdict(r.AppPath, allow ? Verdict.Allow : Verdict.Block, true, null);
            RefreshRules(SearchBox.Text);
        }
    }

    public void OpenSettings()
    {
        ShowMainWindow();
        SelectTab(MainTab.Settings);
    }

    public void OpenAbout(bool checkUpdatesNow = false)
    {
        if (checkUpdatesNow && TryOpenPendingUpdate()) return;

        ShowMainWindow();
        ShowAboutDialog(checkUpdatesNow);
    }

    /// <summary>
    /// Brings the window to the front. Requests can come from the tray or the floating
    /// widget while the window is hidden, so showing it is part of every such request.
    /// </summary>
    private void ShowMainWindow()
    {
        if (WindowState == WindowState.Minimized)
            WindowState = WindowState.Normal;
        Show();
        Activate();
    }

    /// <summary>
    /// Registers a shortcut chosen in Settings. The service restores the previous combination
    /// when the new one is already owned by another application, and false is reported back.
    /// </summary>
    private bool ApplyHotkeyChange(int id, string hotkey)
    {
        if (!_hotkeys.Register(this, id, hotkey)) return false;

        if (id == GlobalHotkeyService.WidgetHotkeyId)
            App.Settings.WidgetHotkey = hotkey;
        else
            App.Settings.GlobalHotkey = hotkey;

        App.Settings.Save();
        return true;
    }

    private void OnGlobalHotkeyPressed(int id)
    {
        if (id == GlobalHotkeyService.WidgetHotkeyId)
        {
            SetTrafficWidgetVisible(_trafficWidget?.IsVisible != true);
            return;
        }

        ToggleWindowFromHotkey();
    }

    private void ToggleWindowFromHotkey()
    {
        if (IsVisible && WindowState != WindowState.Minimized)
            Hide();
        else
            ShowMainWindow();
    }

    /// <summary>Shows the window on the Traffic Monitor tab, taking it out of the tray.</summary>
    public void OpenTrafficMonitor()
    {
        ShowMainWindow();
        SelectTab(MainTab.TrafficMonitor);
    }

    private MainTab _previousTab = MainTab.Firewall;

    private void Settings_Click(object sender, RoutedEventArgs e)
    {
        if (sender == SettingsBtn && CurrentTab == MainTab.Settings)
        {
            SelectTab(_previousTab);
            return;
        }
        OpenSettings();
    }

    private void MoreBtn_Click(object sender, RoutedEventArgs e)
    {
        MenuToggleHelper.Toggle(MoreBtn);
    }

    private static void OpenExternalUrl(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch { }
    }

    private void MoreDonate_Click(object sender, RoutedEventArgs e)
        => OpenExternalUrl(HelpLinks.DonateUrl);

    private void RefreshRules_Click(object sender, RoutedEventArgs e)
        => RefreshRules(SearchBox.Text);

    private void ResetWindowSize_Click(object sender, RoutedEventArgs e)
    {
        WindowLayoutPersistence.ResetToDefault(this, App.Settings);
    }

    private async void MoreStar_Click(object sender, RoutedEventArgs e) => await GitHubStarService.StarAsync();

    private void MoreDocs_Click(object sender, RoutedEventArgs e)
        => OpenExternalUrl(HelpLinks.WikiUrl);

    private void MoreFaq_Click(object sender, RoutedEventArgs e)
        => OpenExternalUrl(HelpLinks.FaqUrl);

    private void MoreChangelog_Click(object sender, RoutedEventArgs e)
        => OpenExternalUrl(HelpLinks.ChangelogUrl);

    private void MoreIssues_Click(object sender, RoutedEventArgs e)
        => OpenExternalUrl(HelpLinks.IssuesUrl);

    private void MoreDiag_Click(object sender, RoutedEventArgs e)
        => DiagnosticReport.TryCopyToClipboard(this, App.Settings);

    private void MoreWebsite_Click(object sender, RoutedEventArgs e)
        => OpenExternalUrl(HelpLinks.WebsiteUrl);

    private void MoreTrayPin_Click(object sender, RoutedEventArgs e)
        => ShowTrayPinTip(automatic: false);

    private void MoreCheckUpdates_Click(object sender, RoutedEventArgs e)
        => OpenAbout(checkUpdatesNow: true);

    private void About_Click(object sender, RoutedEventArgs e)
    {
        OpenAbout(checkUpdatesNow: false);
    }

    private void MoreExit_Click(object sender, RoutedEventArgs e) => ExitApplication();
    
    private void OpenLog_Click(object sender, RoutedEventArgs e) => SelectTab(MainTab.ConnectionsLog);

    private void OpenStats_Click(object sender, RoutedEventArgs e) => SelectTab(MainTab.Statistics);

    private void OpenTrafficHistory_Click(object sender, RoutedEventArgs e) => SelectTab(MainTab.TrafficMonitor);

    private void WidgetBtn_Click(object sender, RoutedEventArgs e) =>
        SetTrafficWidgetVisible(_trafficWidget?.IsVisible != true);

    private void MoreWidget_Click(object sender, RoutedEventArgs e) =>
        SetTrafficWidgetVisible(_trafficWidget?.IsVisible != true);

    /// <summary>True while the floating traffic widget window is visible on screen.</summary>
    public bool IsTrafficWidgetVisible => _trafficWidget?.IsVisible == true;

    /// <summary>
    /// Computes the protection state and mode to push to the floating widget, accounting
    /// for startup enabling and external ownership by the Windows service.
    /// </summary>
    internal static (bool Active, FirewallMode Mode) ResolveWidgetFirewallState(
        bool isEnabling,
        bool ownedByAnotherHost,
        bool isMasterOn,
        FirewallMode configuredMode,
        FirewallMode serviceMode)
    {
        if (isEnabling) return (true, configuredMode);
        if (ownedByAnotherHost) return (true, serviceMode);
        return (isMasterOn, serviceMode);
    }

    /// <summary>
    /// Shows or hides the floating traffic widget and keeps the setting in sync so it comes
    /// back on the next start when it was left open.
    /// </summary>
    public void SetTrafficWidgetVisible(bool visible)
    {
        bool boundsUpdated = false;
        if (visible)
        {
            if (_trafficWidget == null)
            {
                _trafficWidget = new Dialogs.FloatingTrafficWidget();
                _trafficWidget.CloseRequested += () => SetTrafficWidgetVisible(false);
                _trafficWidget.AlwaysOnTopChanged += onTop =>
                {
                    App.Settings.TrafficWidgetAlwaysOnTop = onTop;
                    App.Settings.Save();
                };
                _trafficWidget.PositionChanged += (left, top) =>
                {
                    App.Settings.TrafficWidgetLeft = left;
                    App.Settings.TrafficWidgetTop = top;
                    App.Settings.TrafficWidgetBoundsSaved = true;
                };
                _trafficWidget.OpenTrafficMonitorRequested += OpenTrafficMonitor;
                _trafficWidget.ShowMainWindowRequested += ShowMainWindow;
                _trafficWidget.OpenKeyboardShortcutsRequested += OpenKeyboardShortcuts;
            }

            var (_, widgetMode) = ResolveWidgetFirewallState(
                _isEnabling,
                _svc.OwnedByAnotherHost,
                _svc.IsMasterOn,
                App.Settings.FirewallMode,
                _svc.Mode);
            _trafficWidget.SetFirewallState(CurrentProtectionState, widgetMode);
            _trafficWidget.Show();
        }
        else
        {
            if (_trafficWidget != null && _trafficWidget.PositionApplied)
            {
                App.Settings.TrafficWidgetLeft = _trafficWidget.Left;
                App.Settings.TrafficWidgetTop = _trafficWidget.Top;
                App.Settings.TrafficWidgetBoundsSaved = true;
                boundsUpdated = true;
            }
            _trafficWidget?.Hide();
        }

        UpdateWidgetButtonState(visible);
        if (App.Settings.TrafficWidgetVisible != visible || boundsUpdated)
        {
            App.Settings.TrafficWidgetVisible = visible;
            App.Settings.Save();
        }
    }

    private void UpdateWidgetButtonState(bool visible)
    {
        if (WidgetBtn != null)
        {
            WidgetBtn.Tag = visible ? "Active" : null;
        }
    }

    private void RulesGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (sender is System.Windows.Controls.DataGrid grid && grid.SelectedItem != null)
        {
            if (grid == AllowedGrid)
                BlockedGrid.UnselectAll();
            else if (grid == BlockedGrid)
                AllowedGrid.UnselectAll();
        }
    }

    private void Expander_StateChanged(object sender, RoutedEventArgs e)
    {
        UpdateExpanderRowHeights();
        if (_loading) return;
        if (AllowedExpander != null && BlockedExpander != null)
        {
            App.Settings.AllowedRulesExpanded = AllowedExpander.IsExpanded;
            App.Settings.BlockedRulesExpanded = BlockedExpander.IsExpanded;
            App.Settings.Save();
        }
    }

    private void UpdateExpanderRowHeights()
    {
        if (AllowedRowDef == null || BlockedRowDef == null || AllowedExpander == null || BlockedExpander == null) return;
        bool allowOpen = AllowedExpander.IsExpanded;
        bool blockOpen = BlockedExpander.IsExpanded;

        if (allowOpen && blockOpen)
        {
            AllowedRowDef.Height = new GridLength(1, GridUnitType.Star);
            BlockedRowDef.Height = new GridLength(1, GridUnitType.Star);
        }
        else if (allowOpen && !blockOpen)
        {
            AllowedRowDef.Height = new GridLength(1, GridUnitType.Star);
            BlockedRowDef.Height = GridLength.Auto;
        }
        else if (!allowOpen && blockOpen)
        {
            AllowedRowDef.Height = GridLength.Auto;
            BlockedRowDef.Height = new GridLength(1, GridUnitType.Star);
        }
        else
        {
            AllowedRowDef.Height = GridLength.Auto;
            BlockedRowDef.Height = GridLength.Auto;
        }
    }

    private void FirewallTabContent_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (RulesPathColumn == null || AllowedGrid == null || BlockedGrid == null)
            return;

        // Keep the program name and row actions usable when the restored window
        // has fewer logical pixels on a high-DPI monitor.
        var showPath = e.NewSize.Width >= 1050;
        if (showPath != (RulesPathColumn.Width.Value > 0))
        {
            RulesPathColumn.Width = showPath ? new GridLength(2.2, GridUnitType.Star) : new GridLength(0);
            RulesPathHeader.Visibility = showPath ? Visibility.Visible : Visibility.Collapsed;
            AllowColPath.Visibility = showPath ? Visibility.Visible : Visibility.Collapsed;
            BlockColPath.Visibility = showPath ? Visibility.Visible : Visibility.Collapsed;
        }

        QueueRulesColumnSync();
    }

    private void RulesColumnGrid_SizeChanged(object sender, SizeChangedEventArgs e) => QueueRulesColumnSync();

    private void QueueRulesColumnSync()
    {
        if (_rulesColumnSyncQueued)
            return;

        _rulesColumnSyncQueued = true;
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
        {
            _rulesColumnSyncQueued = false;
            if (RulesColumnGrid == null || RulesColumnGrid.ActualWidth <= 0 || AllowedGrid == null || BlockedGrid == null)
                return;

            // The pinned header owns the layout. Explicit pixel widths prevent
            // recycled DataGrid star columns from retaining a stale narrow width.
            AllowColState.Width = BlockColState.Width = new DataGridLength(RulesStateColumn.ActualWidth);
            AllowColProg.Width = BlockColProg.Width = new DataGridLength(RulesProgramColumn.ActualWidth);
            AllowColActivity.Width = BlockColActivity.Width = new DataGridLength(RulesActivityColumn.ActualWidth);
            AllowColPath.Width = BlockColPath.Width = new DataGridLength(RulesPathColumn.ActualWidth);
            AllowColAction.Width = BlockColAction.Width = new DataGridLength(RulesActionColumn.ActualWidth);
            AllowColCountry.Width = BlockColCountry.Width = new DataGridLength(RulesCountryColumn.ActualWidth);
            AllowColDir.Width = BlockColDir.Width = new DataGridLength(RulesDirectionColumn.ActualWidth);
        }));
    }

    private void MainWindow_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (TabFirewallText == null || WfpBadge == null)
            return;

        var compact = e.NewSize.Width < 980;
        var textVisibility = compact ? Visibility.Collapsed : Visibility.Visible;
        TabFirewallText.Visibility = textVisibility;
        TabTrafficText.Visibility = textVisibility;
        TabConnectionsText.Visibility = textVisibility;
        TabStatsText.Visibility = textVisibility;
        SubtitleText.Visibility = textVisibility;
        WfpBadge.Visibility = textVisibility;

        var padding = compact ? new Thickness(8, 0, 8, 0) : new Thickness(14, 0, 14, 0);
        TabFirewallBtn.Padding = padding;
        TabTrafficBtn.Padding = padding;
        TabConnectionsBtn.Padding = padding;
        TabStatsBtn.Padding = padding;

        var iconMargin = compact ? new Thickness(0) : new Thickness(0, 0, 7, 0);
        TabFirewallIconWrap.Margin = iconMargin;
        TabTrafficIconWrap.Margin = iconMargin;
        TabConnectionsIconWrap.Margin = iconMargin;
        TabStatsIconWrap.Margin = iconMargin;
    }

    private bool _isSearchClosing;

    public void OpenSearch()
    {
        if (HeaderSearchBar == null) return;
        _isSearchClosing = false;
        HeaderSearchBar.Visibility = Visibility.Visible;
        HeaderSearchBar.IsHitTestVisible = true;

        var widthAnim = new DoubleAnimation(56, 330, TimeSpan.FromMilliseconds(180))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        var opacityAnim = new DoubleAnimation(0.2, 1.0, TimeSpan.FromMilliseconds(180))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };

        HeaderSearchBar.BeginAnimation(WidthProperty, widthAnim);
        HeaderSearchBar.BeginAnimation(OpacityProperty, opacityAnim);

        SearchBox.Focus();
        SearchBox.SelectAll();
    }

    public void CloseSearch(bool clearText = true)
    {
        if (HeaderSearchBar == null || HeaderSearchBar.Visibility != Visibility.Visible || _isSearchClosing) return;

        bool filterWasActive = !string.IsNullOrEmpty(_countryFilter);
        if (clearText)
        {
            _countryFilter = null;
            if (!string.IsNullOrEmpty(SearchBox.Text))
            {
                SearchBox.Text = "";
            }
            else if (filterWasActive)
            {
                RefreshRules();
            }
        }

        if (CountryFilterChip != null) CountryFilterChip.Visibility = Visibility.Collapsed;
        if (SearchMatchBadge != null) SearchMatchBadge.Visibility = Visibility.Collapsed;

        _isSearchClosing = true;
        HeaderSearchBar.IsHitTestVisible = false;

        var currentWidth = HeaderSearchBar.ActualWidth > 0 ? HeaderSearchBar.ActualWidth : 330;
        var widthAnim = new DoubleAnimation(currentWidth, 56, TimeSpan.FromMilliseconds(140))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
        };
        var opacityAnim = new DoubleAnimation(HeaderSearchBar.Opacity, 0.0, TimeSpan.FromMilliseconds(130))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
        };

        opacityAnim.Completed += (s, e) =>
        {
            if (_isSearchClosing)
            {
                HeaderSearchBar.Visibility = Visibility.Collapsed;
                HeaderSearchBar.BeginAnimation(WidthProperty, null);
                HeaderSearchBar.BeginAnimation(OpacityProperty, null);
                HeaderSearchBar.Width = 330;
                HeaderSearchBar.Opacity = 1.0;
                HeaderSearchBar.IsHitTestVisible = true;
                _isSearchClosing = false;
            }
        };

        HeaderSearchBar.BeginAnimation(WidthProperty, widthAnim);
        HeaderSearchBar.BeginAnimation(OpacityProperty, opacityAnim);
    }

    private void StateHeaderBorder_Click(object sender, MouseButtonEventArgs e)
    {
        OpenSearch();
    }

    private void StateHeaderBorder_RightClick(object sender, MouseButtonEventArgs e)
    {
        ShowRecentSearchesMenu(StateHeaderBorder);
        e.Handled = true;
    }

    private void SearchIconBtn_Click(object sender, RoutedEventArgs e)
    {
        MenuToggleHelper.Toggle(SearchIconBtn);
    }

    private void CountryFlag_Click(object sender, MouseButtonEventArgs e)
    {
        if (sender is not FrameworkElement el || el.DataContext is not AppRuleRow row) return;
        if (!row.HasCountry || string.IsNullOrEmpty(row.CountryCode)) return;

        if (string.Equals(_countryFilter, row.CountryCode, StringComparison.OrdinalIgnoreCase))
        {
            _countryFilter = null;
            if (string.IsNullOrEmpty(SearchBox?.Text))
                CloseSearch(clearText: true);
            else
                RefreshRules();
        }
        else
        {
            _countryFilter = row.CountryCode;
            OpenSearch();
            RefreshRules();
        }
        e.Handled = true;
    }

    private void CountryFilterChip_Click(object sender, RoutedEventArgs e)
    {
        _countryFilter = null;
        if (CountryFilterChip != null) CountryFilterChip.Visibility = Visibility.Collapsed;
        if (string.IsNullOrEmpty(SearchBox?.Text))
            CloseSearch(clearText: true);
        else
            RefreshRules();
    }

    private void ShowRecentSearchesMenu(FrameworkElement target)
    {
        if (RecentSearchesMenu == null || target == null) return;
        PopulateRecentSearchesMenu(RecentSearchesMenu);
        RecentSearchesMenu.PlacementTarget = target;
        RecentSearchesMenu.Placement = PlacementMode.Bottom;
        RecentSearchesMenu.IsOpen = true;
    }

    private void PopulateRecentSearchesMenu(ContextMenu menu)
    {
        if (menu == null) return;
        menu.Items.Clear();

        var titleItem = new MenuItem
        {
            Header = Strings.T("RecentSearches"),
            IsEnabled = false,
            FontWeight = FontWeights.Bold,
            FontSize = 11.5,
            Style = (Style)FindResource("ModernMenuItem"),
            Icon = new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse("M 12 2 A 10 10 0 1 0 12 22 A 10 10 0 0 0 12 2 Z M 12 6 L 12 12 L 16 14"),
                Stroke = (Brush)FindResource("SubTextBrush"),
                StrokeThickness = 1.4,
                Width = 12,
                Height = 12,
                Stretch = Stretch.Uniform,
                VerticalAlignment = System.Windows.VerticalAlignment.Center,
                HorizontalAlignment = System.Windows.HorizontalAlignment.Center
            }
        };
        menu.Items.Add(titleItem);
        menu.Items.Add(new Separator { Style = (Style)FindResource("ModernMenuSeparator") });

        var recents = App.Settings.RecentSearches;
        if (recents != null && recents.Count > 0)
        {
            foreach (var term in recents.Take(3))
            {
                var item = new MenuItem
                {
                    Header = term,
                    Style = (Style)FindResource("ModernMenuItem"),
                    Icon = new System.Windows.Shapes.Path
                    {
                        Data = Geometry.Parse("M6,1.2 C3.4,1.2 1.2,3.4 1.2,6 C1.2,8.6 3.4,10.8 6,10.8 C7.1,10.8 8.1,10.4 8.9,9.8 L11.1,12 L12,11.1 L9.8,8.9 C10.4,8.1 10.8,7.1 10.8,6 C10.8,3.4 8.6,1.2 6,1.2 Z M6,2.4 C7.99,2.4 9.6,4.01 9.6,6 C9.6,7.99 7.99,9.6 6,9.6 C4.01,9.6 2.4,7.99 2.4,6 C2.4,4.01 4.01,2.4 6,2.4 Z"),
                        Fill = (Brush)FindResource("SubTextBrush"),
                        Width = 11,
                        Height = 11,
                        Stretch = Stretch.Uniform,
                        VerticalAlignment = System.Windows.VerticalAlignment.Center,
                        HorizontalAlignment = System.Windows.HorizontalAlignment.Center
                    }
                };
                var searchTerm = term;
                item.Click += (s, e) =>
                {
                    OpenSearch();
                    SearchBox.Text = searchTerm;
                    SearchBox.CaretIndex = searchTerm.Length;
                    SearchBox.Focus();
                    RefreshRules(searchTerm);
                };
                menu.Items.Add(item);
            }

            menu.Items.Add(new Separator { Style = (Style)FindResource("ModernMenuSeparator") });
            var clearItem = new MenuItem
            {
                Header = Strings.T("ClearRecentSearches"),
                Style = (Style)FindResource("ModernMenuItem"),
                Icon = new System.Windows.Shapes.Path
                {
                    Data = Geometry.Parse("M 1 1 L 7 7 M 7 1 L 1 7"),
                    Stroke = (Brush)FindResource("SubTextBrush"),
                    StrokeThickness = 1.4,
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round,
                    Width = 8,
                    Height = 8,
                    Stretch = Stretch.Uniform,
                    VerticalAlignment = System.Windows.VerticalAlignment.Center,
                    HorizontalAlignment = System.Windows.HorizontalAlignment.Center
                }
            };
            clearItem.Click += (s, e) =>
            {
                App.Settings.ClearRecentSearches();
            };
            menu.Items.Add(clearItem);
        }
        else
        {
            var emptyItem = new MenuItem
            {
                Header = Strings.T("NoRecentSearches"),
                IsEnabled = false,
                Style = (Style)FindResource("ModernMenuItem")
            };
            menu.Items.Add(emptyItem);
        }
    }

    private void SearchClearBtn_Click(object sender, RoutedEventArgs e)
    {
        CloseSearch(clearText: true);
    }

    private void SearchBox_LostFocus(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrEmpty(SearchBox.Text))
        {
            CloseSearch(clearText: false);
        }
        else if (SearchBox.Text.Trim().Length >= 2)
        {
            App.Settings.AddRecentSearch(SearchBox.Text.Trim());
        }
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        var text = SearchBox.Text;
        bool hasText = !string.IsNullOrEmpty(text);

        if (SearchPlaceholder != null)
            SearchPlaceholder.Visibility = hasText ? Visibility.Collapsed : Visibility.Visible;

        // Skip heavy search on 1 single char to avoid freezes on large rule sets; search on empty or >= 2 chars
        if (string.IsNullOrEmpty(text))
        {
            RefreshRules("");
        }
        else if (text.Length >= 2)
        {
            RefreshRules(text);
        }
    }

    private void SelectAndFocusRow(System.Windows.Controls.DataGrid grid, int index)
    {
        if (grid == null || grid.Items.Count == 0) return;
        int targetIdx = Math.Clamp(index, 0, grid.Items.Count - 1);

        grid.Focus();
        grid.SelectedIndex = targetIdx;
        grid.CurrentItem = grid.Items[targetIdx];
        grid.ScrollIntoView(grid.Items[targetIdx]);

        grid.UpdateLayout();
        if (grid.ItemContainerGenerator.ContainerFromIndex(targetIdx) is DataGridRow row)
        {
            row.Focus();
            row.IsSelected = true;
        }
    }

    private async void ToggleRuleAndAdvanceSelection(System.Windows.Controls.DataGrid grid)
    {
        if (grid == null || grid.Items.Count == 0) return;
        var rowItem = grid.SelectedItem ?? grid.CurrentItem;
        var r = rowItem as AppRule ?? (rowItem as AppRuleRow)?.Rule;
        if (r == null) return;

        int currentIdx = grid.SelectedIndex >= 0 ? grid.SelectedIndex : 0;
        bool isAllowed = (grid == AllowedGrid);
        var newVerdict = r.Verdict == Verdict.Allow ? Verdict.Block : Verdict.Allow;

        _svc.SetVerdict(r.AppPath, newVerdict, true, null);

        _refreshRulesDebounceTimer?.Stop();
        await ExecuteRefreshRulesAsync(SearchBox?.Text);

        var targetGrid = isAllowed ? AllowedGrid : BlockedGrid;
        var otherGrid = isAllowed ? BlockedGrid : AllowedGrid;

        if (targetGrid.Items.Count > 0)
        {
            int nextIdx = Math.Clamp(currentIdx, 0, targetGrid.Items.Count - 1);
            SelectAndFocusRow(targetGrid, nextIdx);
        }
        else if (otherGrid.Items.Count > 0)
        {
            SelectAndFocusRow(otherGrid, 0);
        }
    }

    private async void SearchBox_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.Down && string.IsNullOrEmpty(SearchBox.Text) && App.Settings.RecentSearches.Count > 0)
        {
            e.Handled = true;
            ShowRecentSearchesMenu(SearchIconBtn ?? (FrameworkElement)SearchBox);
            return;
        }

        if (e.Key == System.Windows.Input.Key.Down || e.Key == System.Windows.Input.Key.Enter || e.Key == System.Windows.Input.Key.Tab)
        {
            e.Handled = true;
            var q = SearchBox.Text.Trim();
            if (q.Length >= 2)
            {
                App.Settings.AddRecentSearch(q);
            }

            if (_refreshRulesDebounceTimer != null && _refreshRulesDebounceTimer.IsEnabled)
            {
                _refreshRulesDebounceTimer.Stop();
                await ExecuteRefreshRulesAsync(SearchBox.Text);
            }

            var targetGrid = AllowedGrid.Items.Count > 0 ? AllowedGrid : (BlockedGrid.Items.Count > 0 ? BlockedGrid : null);
            if (targetGrid != null && targetGrid.Items.Count > 0)
            {
                SelectAndFocusRow(targetGrid, 0);
            }
        }
        else if (e.Key == System.Windows.Input.Key.Escape)
        {
            CloseSearch(clearText: true);
            e.Handled = true;
        }
    }

    private void DataGrid_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (sender is not System.Windows.Controls.DataGrid grid) return;

        if (e.Key == System.Windows.Input.Key.Escape && HeaderSearchBar?.Visibility == Visibility.Visible)
        {
            CloseSearch(clearText: true);
            e.Handled = true;
            return;
        }

        // Ctrl+C / Alt+C are handled once by Window_PreviewKeyDown, which
        // tunnels through the grid before this handler runs.

        if (e.Key == System.Windows.Input.Key.Space)
        {
            e.Handled = true;
            ToggleRuleAndAdvanceSelection(grid);
        }
        else if (e.Key == System.Windows.Input.Key.Down)
        {
            e.Handled = true;
            if (grid.SelectedIndex < grid.Items.Count - 1)
            {
                SelectAndFocusRow(grid, grid.SelectedIndex + 1);
            }
            else if (grid == AllowedGrid && BlockedGrid.Items.Count > 0)
            {
                SelectAndFocusRow(BlockedGrid, 0);
            }
        }
        else if (e.Key == System.Windows.Input.Key.Up)
        {
            e.Handled = true;
            if (grid.SelectedIndex > 0)
            {
                SelectAndFocusRow(grid, grid.SelectedIndex - 1);
            }
            else if (grid == BlockedGrid && AllowedGrid.Items.Count > 0)
            {
                SelectAndFocusRow(AllowedGrid, AllowedGrid.Items.Count - 1);
            }
            else if (grid == AllowedGrid)
            {
                SearchBox.Focus();
                SearchBox.SelectAll();
                AllowedGrid.UnselectAll();
            }
        }
        else if (e.Key == System.Windows.Input.Key.Tab)
        {
            e.Handled = true;
            if ((Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift)
            {
                if (grid == BlockedGrid && AllowedGrid.Items.Count > 0)
                {
                    SelectAndFocusRow(AllowedGrid, Math.Min(grid.SelectedIndex >= 0 ? grid.SelectedIndex : 0, AllowedGrid.Items.Count - 1));
                }
                else
                {
                    SearchBox.Focus();
                    SearchBox.SelectAll();
                    grid.UnselectAll();
                }
            }
            else
            {
                if (grid == AllowedGrid && BlockedGrid.Items.Count > 0)
                {
                    SelectAndFocusRow(BlockedGrid, Math.Min(grid.SelectedIndex >= 0 ? grid.SelectedIndex : 0, BlockedGrid.Items.Count - 1));
                }
                else
                {
                    SearchBox.Focus();
                    SearchBox.SelectAll();
                    grid.UnselectAll();
                }
            }
        }
    }

    private void Window_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        // While a shortcut recorder captures, it owns the keyboard: every chord
        // reaches the recorder, which refuses with an explanation the ones this
        // window resolves instead of the window acting on them.
        if (SettingsTabContent.IsCapturingHotkey) return;

        var key = e.Key == System.Windows.Input.Key.System ? e.SystemKey : e.Key;
        var modifiers = Keyboard.Modifiers;

        if (ShouldToggleChartPause(
                key,
                modifiers,
                isTextField: e.OriginalSource is System.Windows.Controls.Primitives.TextBoxBase or System.Windows.Controls.PasswordBox,
                isRulesGrid: IsRulesGridFocused(),
                focusedControlOwnsKey: FocusedControlOwnsPauseKey(Keyboard.FocusedElement)))
        {
            if (CurrentTab == MainTab.Firewall)
            {
                ToggleFirewallPause();
                e.Handled = true;
                return;
            }
            if (CurrentTab == MainTab.TrafficMonitor && TrafficMonitorTabContent != null)
            {
                TrafficMonitorTabContent.TogglePause();
                e.Handled = true;
                return;
            }
        }

        if (modifiers == ModifierKeys.Control && key == System.Windows.Input.Key.F)
        {
            if (CurrentTab == MainTab.Settings)
            {
                if (SettingsTabContent.FocusSearch())
                {
                    e.Handled = true;
                    return;
                }
            }
            OpenSearch();
            e.Handled = true;
            return;
        }

        if (modifiers == ModifierKeys.None && key == System.Windows.Input.Key.F5)
        {
            RefreshRules(SearchBox.Text);
            e.Handled = true;
            return;
        }

        // Ctrl+C copies the rule path, Alt+C only its executable name. Both are
        // tested on their own line so each chord has exactly one handler site.
        if (key == System.Windows.Input.Key.C && modifiers == ModifierKeys.Control
            && e.OriginalSource is not System.Windows.Controls.Primitives.TextBoxBase
            && TryCopySelectedRuleText(copyExeName: false))
        {
            e.Handled = true;
            return;
        }

        if (key == System.Windows.Input.Key.C && modifiers == ModifierKeys.Alt
            && e.OriginalSource is not System.Windows.Controls.Primitives.TextBoxBase
            && TryCopySelectedRuleText(copyExeName: true))
        {
            e.Handled = true;
            return;
        }

        var titleBarAction = KeyboardShortcuts.ResolveTitleBarAction(key, modifiers);
        if (titleBarAction != TitleBarShortcutAction.None)
        {
            ExecuteTitleBarShortcut(titleBarAction);
            e.Handled = true;
            return;
        }

        if (Keyboard.FocusedElement is System.Windows.Controls.TextBox) return;

        if (e.Key == System.Windows.Input.Key.Home)
        {
            DismissOpenToolTips();
            var target = (AllowedGrid.IsKeyboardFocusWithin || AllowedGrid.SelectedItem != null) ? AllowedGrid : BlockedGrid;
            if (target.Items.Count > 0) SelectAndFocusRow(target, 0);
            e.Handled = true;
        }
        else if (e.Key == System.Windows.Input.Key.End)
        {
            DismissOpenToolTips();
            var target = (BlockedGrid.IsKeyboardFocusWithin || BlockedGrid.SelectedItem != null) ? BlockedGrid : AllowedGrid;
            if (target.Items.Count > 0) SelectAndFocusRow(target, target.Items.Count - 1);
            e.Handled = true;
        }
        else if (e.Key == System.Windows.Input.Key.PageUp || e.Key == System.Windows.Input.Key.PageDown)
        {
            DismissOpenToolTips();
        }
    }

    /// <summary>
    /// Copies the selected rule's path, or only its executable name, to the
    /// clipboard. False when there is no selected rule path to copy.
    /// </summary>
    private bool TryCopySelectedRuleText(bool copyExeName)
    {
        var rule = (AllowedGrid.SelectedItem as AppRuleRow)?.Rule ?? (BlockedGrid.SelectedItem as AppRuleRow)?.Rule;
        var path = rule?.AppPath;
        if (string.IsNullOrEmpty(path)) return false;
        var textToCopy = copyExeName ? System.IO.Path.GetFileName(path) : path;
        if (string.IsNullOrEmpty(textToCopy)) return false;
        try { System.Windows.Clipboard.SetText(textToCopy); } catch { }
        var disp = textToCopy.Length > 45 ? textToCopy[..20] + "…" + textToCopy[^22..] : textToCopy;
        ShowCopyFeedback($"{Strings.T("CopiedPrefix")}: {disp}");
        return true;
    }

    private void ExecuteTitleBarShortcut(TitleBarShortcutAction action)
    {
        switch (action)
        {
            case TitleBarShortcutAction.ToggleAbout:
                About_Click(this, new RoutedEventArgs());
                break;
            case TitleBarShortcutAction.SelectFirewall:
                SelectTab(MainTab.Firewall);
                break;
            case TitleBarShortcutAction.SelectTraffic:
                SelectTab(MainTab.TrafficMonitor);
                break;
            case TitleBarShortcutAction.SelectConnections:
                SelectTab(MainTab.ConnectionsLog);
                break;
            case TitleBarShortcutAction.SelectStatistics:
                SelectTab(MainTab.Statistics);
                break;
            case TitleBarShortcutAction.OpenSettings:
                SelectTab(MainTab.Settings);
                break;
            case TitleBarShortcutAction.CheckOrApplyUpdate:
                if (UpdateAvailableBtn.Visibility == Visibility.Visible)
                    UpdateAvailableBtn_UpdateRequested(UpdateAvailableBtn, EventArgs.Empty);
                else
                    OpenAbout(checkUpdatesNow: true);
                break;
            case TitleBarShortcutAction.OpenNotifications:
                ShowNotifications();
                break;
            case TitleBarShortcutAction.ToggleWidget:
                WidgetBtn_Click(WidgetBtn, new RoutedEventArgs());
                break;
            case TitleBarShortcutAction.ToggleMoreMenu:
                MoreBtn_Click(MoreBtn, new RoutedEventArgs());
                break;
            case TitleBarShortcutAction.OpenShortcuts:
                ShowKeyboardShortcutsDialog();
                break;
            case TitleBarShortcutAction.RestoreOrMinimizeWindow:
                if (WorkAreaMaximize.IsFilled(this) || WindowState == WindowState.Maximized)
                    Maximize_Click(this, new RoutedEventArgs());
                else
                    Minimize_Click(this, new RoutedEventArgs());
                break;
            case TitleBarShortcutAction.MaximizeWindow:
                if (!WorkAreaMaximize.IsFilled(this) && WindowState != WindowState.Maximized)
                    Maximize_Click(this, new RoutedEventArgs());
                break;
            case TitleBarShortcutAction.CloseWindow:
                // Same action as the X: with Send to tray on close enabled this hides
                // the window, otherwise it exits. The tray menu keeps a real Exit.
                Close();
                break;
        }
    }

    private void DataGrid_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        DismissOpenToolTips();
    }

    private static readonly DependencyPropertyKey? ToolTipIsOpenKey =
        typeof(ToolTipService).GetField("IsOpenPropertyKey", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)?.GetValue(null) as DependencyPropertyKey;

    private void DismissOpenToolTips()
    {
        try
        {
            if (ToolTipIsOpenKey == null) return;
            var cur = Mouse.DirectlyOver as DependencyObject;
            while (cur != null)
            {
                if (cur is UIElement elem)
                {
                    elem.SetValue(ToolTipIsOpenKey, false);
                }
                cur = VisualTreeWalk.GetParent(cur);
            }
        }
        catch { }
    }

    private static T? FindAncestor<T>(DependencyObject? current) where T : DependencyObject
    {
        while (current != null)
        {
            if (current is T target) return target;
            current = VisualTreeWalk.GetParent(current);
        }
        return null;
    }
}

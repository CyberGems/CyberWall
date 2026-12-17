using System.Diagnostics;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using CyberWall.Common.I18n;
using CyberWall.Common.Models;
using CyberWall.UI.Controls;
using CyberWall.UI.Services;
using WPoint = System.Windows.Point;

namespace CyberWall.UI.Dialogs;

/// <summary>
/// Small always-on-top companion window that mirrors the live network telemetry of the
/// Traffic Monitor tab (download/upload speeds, sparklines and the 60s graph) so the
/// traffic stays visible while the main window sits in the tray.
/// It is a passive view: <see cref="NetworkSpeedService"/> keeps sampling and the widget
/// pulls the shared history on a one second UI timer, so sampling stays single-source.
/// </summary>
public partial class FloatingTrafficWidget : Window
{
    private const int WM_DISPLAYCHANGE = 0x007E;

    /// <summary>Gap kept from the work area edge when the widget is placed for the first time.</summary>
    private const double DefaultEdgeMargin = 24;

    private const int HistorySlots = 60;

    /// <summary>Widget width in the full and compact views; the mini view is narrower.</summary>
    private const double FullWidth = 330;
    private const double MiniWidth = 196;

    private readonly DispatcherTimer _timer;
    private IntPtr _windowHandle;
    private bool _positionApplied;
    private ProtectionState _protectionState = ProtectionState.Disabled;
    private FirewallMode _firewallMode = FirewallMode.Ask;
    private bool _online = true;
    private bool _compactMode;
    private bool _miniMode;
    private long _lastCompactToggleTime;
    private double _miniDownPulse = 0.2;
    private double _miniUpPulse = 0.2;
    private double _currentDown;
    private double _currentUp;
    private double _peakDown;
    private double _peakUp;
    private NetworkSpeedSnapshot _snapshot = new(0, 0, 0, 0, string.Empty, false);
    private int _historySampleCount;

    /// <summary>Raised when the user asks to close the widget.</summary>
    public event Action? CloseRequested;

    /// <summary>Raised when the user toggles always-on-top, from the pin or the context menu.</summary>
    public event Action<bool>? AlwaysOnTopChanged;

    /// <summary>Raised when the widget is moved, with its new screen position.</summary>
    public event Action<double, double>? PositionChanged;

    /// <summary>Raised when the user asks to open the Traffic Monitor view.</summary>
    public event Action? OpenTrafficMonitorRequested;

    /// <summary>Raised when the user asks to show the main window.</summary>
    public event Action? ShowMainWindowRequested;

    /// <summary>True once the widget has been placed at a valid on-screen position.</summary>
    public bool PositionApplied => _positionApplied;

    public FloatingTrafficWidget()
    {
        InitializeComponent();
        CyberWallWindowChrome.Apply(this, 12);
        Icon = AppIconHelper.CreateShieldImageSource(64);
        _compactMode = App.Settings.TrafficWidgetCompactMode;
        _miniMode = App.Settings.TrafficWidgetMiniMode;
        ApplyAlwaysOnTop(App.Settings.TrafficWidgetAlwaysOnTop);
        ApplySectionVisibility();
        RefreshLanguage();
        MoreButton.ContextMenu = WidgetMenu;
        MenuToggleHelper.Attach(MoreButton, WidgetMenu, beforeOpen: PopulateAdapterMenu);

        _timer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += (_, _) => RefreshData();

        ConnectivityService.Instance.ConnectivityChanged += OnConnectivityChanged;
        RenderStabilityManager.Instance.RenderPausedChanged += OnRenderPausedChanged;
        NetworkSpeedService.Instance.PreferredAdapterChanged += OnPreferredAdapterChanged;

        Loaded += (_, _) => ApplyInitialPosition();
        IsVisibleChanged += Widget_IsVisibleChanged;
        Closing += Widget_Closing;
        AttachThemeStatusDot();

        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                e.Handled = true;
                CloseRequested?.Invoke();
            }
        };
    }

    /// <summary>Applies the current language to every visible string and tooltip.</summary>
    public void RefreshLanguage()
    {
        HeaderText.Text = "CyberWall";
        DownLabel.Text = Strings.T("LegendDownload");
        UpLabel.Text = Strings.T("LegendUpload");
        GraphTitleText.Text = Strings.T("WidgetGraphTitle");
        GraphLegendDownText.Text = Strings.T("LegendDownload");
        GraphLegendUpText.Text = Strings.T("LegendUpload");
        MoreButton.ToolTip = Strings.T("WidgetMore");
        AutomationProperties.SetName(MoreButton, Strings.T("WidgetMore"));
        CloseButton.ToolTip = HotkeyToolTipContent.WithShortcut(Strings.T("WidgetClose"), KeyboardShortcuts.Close);
        AutomationProperties.SetName(CloseButton, Strings.T("WidgetClose"));
        AutomationProperties.SetName(PinButton, Strings.T("WidgetAlwaysOnTop"));
        UpdatePinToolTip();

        WidgetPinItem.Header = Strings.T("WidgetAlwaysOnTop");
        WidgetCompactItem.Header = Strings.T("WidgetCompactMode");
        WidgetShowItem.Header = Strings.T("WidgetShowMainWindow");
        WidgetTrafficItem.Header = Strings.T("TrafficMonitorMenu");
        WidgetGraphItem.Header = Strings.T("WidgetShowGraph");
        WidgetSessionItem.Header = Strings.T("WidgetShowSession");
        WidgetAdapterMenu.Header = Strings.T("NetworkAdapterMenu");
        WidgetTrafficGraph.RefreshLanguage();
        MoreButton.ContextMenu = WidgetMenu;
        UpdateStatusDotBrush();
    }

    public void ApplyAlwaysOnTop(bool onTop)
    {
        Topmost = onTop;
        PinButton.IsChecked = onTop;
        WidgetPinItem.IsChecked = onTop;
        PinIcon.SetResourceReference(Shape.StrokeProperty, onTop ? "AccentBrush" : "SubTextBrush");
        UpdatePinToolTip();
    }

    /// <summary>
    /// Pushes real enforcement state, so an unavailable killswitch cannot hide live traffic.
    /// </summary>
    public void SetFirewallState(ProtectionState state, FirewallMode mode)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(() => SetFirewallState(state, mode));
            return;
        }

        _protectionState = state;
        _firewallMode = mode;
        UpdateStatusDotBrush();
        RefreshData();
    }

    private void ApplySectionVisibility()
    {
        // The mini view replaces the whole body: one big readout and two LEDs.
        MiniView.Visibility = _miniMode ? Visibility.Visible : Visibility.Collapsed;
        Width = _miniMode ? MiniWidth : FullWidth;
        HeaderDivider.Visibility = (_compactMode || _miniMode) ? Visibility.Collapsed : Visibility.Visible;
        DownRow.Visibility = (_compactMode || _miniMode) ? Visibility.Collapsed : Visibility.Visible;
        RowDivider.Visibility = (_compactMode || _miniMode) ? Visibility.Collapsed : Visibility.Visible;
        UpRow.Visibility = (_compactMode || _miniMode) ? Visibility.Collapsed : Visibility.Visible;
        CompactSpeeds.Visibility = (_compactMode && !_miniMode) ? Visibility.Visible : Visibility.Collapsed;

        // In compact mode, the live graph is the focal element and is always visible
        GraphSection.Visibility = (!_miniMode && (_compactMode || App.Settings.TrafficWidgetShowGraph)) ? Visibility.Visible : Visibility.Collapsed;
        GraphSection.Margin = _compactMode ? new Thickness(0, 4, 0, 0) : new Thickness(0, 10, 0, 0);

        SessionDivider.Visibility = (!_compactMode && !_miniMode && App.Settings.TrafficWidgetShowSession) ? Visibility.Visible : Visibility.Collapsed;
        SessionSection.Visibility = (!_compactMode && !_miniMode && App.Settings.TrafficWidgetShowSession) ? Visibility.Visible : Visibility.Collapsed;

        WidgetCompactItem.IsChecked = _compactMode;
        WidgetMiniItem.IsChecked = _miniMode;
        WidgetGraphItem.IsChecked = App.Settings.TrafficWidgetShowGraph;
        WidgetSessionItem.IsChecked = App.Settings.TrafficWidgetShowSession;

        WidgetGraphItem.IsEnabled = !_compactMode && !_miniMode;
        WidgetSessionItem.IsEnabled = !_compactMode && !_miniMode;
    }

    public void ToggleCompactMode()
    {
        long now = Stopwatch.GetTimestamp();
        if (Stopwatch.GetElapsedTime(_lastCompactToggleTime, now).TotalMilliseconds < 250) return;
        _lastCompactToggleTime = now;

        // From the mini view a double-click returns to the full view, the same
        // way it leaves compact mode.
        if (_miniMode)
        {
            SetMiniMode(false);
            return;
        }

        SetCompactMode(!_compactMode);
    }

    public void SetCompactMode(bool compact)
    {
        _compactMode = compact;
        // The three views are exclusive: turning compact on leaves the mini view.
        if (compact && _miniMode)
        {
            _miniMode = false;
            App.Settings.TrafficWidgetMiniMode = false;
        }
        App.Settings.TrafficWidgetCompactMode = compact;
        App.Settings.Save();
        ApplySectionVisibility();

        if (GraphSection.Visibility == Visibility.Visible)
        {
            var history = NetworkSpeedService.Instance.GetHistory(HistorySlots);
            var effectiveSnapshot = IsMuted
                ? new NetworkSpeedSnapshot(0, 0, _snapshot.TotalBytesReceived, _snapshot.TotalBytesSent, _snapshot.AdapterName, _snapshot.IsConnected)
                : _snapshot;
            WidgetTrafficGraph.UpdateData(history, effectiveSnapshot);
        }
    }

    private void UpdatePinToolTip() => PinButton.ToolTip = Strings.T("WidgetAlwaysOnTop");

    #region Data refresh

    private void RefreshData()
    {
        if (RenderStabilityManager.Instance.IsRenderPaused) return;

        var service = NetworkSpeedService.Instance;
        // Keep the shared sampler alive even when the main window is hidden in the tray and
        // its indicator has stopped it. Start() is a no-op while it is already running.
        service.Start();
        _snapshot = service.CurrentSnapshot;

        var history = service.GetHistory(HistorySlots);
        _historySampleCount = Math.Min(history.Count, HistorySlots);
        _peakDown = 0;
        _peakUp = 0;
        foreach (var pt in history)
        {
            if (pt.DownloadBps > _peakDown) _peakDown = pt.DownloadBps;
            if (pt.UploadBps > _peakUp) _peakUp = pt.UploadBps;
        }

        UpdateValues();

        var effectiveSnapshot = IsMuted
            ? new NetworkSpeedSnapshot(0, 0, _snapshot.TotalBytesReceived, _snapshot.TotalBytesSent, _snapshot.AdapterName, _snapshot.IsConnected)
            : _snapshot;

        if (!_compactMode)
        {
            DownGraph.UpdateData(history, effectiveSnapshot);
            UpGraph.UpdateData(history, effectiveSnapshot);
        }

        if (GraphSection.Visibility == Visibility.Visible)
        {
            WidgetTrafficGraph.UpdateData(history, effectiveSnapshot);
        }
    }

    /// <summary>True while readings must display zero: offline adapter, no connectivity or killswitch lockdown.</summary>
    private bool IsMuted => ShouldMuteTraffic(_protectionState, _firewallMode, _snapshot.IsConnected, _online);

    internal static bool ShouldMuteTraffic(ProtectionState state, FirewallMode mode, bool connected, bool online) =>
        !connected || !online || (mode == FirewallMode.Killswitch && state is
            ProtectionState.Active or ProtectionState.ServiceManaged or ProtectionState.Enabling);

    private void UpdateValues()
    {
        _currentDown = IsMuted ? 0 : _snapshot.DownloadBps;
        _currentUp = IsMuted ? 0 : _snapshot.UploadBps;

        DownValueText.Text = NetworkSpeedService.FormatSpeed(_currentDown);
        UpValueText.Text = NetworkSpeedService.FormatSpeed(_currentUp);
        UpdateMiniView();
        SessionDownVal.Text = NetworkSpeedService.FormatBytes(_snapshot.TotalBytesReceived);
        SessionUpVal.Text = NetworkSpeedService.FormatBytes(_snapshot.TotalBytesSent);
        AdapterVal.Text = string.IsNullOrWhiteSpace(_snapshot.AdapterName) ? "-" : _snapshot.AdapterName;
        // Limited protection stays amber even when the adapter is offline.
        UpdateStatusDotBrush();
    }

    /// <summary>
    /// The mini view shows one big speed readout for the busier direction and two
    /// LEDs that pulse while their direction carries traffic. The pulse decays a
    /// step every tick, so a steady flow reads as a steady blink instead of a
    /// solid light, and an idle direction settles back to a dim dot.
    /// </summary>
    private void UpdateMiniView()
    {
        if (!_miniMode) return;

        _miniDownPulse = NextLedPulse(_currentDown, _miniDownPulse);
        _miniUpPulse = NextLedPulse(_currentUp, _miniUpPulse);
        MiniDownLed.Opacity = _miniDownPulse;
        MiniUpLed.Opacity = _miniUpPulse;

        var downloadLeads = _currentDown >= _currentUp;
        MiniDirectionGlyph.Text = downloadLeads ? "↓" : "↑";
        MiniDirectionGlyph.SetResourceReference(System.Windows.Controls.TextBlock.ForegroundProperty,
            downloadLeads ? "TrafficDownBrush" : "TrafficUploadBrush");
        MiniSpeedText.SetResourceReference(System.Windows.Controls.TextBlock.ForegroundProperty,
            downloadLeads ? "TrafficDownBrush" : "TrafficUploadBrush");
        MiniSpeedText.Text = NetworkSpeedService.FormatSpeed(downloadLeads ? _currentDown : _currentUp);
    }

    /// <summary>
    /// One tick of an activity LED: full brightness while the direction carries
    /// traffic, then a step back toward the dim resting level on every idle tick.
    /// Pure so the blink curve can be pinned without a window.
    /// </summary>
    internal static double NextLedPulse(double bytesPerSecond, double previous)
    {
        const double activityFloor = 1.0;
        const double step = 0.3;
        const double resting = 0.2;
        return bytesPerSecond > activityFloor ? 1 : Math.Max(resting, previous - step);
    }

    private void UpdateStatusDotBrush()
    {
        // Re-resolve on theme change so the dot follows the palette (Light face).
        StatusDot.SetResourceReference(Shape.FillProperty, ResolveStatusBrushKey(_protectionState, IsMuted));
        bool limited = _protectionState == ProtectionState.Limited;
        HeaderText.Text = limited ? Strings.T("ProtectionLimited") : "CyberWall";
        HeaderText.SetResourceReference(System.Windows.Controls.TextBlock.ForegroundProperty, limited ? "BadgeWarnFgBrush" : "SubTextBrush");
        ProtectionWarningText.Text = Strings.T("StatusNoRealBlock");
        ProtectionWarningText.Visibility = limited ? Visibility.Visible : Visibility.Collapsed;
        var status = TrayService.ResolveTooltip(_protectionState);
        AutomationProperties.SetName(StatusDot, status);
        StatusDot.ToolTip = limited ? Strings.T("ProtectionDetailsLimited") : status;
    }

    internal static string ResolveStatusBrushKey(ProtectionState state, bool muted) =>
        state == ProtectionState.Limited ? "BadgeWarnFgBrush" : muted ? "BadgeBlockFgBrush" :
        state == ProtectionState.Disabled ? "BadgeWarnFgBrush" :
        state == ProtectionState.Enabling ? "AccentBrush" : "BadgeAllowFgBrush";

    private void OnThemeChangedForStatusDot() => UpdateStatusDotBrush();

    /// <summary>Subscribes the status dot to theme changes so it follows the palette.</summary>
    private void AttachThemeStatusDot()
    {
        ThemeManager.TintChanged += OnThemeChangedForStatusDot;
    }

    /// <summary>Unsubscribes the status dot from theme changes on window close.</summary>
    private void DetachThemeStatusDot()
    {
        ThemeManager.TintChanged -= OnThemeChangedForStatusDot;
    }

    #endregion

    #region Tooltips

    private void DownRow_ToolTipOpening(object? sender, ToolTipEventArgs e) =>
        DownRow.ToolTip = BuildMetricTip(Strings.T("LegendDownload"), _currentDown, _peakDown, Strings.T("TrafficSessionIn"), _snapshot.TotalBytesReceived);

    private void UpRow_ToolTipOpening(object? sender, ToolTipEventArgs e) =>
        UpRow.ToolTip = BuildMetricTip(Strings.T("LegendUpload"), _currentUp, _peakUp, Strings.T("TrafficSessionOut"), _snapshot.TotalBytesSent);

    private void GraphSection_ToolTipOpening(object? sender, ToolTipEventArgs e)
    {
        double peak = Math.Max(_peakDown, _peakUp);
        GraphSection.ToolTip = string.Join("\n",
            Strings.T("WidgetGraphTitle"),
            $"{Strings.T("WidgetTipPeak")}: {NetworkSpeedService.FormatSpeed(peak)}",
            $"{Strings.T("TrafficHistorySubtitle")} · {_historySampleCount}/60",
            Strings.T("WidgetCompactHint"));
    }

    private static string BuildMetricTip(string title, double current, double peak, string sessionLabel, long sessionBytes) =>
        string.Join("\n",
            title,
            $"{Strings.T("WidgetTipCurrent")}: {NetworkSpeedService.FormatSpeed(current)}",
            $"{Strings.T("WidgetTipPeak")}: {NetworkSpeedService.FormatSpeed(peak)}",
            $"{sessionLabel} {NetworkSpeedService.FormatBytes(sessionBytes)}",
            Strings.T("WidgetHistoryHint"),
            Strings.T("WidgetCompactHint"));

    #endregion

    #region Placement

    /// <summary>
    /// Places the widget for the first time, once its measured size is known. A window using
    /// <c>SizeToContent</c> reports NaN as its height before the first layout pass.
    /// </summary>
    private void ApplyInitialPosition()
    {
        if (_positionApplied) return;
        _positionApplied = true;

        if (App.Settings.TrafficWidgetBoundsSaved)
        {
            MoveOnScreen(App.Settings.TrafficWidgetLeft, App.Settings.TrafficWidgetTop);
            return;
        }

        var area = WorkAreaMaximize.GetWorkAreaDip(this);
        MoveOnScreen(area.Right - Width - DefaultEdgeMargin, area.Bottom - Height - DefaultEdgeMargin);
    }

    /// <summary>
    /// Moves the widget to the requested position, clamped so the whole window stays inside the
    /// work area of the nearest monitor. A position saved on a monitor that is now gone therefore
    /// lands on the closest existing display instead of off screen.
    /// </summary>
    private void MoveOnScreen(double left, double top)
    {
        var area = WorkAreaMaximize.GetWorkAreaDip(this);
        Left = Math.Clamp(left, area.Left, Math.Max(area.Left, area.Right - Width));
        Top = Math.Clamp(top, area.Top, Math.Max(area.Top, area.Bottom - Height));
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        if (PresentationSource.FromVisual(this) is HwndSource source)
        {
            _windowHandle = source.Handle;
            source.AddHook(WindowMessageHook);
            RenderStabilityManager.Instance.RegisterWindow(_windowHandle);
        }
    }

    private void Widget_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (IsVisible)
        {
            // Coming back from a hidden period, the display layout may have changed meanwhile.
            if (_positionApplied) MoveOnScreen(Left, Top);
            if (!RenderStabilityManager.Instance.IsRenderPaused)
            {
                RefreshData();
                _timer.Start();
            }
        }
        else
        {
            _timer.Stop();
        }
    }

    private void OnRenderPausedChanged(bool paused)
    {
        if (paused)
        {
            _timer.Stop();
            return;
        }

        if (IsVisible)
        {
            if (_positionApplied) MoveOnScreen(Left, Top);
            RefreshData();
            _timer.Start();
        }
    }

    private void OnConnectivityChanged(bool online)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(() => OnConnectivityChanged(online));
            return;
        }

        _online = online;
        if (!RenderStabilityManager.Instance.IsRenderPaused) RefreshData();
    }

    private IntPtr WindowMessageHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        RenderStabilityManager.Instance.HandleWindowMessage(msg, wParam);

        if (msg == WM_DISPLAYCHANGE)
        {
            // A monitor was added, removed or rearranged while the widget is on screen.
            Dispatcher.BeginInvoke(new Action(() =>
            {
                if (_positionApplied) MoveOnScreen(Left, Top);
            }));
        }

        return IntPtr.Zero;
    }

    private void Window_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        // SizeToContent means taller content (a longer translation, a different DPI) could push
        // the widget past the bottom edge, so re-clamp once the new size is known. Switching to
        // the mini view also changes the width, which can push it past the right edge.
        if (_positionApplied && (e.HeightChanged || e.WidthChanged)) MoveOnScreen(Left, Top);
    }

    private void Widget_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        _timer.Stop();
        ConnectivityService.Instance.ConnectivityChanged -= OnConnectivityChanged;
        RenderStabilityManager.Instance.RenderPausedChanged -= OnRenderPausedChanged;
        NetworkSpeedService.Instance.PreferredAdapterChanged -= OnPreferredAdapterChanged;
        DetachThemeStatusDot();
        RenderStabilityManager.Instance.UnregisterWindow(_windowHandle);
        _windowHandle = IntPtr.Zero;
        if (!_positionApplied) return;

        // The widget only closes at application shutdown; persist its last position.
        App.Settings.TrafficWidgetLeft = Left;
        App.Settings.TrafficWidgetTop = Top;
        App.Settings.TrafficWidgetBoundsSaved = true;
        App.Settings.Save();
    }

    private void Window_LocationChanged(object sender, EventArgs e) => PositionChanged?.Invoke(Left, Top);

    #endregion

    #region Interaction

    private void Root_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState != MouseButtonState.Pressed) return;

        // Pressing a button (pin, close, more) must toggle it instead of starting a window drag,
        // otherwise the drag loop swallows the click.
        if (IsInsideButton(e.OriginalSource as DependencyObject)) return;

        if (e.ClickCount == 2)
        {
            ToggleCompactMode();
            e.Handled = true;
            return;
        }

        try
        {
            DragMove();
        }
        catch (InvalidOperationException)
        {
            // DragMove throws when the button was released between the event and the call.
        }
    }

    private void Window_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left && !IsInsideButton(e.OriginalSource as DependencyObject))
        {
            ToggleCompactMode();
        }
    }

    private static bool IsInsideButton(DependencyObject? source)
    {
        while (source != null)
        {
            if (source is System.Windows.Controls.Primitives.ButtonBase) return true;
            source = VisualTreeHelper.GetParent(source);
        }

        return false;
    }

    private void WidgetMenu_Opened(object sender, RoutedEventArgs e)
    {
        PopulateAdapterMenu();
    }

    private void PopulateAdapterMenu()
    {
        NetworkAdapterMenuHelper.Populate(
            this,
            WidgetAdapterMenu.Items,
            App.Settings,
            onSelected: ResetGraphsAndRefresh);
    }

    private void OnPreferredAdapterChanged(string _)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(() => OnPreferredAdapterChanged(_));
            return;
        }

        ResetGraphsAndRefresh();
    }

    private void ResetGraphsAndRefresh()
    {
        var snapshot = NetworkSpeedService.Instance.CurrentSnapshot;
        var effectiveSnapshot = IsMuted
            ? new NetworkSpeedSnapshot(0, 0, snapshot.TotalBytesReceived, snapshot.TotalBytesSent, snapshot.AdapterName, snapshot.IsConnected)
            : snapshot;
        DownGraph.Reset(effectiveSnapshot);
        UpGraph.Reset(effectiveSnapshot);
        WidgetTrafficGraph.Reset(effectiveSnapshot);
        RefreshData();
    }

    private void MoreButton_Click(object sender, RoutedEventArgs e)
    {
        MenuToggleHelper.Toggle(MoreButton);
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e) => CloseRequested?.Invoke();

    private void PinButton_Click(object sender, RoutedEventArgs e)
    {
        var onTop = PinButton.IsChecked == true;
        ApplyAlwaysOnTop(onTop);
        AlwaysOnTopChanged?.Invoke(onTop);
    }

    private void WidgetPinItem_Click(object sender, RoutedEventArgs e)
    {
        var onTop = WidgetPinItem.IsChecked;
        ApplyAlwaysOnTop(onTop);
        AlwaysOnTopChanged?.Invoke(onTop);
    }

    private void WidgetCompactItem_Click(object sender, RoutedEventArgs e)
    {
        SetCompactMode(WidgetCompactItem.IsChecked == true);
    }

    private void WidgetMiniItem_Click(object sender, RoutedEventArgs e)
    {
        SetMiniMode(WidgetMiniItem.IsChecked == true);
    }

    /// <summary>
    /// Switches the widget to the smallest view: a single big speed readout with
    /// two activity LEDs. Exclusive with the compact view, since both replace the
    /// body of the widget.
    /// </summary>
    public void SetMiniMode(bool mini)
    {
        _miniMode = mini;
        if (mini && _compactMode)
        {
            _compactMode = false;
            App.Settings.TrafficWidgetCompactMode = false;
        }
        App.Settings.TrafficWidgetMiniMode = mini;
        App.Settings.Save();
        ApplySectionVisibility();
        RefreshData();
    }

    private void WidgetShowItem_Click(object sender, RoutedEventArgs e) => ShowMainWindowRequested?.Invoke();

    private void WidgetTrafficItem_Click(object sender, RoutedEventArgs e) => OpenTrafficMonitorRequested?.Invoke();

    private void WidgetGraphItem_Click(object sender, RoutedEventArgs e)
    {
        App.Settings.TrafficWidgetShowGraph = WidgetGraphItem.IsChecked == true;
        App.Settings.Save();
        ApplySectionVisibility();
        if (GraphSection.Visibility == Visibility.Visible)
        {
            var history = NetworkSpeedService.Instance.GetHistory(HistorySlots);
            var effectiveSnapshot = IsMuted
                ? new NetworkSpeedSnapshot(0, 0, _snapshot.TotalBytesReceived, _snapshot.TotalBytesSent, _snapshot.AdapterName, _snapshot.IsConnected)
                : _snapshot;
            WidgetTrafficGraph.UpdateData(history, effectiveSnapshot);
        }
    }

    private void WidgetSessionItem_Click(object sender, RoutedEventArgs e)
    {
        App.Settings.TrafficWidgetShowSession = WidgetSessionItem.IsChecked == true;
        App.Settings.Save();
        ApplySectionVisibility();
    }

    #endregion
}

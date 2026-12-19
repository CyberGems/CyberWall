using System.Diagnostics;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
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

    /// <summary>Each view has its own width, matching the suite widgets: full, compact, mini.</summary>
    private const double FullWidth = 330;
    private const double CompactWidth = 262;
    private const double MiniWidth = 210;

    /// <summary>How long the size transition between views takes, matching the suite widgets.</summary>
    private static readonly TimeSpan LayoutChangeDuration = TimeSpan.FromMilliseconds(260);

    /// <summary>The three widget views, smallest last.</summary>
    private enum WidgetView
    {
        Full,
        Compact,
        Mini
    }

    private readonly DispatcherTimer _timer;
    private IntPtr _windowHandle;
    private bool _positionApplied;
    private ProtectionState _protectionState = ProtectionState.Disabled;
    private FirewallMode _firewallMode = FirewallMode.Ask;
    private bool _online = true;
    private bool _compactMode;
    private bool _miniMode;
    private long _lastCompactToggleTime;
    private bool _layoutTransitionActive;
    private int _layoutTransitionVersion;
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

    /// <summary>Raised when the widget menu asks to open the keyboard shortcuts sheet.</summary>
    public event Action? OpenKeyboardShortcutsRequested;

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
        ResizeWidth(LayoutWidth);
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
        GraphTitleCompactText.Text = Strings.T("WidgetGraphTitle");
        GraphLegendDownText.Text = Strings.T("LegendDownload");
        GraphLegendUpText.Text = Strings.T("LegendUpload");
        GraphLegendDownCompactText.Text = Strings.T("LegendDownload");
        GraphLegendUpCompactText.Text = Strings.T("LegendUpload");
        MoreButton.ToolTip = Strings.T("WidgetMore");
        AutomationProperties.SetName(MoreButton, Strings.T("WidgetMore"));
        CloseButton.ToolTip = HotkeyToolTipContent.WithShortcut(Strings.T("WidgetClose"), KeyboardShortcuts.Close);
        AutomationProperties.SetName(CloseButton, Strings.T("WidgetClose"));
        AutomationProperties.SetName(PinButton, Strings.T("WidgetAlwaysOnTop"));
        UpdatePinToolTip();

        WidgetViewMenu.Header = Strings.T("WidgetView");
        WidgetFullItem.Header = Strings.T("WidgetViewFull");
        WidgetCompactItem.Header = Strings.T("WidgetCompactMode");
        WidgetMiniItem.Header = Strings.T("WidgetMiniMode");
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

    /// <summary>The width the current view asks for.</summary>
    private double LayoutWidth => _miniMode ? MiniWidth : _compactMode ? CompactWidth : FullWidth;

    /// <summary>The view currently on screen.</summary>
    private WidgetView CurrentView => _miniMode ? WidgetView.Mini : _compactMode ? WidgetView.Compact : WidgetView.Full;

    private void ApplySectionVisibility()
    {
        // The mini view replaces the whole body: one big readout and two LEDs.
        MiniView.Visibility = _miniMode ? Visibility.Visible : Visibility.Collapsed;
        HeaderDivider.Visibility = (_compactMode || _miniMode) ? Visibility.Collapsed : Visibility.Visible;
        DownRow.Visibility = (_compactMode || _miniMode) ? Visibility.Collapsed : Visibility.Visible;
        RowDivider.Visibility = (_compactMode || _miniMode) ? Visibility.Collapsed : Visibility.Visible;
        UpRow.Visibility = (_compactMode || _miniMode) ? Visibility.Collapsed : Visibility.Visible;
        CompactSpeeds.Visibility = (_compactMode && !_miniMode) ? Visibility.Visible : Visibility.Collapsed;
        GraphHeaderFull.Visibility = _compactMode ? Visibility.Collapsed : Visibility.Visible;
        GraphHeaderCompact.Visibility = _compactMode ? Visibility.Visible : Visibility.Collapsed;

        // In compact mode, the live graph is the focal element and is always visible
        GraphSection.Visibility = (!_miniMode && (_compactMode || App.Settings.TrafficWidgetShowGraph)) ? Visibility.Visible : Visibility.Collapsed;
        GraphSection.Margin = _compactMode ? new Thickness(0, 4, 0, 0) : new Thickness(0, 10, 0, 0);

        SessionDivider.Visibility = (!_compactMode && !_miniMode && App.Settings.TrafficWidgetShowSession) ? Visibility.Visible : Visibility.Collapsed;
        SessionSection.Visibility = (!_compactMode && !_miniMode && App.Settings.TrafficWidgetShowSession) ? Visibility.Visible : Visibility.Collapsed;

        WidgetFullItem.IsChecked = CurrentView == WidgetView.Full;
        WidgetCompactItem.IsChecked = CurrentView == WidgetView.Compact;
        WidgetMiniItem.IsChecked = CurrentView == WidgetView.Mini;
        WidgetGraphItem.IsChecked = App.Settings.TrafficWidgetShowGraph;
        WidgetSessionItem.IsChecked = App.Settings.TrafficWidgetShowSession;

        WidgetGraphItem.IsEnabled = !_compactMode && !_miniMode;
        WidgetSessionItem.IsEnabled = !_compactMode && !_miniMode;
    }

    /// <summary>
    /// Advances the widget through its three views: full, compact, mini, and back
    /// to full. A double-click on the widget body is the cycle control.
    /// </summary>
    public void ToggleCompactMode()
    {
        long now = Stopwatch.GetTimestamp();
        if (Stopwatch.GetElapsedTime(_lastCompactToggleTime, now).TotalMilliseconds < 250) return;
        _lastCompactToggleTime = now;

        SetView((WidgetView)(((int)CurrentView + 1) % 3));
    }

    public void SetCompactMode(bool compact) =>
        SetView(compact ? WidgetView.Compact : WidgetView.Full);

    public void SetMiniMode(bool mini) =>
        SetView(mini ? WidgetView.Mini : WidgetView.Full);

    /// <summary>
    /// Switches the widget to a view. The three are exclusive, so the settings
    /// flags always describe exactly one of them. When the widget is on screen and
    /// the system allows motion, the window resizes on the same easing curve the
    /// suite widgets use, measuring the destination card first so translated text
    /// and DPI decide the height instead of a constant.
    /// </summary>
    private void SetView(WidgetView view)
    {
        if (view == CurrentView) return;

        var animate = IsVisible && _positionApplied && SystemParameters.ClientAreaAnimation;
        var previousWidth = ActualWidth;
        var previousHeight = ActualHeight;
        var previousLeft = Left;
        var previousTop = Top;
        StopLayoutTransition(preserveCurrentBounds: animate);

        _compactMode = view == WidgetView.Compact;
        _miniMode = view == WidgetView.Mini;
        App.Settings.TrafficWidgetCompactMode = _compactMode;
        App.Settings.TrafficWidgetMiniMode = _miniMode;
        App.Settings.Save();

        ApplySectionVisibility();
        RefreshGraphs();

        if (animate)
        {
            AnimateLayoutChange(previousWidth, previousHeight, previousLeft, previousTop);
        }
        else
        {
            ResizeWidth(LayoutWidth);
            UpdateLayout();
            if (_positionApplied) MoveOnScreen(Left, Top);
        }
    }

    private void RefreshGraphs()
    {
        if (GraphSection.Visibility == Visibility.Visible)
        {
            var history = NetworkSpeedService.Instance.GetHistory(HistorySlots);
            var effectiveSnapshot = IsMuted
                ? new NetworkSpeedSnapshot(0, 0, _snapshot.TotalBytesReceived, _snapshot.TotalBytesSent, _snapshot.AdapterName, _snapshot.IsConnected)
                : _snapshot;
            WidgetTrafficGraph.UpdateData(history, effectiveSnapshot);
        }
    }

    /// <summary>
    /// Resizes the opaque card and reveals the new readings on the same easing curve.
    /// </summary>
    private void AnimateLayoutChange(double width, double height, double left, double top)
    {
        var targetWidth = LayoutWidth;
        // Measure the card without resizing the HWND. Applying the destination to the
        // window before starting the animation makes its children jump there and back.
        WidgetCard.Measure(new System.Windows.Size(targetWidth, double.PositiveInfinity));
        var dpi = VisualTreeHelper.GetDpi(this);
        var targetHeight = Math.Ceiling(WidgetCard.DesiredSize.Height * dpi.DpiScaleY) / dpi.DpiScaleY;
        var area = WorkAreaMaximize.GetWorkAreaDip(this);
        var targetLeft = Math.Clamp(left, area.Left, Math.Max(area.Left, area.Right - targetWidth));
        var targetTop = Math.Clamp(top, area.Top, Math.Max(area.Top, area.Bottom - targetHeight));
        _layoutTransitionActive = true;
        var version = ++_layoutTransitionVersion;

        DoubleAnimation Motion(double from, double to) => new(from, to, LayoutChangeDuration)
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
            FillBehavior = FillBehavior.HoldEnd
        };

        var heightAnimation = Motion(height, targetHeight);
        heightAnimation.Completed += (_, _) =>
        {
            if (version != _layoutTransitionVersion) return;
            StopLayoutTransition();
            UpdateLayout();
            MoveOnScreen(Left, Top);
        };
        BeginAnimation(WidthProperty, Motion(width, targetWidth));
        BeginAnimation(LeftProperty, Motion(left, targetLeft));
        BeginAnimation(TopProperty, Motion(top, targetTop));
        BeginAnimation(HeightProperty, heightAnimation);
        // Install clocks first, then their base values: changing the base width first
        // would synchronously resize the native window before the first animation frame.
        Width = targetWidth;
        Height = targetHeight;
        Left = targetLeft;
        Top = targetTop;
    }

    private void StopLayoutTransition(bool preserveCurrentBounds = false)
    {
        ++_layoutTransitionVersion;
        if (preserveCurrentBounds)
        {
            var width = ActualWidth;
            var height = ActualHeight;
            var left = Left;
            var top = Top;
            _layoutTransitionActive = true;
            SizeToContent = SizeToContent.Manual;
            Width = width;
            Height = height;
            Left = left;
            Top = top;
        }
        BeginAnimation(WidthProperty, null);
        BeginAnimation(HeightProperty, null);
        BeginAnimation(LeftProperty, null);
        BeginAnimation(TopProperty, null);
        if (!preserveCurrentBounds)
        {
            // Keep resize callbacks suspended until every clock has released its property.
            SizeToContent = SizeToContent.Height;
            _layoutTransitionActive = false;
        }
    }

    /// <summary>
    /// Changes the window width while <see cref="Window.SizeToContent"/> is
    /// <c>Height</c>. With a WindowChrome attached, WPF keeps the HWND at its
    /// measured width in that mode and ignores a later <see cref="Window.Width"/>;
    /// switching to manual sizing for the update applies the new width, and
    /// restoring the height-only mode keeps the card hugging its content vertically.
    /// </summary>
    private void ResizeWidth(double width)
    {
        if (Math.Abs(Width - width) < 0.5) return;

        SizeToContent = SizeToContent.Manual;
        Width = width;
        UpdateLayout();
        SizeToContent = SizeToContent.Height;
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
    /// The mini view shows both speeds stacked, each with its own activity LED.
    /// A LED lights at full brightness with a halo while its direction carries
    /// traffic, and decays a step per tick back to a dim dot when idle, so a
    /// steady flow reads as a steady blink instead of a solid light.
    /// </summary>
    private void UpdateMiniView()
    {
        if (!_miniMode) return;

        _miniDownPulse = NextLedPulse(_currentDown, _miniDownPulse);
        _miniUpPulse = NextLedPulse(_currentUp, _miniUpPulse);

        MiniDownValueText.Text = NetworkSpeedService.FormatSpeed(_currentDown);
        MiniUpValueText.Text = NetworkSpeedService.FormatSpeed(_currentUp);

        // The core dot follows the blink; the halo only shows on the bright half
        // of the cycle, so the pulse reads at a glance even at a distance.
        MiniDownLed.Opacity = _miniDownPulse;
        MiniUpLed.Opacity = _miniUpPulse;
        MiniDownLedHalo.Opacity = _miniDownPulse >= 0.9 ? 0.4 : 0;
        MiniUpLedHalo.Opacity = _miniUpPulse >= 0.9 ? 0.4 : 0;
    }

    /// <summary>
    /// One tick of an activity LED. While the direction carries traffic the LED
    /// alternates between full and a mid level, so a steady flow blinks instead
    /// of burning solid; when the direction goes idle it decays to the resting
    /// level. Pure so the blink curve can be pinned without a window.
    /// </summary>
    internal static double NextLedPulse(double bytesPerSecond, double previous)
    {
        const double activityFloor = 1.0;
        const double bright = 1.0;
        const double dim = 0.45;
        const double step = 0.35;
        const double resting = 0.25;

        if (bytesPerSecond > activityFloor)
            return previous >= (bright + dim) / 2 ? dim : bright;

        return Math.Max(resting, previous - step);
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
        // the mini view also changes the width, which can push it past the right edge. During a
        // view transition the animation owns the bounds, so the re-clamp waits for it to finish.
        if (_positionApplied && !_layoutTransitionActive && (e.HeightChanged || e.WidthChanged))
            MoveOnScreen(Left, Top);
    }

    private void Widget_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        StopLayoutTransition();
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

    private void WidgetShortcutsItem_Click(object sender, RoutedEventArgs e) =>
        OpenKeyboardShortcutsRequested?.Invoke();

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

    private void WidgetViewItem_Click(object sender, RoutedEventArgs e)
    {
        var view = ReferenceEquals(sender, WidgetMiniItem) ? WidgetView.Mini
            : ReferenceEquals(sender, WidgetCompactItem) ? WidgetView.Compact
            : WidgetView.Full;
        SetView(view);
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

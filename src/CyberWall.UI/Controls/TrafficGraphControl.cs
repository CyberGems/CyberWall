using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using CyberWall.Common.I18n;
using CyberWall.UI.Services;
using Point = System.Windows.Point;
using Color = System.Windows.Media.Color;
using Brush = System.Windows.Media.Brush;
using Pen = System.Windows.Media.Pen;
using Brushes = System.Windows.Media.Brushes;
using FontFamily = System.Windows.Media.FontFamily;
using MouseEventArgs = System.Windows.Input.MouseEventArgs;

namespace CyberWall.UI.Controls;

/// <summary>
/// High-performance animated network traffic graph control.
/// Renders smooth GlassWire-style organic splines with glowing gradient fills,
/// continuous hardware-accelerated sliding animation, grid lines, and interactive hover inspection.
/// Supports 1-minute (60s) and 5-minute (300s) views, pause/freeze inspection, and crisp vector typography.
/// </summary>
public class TrafficGraphControl : AnimatedHistoryGraph
{
    public static readonly DependencyProperty DownloadColorProperty = DependencyProperty.Register(
        nameof(DownloadColor), typeof(Color), typeof(TrafficGraphControl),
        new FrameworkPropertyMetadata(Color.FromRgb(0, 229, 255), FrameworkPropertyMetadataOptions.AffectsRender, OnPaintsChanged));

    public static readonly DependencyProperty UploadColorProperty = DependencyProperty.Register(
        nameof(UploadColor), typeof(Color), typeof(TrafficGraphControl),
        new FrameworkPropertyMetadata(Color.FromRgb(34, 197, 94), FrameworkPropertyMetadataOptions.AffectsRender, OnPaintsChanged));

    public static readonly DependencyProperty MaxSamplesProperty = DependencyProperty.Register(
        nameof(MaxSamples), typeof(int), typeof(TrafficGraphControl),
        new FrameworkPropertyMetadata(60, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty CompactModeProperty = DependencyProperty.Register(
        nameof(CompactMode), typeof(bool), typeof(TrafficGraphControl),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty ShowGridProperty = DependencyProperty.Register(
        nameof(ShowGrid), typeof(bool), typeof(TrafficGraphControl),
        new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty ShowTimeLabelsProperty = DependencyProperty.Register(
        nameof(ShowTimeLabels), typeof(bool), typeof(TrafficGraphControl),
        new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty ShowHoverInspectionProperty = DependencyProperty.Register(
        nameof(ShowHoverInspection), typeof(bool), typeof(TrafficGraphControl),
        new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty ShowScaleLabelsProperty = DependencyProperty.Register(
        nameof(ShowScaleLabels), typeof(bool), typeof(TrafficGraphControl),
        new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty PlotBackgroundProperty = DependencyProperty.Register(
        nameof(PlotBackground), typeof(Brush), typeof(TrafficGraphControl),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty PlotBorderBrushProperty = DependencyProperty.Register(
        nameof(PlotBorderBrush), typeof(Brush), typeof(TrafficGraphControl),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty ShowPlotBorderProperty = DependencyProperty.Register(
        nameof(ShowPlotBorder), typeof(bool), typeof(TrafficGraphControl),
        new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.Register(
        nameof(CornerRadius), typeof(double), typeof(TrafficGraphControl),
        new FrameworkPropertyMetadata(8.0, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty ShowDownloadProperty = DependencyProperty.Register(
        nameof(ShowDownload), typeof(bool), typeof(TrafficGraphControl),
        new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty ShowUploadProperty = DependencyProperty.Register(
        nameof(ShowUpload), typeof(bool), typeof(TrafficGraphControl),
        new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty PausedBadgeTopOffsetProperty = DependencyProperty.Register(
        nameof(PausedBadgeTopOffset), typeof(double), typeof(TrafficGraphControl),
        new FrameworkPropertyMetadata(8.0, FrameworkPropertyMetadataOptions.AffectsRender));

    public Color DownloadColor
    {
        get => (Color)GetValue(DownloadColorProperty);
        set => SetValue(DownloadColorProperty, value);
    }

    public Color UploadColor
    {
        get => (Color)GetValue(UploadColorProperty);
        set => SetValue(UploadColorProperty, value);
    }

    /// <summary>
    /// When true, the paint colors come from the theme resources
    /// (TrafficDownBrush / TrafficUploadBrush) and repaint on every theme or
    /// accent change. When false, the explicit DownloadColor/UploadColor keep
    /// the old fixed behavior for callers that need a constant.
    /// </summary>
    public bool ThemePaintColors
    {
        get => (bool)GetValue(ThemePaintColorsProperty);
        set => SetValue(ThemePaintColorsProperty, value);
    }

    public static readonly DependencyProperty ThemePaintColorsProperty =
        DependencyProperty.Register(
            nameof(ThemePaintColors), typeof(bool), typeof(TrafficGraphControl),
            new PropertyMetadata(false, OnThemePaintColorsChanged));

    private static void OnThemePaintColorsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TrafficGraphControl c)
        {
            c._cachedDownColor = null;
            c._cachedUpColor = null;
            c._chromeStale = true;
            if (c.IsLoaded)
            {
                if (c.ThemePaintColors) c.SubscribeThemePaint();
                else c.UnsubscribeThemePaint();
            }
            c.InvalidateVisual();
        }
    }

    private static Color ThemeColor(string resourceKey, Color fallback)
    {
        if (System.Windows.Application.Current?.Resources[resourceKey] is SolidColorBrush brush)
            return brush.Color;
        return fallback;
    }

    private Color ResolvedDownloadColor =>
        ThemePaintColors ? ThemeColor("TrafficDownBrush", Color.FromRgb(0, 229, 255)) : DownloadColor;

    private Color ResolvedUploadColor =>
        ThemePaintColors ? ThemeColor("TrafficUploadBrush", Color.FromRgb(34, 197, 94)) : UploadColor;

    private void SyncThemePaintColors()
    {
        if (!ThemePaintColors) return;
        // TintChanged is a static event, so it can reach a control that belongs to
        // another dispatcher (tests host windows on their own STA threads). Touching
        // a DependencyObject from the wrong thread throws, so skip those.
        if (!Dispatcher.CheckAccess()) return;
        var down = ResolvedDownloadColor;
        var up = ResolvedUploadColor;
        if (DownloadColor != down) SetValue(DownloadColorProperty, down);
        if (UploadColor != up) SetValue(UploadColorProperty, up);
        _chromeStale = true;
        ApplyThemeChrome();
    }

    /// <summary>
    /// Rebuilds the painted chrome from the active theme, so the plot surface, the grid,
    /// the axis text and the hover tooltip sit on whatever background the app is using.
    /// Frozen brushes are cached and only rebuilt when the theme changes.
    /// </summary>
    private void ApplyThemeChrome()
    {
        _chromeStale = false;
        if (!ThemePaintColors) return;

        var res = System.Windows.Application.Current?.Resources;
        if (res == null) return;

        Color Read(string key, Color fallback) => res[key] is SolidColorBrush b ? b.Color : fallback;

        var surface = Read("HeaderBgBrush", Color.FromRgb(24, 30, 43));
        var border = Read("BorderBrush", Color.FromRgb(42, 67, 106));
        var subText = Read("SubTextBrush", Color.FromRgb(139, 162, 196));
        var text = Read("TextBrush", Color.FromRgb(238, 242, 246));
        var accent = Read("AccentBrush", Color.FromRgb(0, 229, 255));
        var panel = Read("CardSecondaryBrush", Color.FromRgb(26, 32, 45));
        var warn = Read("BadgeWarnFgBrush", Color.FromRgb(251, 146, 60));

        _plotBg = CreateBrush(surface);
        _plotBorderPen = CreatePen(CreateBrush(border), 1.0);
        // A whisper of the text color: visible on a light surface, never a hard line
        // on a dark one.
        _gridPen = CreatePen(CreateBrush(Color.FromArgb(30, text.R, text.G, text.B)), 1.0);
        _axisText = CreateBrush(subText);
        _axisAccent = CreateBrush(accent);
        _clockPen = CreatePen(_axisText, 1.1);
        _tooltipBg = CreateBrush(Color.FromArgb(244, panel.R, panel.G, panel.B));
        _tooltipBorderPen = CreatePen(CreateBrush(border), 1.0);
        _pausedBg = CreateBrush(Color.FromArgb(240, panel.R, panel.G, panel.B));
        _pausedBorderPen = CreatePen(CreateBrush(warn), 1.0);
        _pausedText = CreateBrush(warn);
    }

    private void SubscribeThemePaint()
    {
        if (_themePaintSubscribed) return;
        ThemeManager.TintChanged += SyncThemePaintColors;
        _themePaintSubscribed = true;
    }

    private void UnsubscribeThemePaint()
    {
        if (!_themePaintSubscribed) return;
        ThemeManager.TintChanged -= SyncThemePaintColors;
        _themePaintSubscribed = false;
    }

    protected override void OnInitialized(EventArgs e)
    {
        base.OnInitialized(e);
        // Subscribe while the control is in a live tree and drop the handler on
        // unload, so a discarded control is never rooted by the static event.
        Loaded += OnGraphLoaded;
        Unloaded += OnGraphUnloaded;
    }

    private void OnGraphLoaded(object sender, RoutedEventArgs e)
    {
        SubscribeThemePaint();
        SyncThemePaintColors();
        InvalidateVisual();
    }

    private void OnGraphUnloaded(object sender, RoutedEventArgs e) => UnsubscribeThemePaint();

    public int MaxSamples
    {
        get => (int)GetValue(MaxSamplesProperty);
        set => SetValue(MaxSamplesProperty, value);
    }

    public bool CompactMode
    {
        get => (bool)GetValue(CompactModeProperty);
        set => SetValue(CompactModeProperty, value);
    }

    public bool ShowGrid
    {
        get => (bool)GetValue(ShowGridProperty);
        set => SetValue(ShowGridProperty, value);
    }

    public bool ShowTimeLabels
    {
        get => (bool)GetValue(ShowTimeLabelsProperty);
        set => SetValue(ShowTimeLabelsProperty, value);
    }

    public bool ShowHoverInspection
    {
        get => (bool)GetValue(ShowHoverInspectionProperty);
        set => SetValue(ShowHoverInspectionProperty, value);
    }

    public bool ShowScaleLabels
    {
        get => (bool)GetValue(ShowScaleLabelsProperty);
        set => SetValue(ShowScaleLabelsProperty, value);
    }

    public Brush? PlotBackground
    {
        get => (Brush?)GetValue(PlotBackgroundProperty);
        set => SetValue(PlotBackgroundProperty, value);
    }

    public Brush? PlotBorderBrush
    {
        get => (Brush?)GetValue(PlotBorderBrushProperty);
        set => SetValue(PlotBorderBrushProperty, value);
    }

    public bool ShowPlotBorder
    {
        get => (bool)GetValue(ShowPlotBorderProperty);
        set => SetValue(ShowPlotBorderProperty, value);
    }

    public double CornerRadius
    {
        get => (double)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    public bool ShowDownload
    {
        get => (bool)GetValue(ShowDownloadProperty);
        set => SetValue(ShowDownloadProperty, value);
    }

    public double PausedBadgeTopOffset
    {
        get => (double)GetValue(PausedBadgeTopOffsetProperty);
        set => SetValue(PausedBadgeTopOffsetProperty, value);
    }

    public bool ShowUpload
    {
        get => (bool)GetValue(ShowUploadProperty);
        set => SetValue(ShowUploadProperty, value);
    }

    public double? ExternalMaxScale { get; set; }

    public bool IsPaused
    {
        get => _isPaused;
        set
        {
            if (_isPaused != value)
            {
                _isPaused = value;
                IsAnimationEnabled = !_isPaused;
                InvalidateVisual();
            }
        }
    }

    public double CurrentMaxScale => _targetMax;

    private bool _isPaused;
    private float[]? _downSeries;
    private float[]? _upSeries;
    private double _targetMax = 32.0 * 1024.0;
    private double _renderedMax = 32.0 * 1024.0;

    private readonly TrafficSeriesDrawing _downDrawing = new();
    private readonly TrafficSeriesDrawing _upDrawing = new();

    private Point? _hoverPos;
    private long _lastHoverRenderTimestamp;

    private Color? _cachedDownColor;
    private Color? _cachedUpColor;
    private bool _themePaintSubscribed;
    private Brush? _downFill;
    private Pen? _downPen;
    private Brush? _upFill;
    private Pen? _upPen;

    private static readonly Typeface AxisTypeface = new(
        new FontFamily("Segoe UI Variable Text, Segoe UI, -apple-system, Roboto, sans-serif"),
        FontStyles.Normal,
        FontWeights.Normal,
        FontStretches.Normal);

    private static readonly Typeface AxisBoldTypeface = new(
        new FontFamily("Segoe UI Variable Text, Segoe UI, -apple-system, Roboto, sans-serif"),
        FontStyles.Normal,
        FontWeights.SemiBold,
        FontStretches.Normal);

    // Fallbacks for callers that pin their own colors (ThemePaintColors = false).
    private static readonly SolidColorBrush LegacyPlotBgBrush = CreateBrush(Color.FromRgb(17, 28, 46));
    private static readonly SolidColorBrush LegacyBorderBrush = CreateBrush(Color.FromArgb(50, 42, 67, 106));
    private static readonly Pen LegacyPlotBorderPen = CreatePen(LegacyBorderBrush, 1.0);
    private static readonly SolidColorBrush LegacyGridBrush = CreateBrush(Color.FromArgb(20, 255, 255, 255));
    private static readonly Pen LegacyGridPen = CreatePen(LegacyGridBrush, 1.0);
    private static readonly SolidColorBrush LegacyAxisTextBrush = CreateBrush(Color.FromRgb(139, 162, 196));
    private static readonly Pen LegacyClockPen = CreatePen(LegacyAxisTextBrush, 1.1);
    private static readonly SolidColorBrush LegacyAxisAccentBrush = CreateBrush(Color.FromRgb(0, 229, 255));
    private static readonly SolidColorBrush LegacyTooltipBgBrush = CreateBrush(Color.FromArgb(235, 12, 20, 36));
    private static readonly SolidColorBrush LegacyTooltipBorderBrush = CreateBrush(Color.FromArgb(120, 42, 67, 106));
    private static readonly Pen LegacyTooltipBorderPen = CreatePen(LegacyTooltipBorderBrush, 1.0);
    private static readonly SolidColorBrush WhiteBrush = CreateBrush(Colors.White);

    private static readonly SolidColorBrush LegacyPausedBgBrush = CreateBrush(Color.FromArgb(230, 45, 26, 12));
    private static readonly SolidColorBrush LegacyPausedBorderBrush = CreateBrush(Color.FromRgb(245, 158, 11));
    private static readonly Pen LegacyPausedBorderPen = CreatePen(LegacyPausedBorderBrush, 1.0);
    private static readonly SolidColorBrush LegacyPausedTextBrush = CreateBrush(Color.FromRgb(251, 191, 36));

    // Painted chrome. Seeded with the legacy values so a control that opts out of theme
    // painting looks exactly as it did before, then replaced from the palette on load.
    private Brush _plotBg = LegacyPlotBgBrush;
    private Pen? _plotBorderPen = LegacyPlotBorderPen;
    private Pen _gridPen = LegacyGridPen;
    private Brush _axisText = LegacyAxisTextBrush;
    private Brush _axisAccent = LegacyAxisAccentBrush;
    private Brush _tooltipBg = LegacyTooltipBgBrush;
    private Pen _tooltipBorderPen = LegacyTooltipBorderPen;
    private Pen _clockPen = LegacyClockPen;
    private Brush _pausedBg = LegacyPausedBgBrush;
    private Pen _pausedBorderPen = LegacyPausedBorderPen;
    private Brush _pausedText = LegacyPausedTextBrush;
    private bool _chromeStale = true;

    public TrafficGraphControl()
    {
        SnapsToDevicePixels = true;
        ClipToBounds = true;
    }

    public void RefreshLanguage()
    {
        InvalidateVisual();
    }

    /// <summary>
    /// Clears cached telemetry series and smooth scale state immediately (e.g. when switching active adapters).
    /// </summary>
    public void Reset(NetworkSpeedSnapshot snapshot) =>
        SwitchTimeframe(MaxSamples, Array.Empty<TrafficHistoryPoint>(), snapshot);

    /// <summary>
    /// Switches the time window (e.g. 60s vs 300s) instantaneously, immediately recalculating the series,
    /// scale ceiling, and baseline state so there is zero freeze or delay.
    /// </summary>
    public void SwitchTimeframe(int newMaxSamples, IReadOnlyList<TrafficHistoryPoint> history, NetworkSpeedSnapshot snapshot)
    {
        MaxSamples = newMaxSamples;
        int capacity = Math.Max(2, newMaxSamples);

        var down = new float[capacity];
        var up = new float[capacity];

        int historyCount = history.Count;
        int offset = capacity - historyCount;

        for (int i = 0; i < historyCount; i++)
        {
            int slot = offset + i;
            if (slot >= 0 && slot < capacity)
            {
                down[slot] = (float)history[i].DownloadBps;
                up[slot] = (float)history[i].UploadBps;
            }
        }

        down[capacity - 1] = (float)snapshot.DownloadBps;
        up[capacity - 1] = (float)snapshot.UploadBps;

        // Auto-scale with 15% headroom and a 32 KB/s minimum ceiling
        if (ExternalMaxScale.HasValue)
        {
            _targetMax = Math.Max(32.0 * 1024.0, ExternalMaxScale.Value);
        }
        else
        {
            double maxRate = 32.0 * 1024.0;
            for (int i = 0; i < capacity; i++)
            {
                if (ShowDownload && down[i] > maxRate) maxRate = down[i];
                if (ShowUpload && up[i] > maxRate) maxRate = up[i];
            }
            _targetMax = maxRate * 1.15;
        }
        _renderedMax = _targetMax;

        _downSeries = down;
        _upSeries = up;

        _downDrawing.Reset();
        _upDrawing.Reset();

        SetCurrentState(snapshot, down, up, capacity);
        InvalidateVisual();
    }

    public void UpdateData(IReadOnlyList<TrafficHistoryPoint> history, NetworkSpeedSnapshot snapshot)
    {
        if (_isPaused) return;

        int capacity = Math.Max(2, MaxSamples);
        var down = new float[capacity];
        var up = new float[capacity];

        int historyCount = history.Count;
        int offset = capacity - historyCount;

        for (int i = 0; i < historyCount; i++)
        {
            int slot = offset + i;
            if (slot >= 0 && slot < capacity)
            {
                down[slot] = (float)history[i].DownloadBps;
                up[slot] = (float)history[i].UploadBps;
            }
        }

        // Ensure the latest point reflects the real-time snapshot
        down[capacity - 1] = (float)snapshot.DownloadBps;
        up[capacity - 1] = (float)snapshot.UploadBps;

        // Auto-scale with 15% headroom and a 32 KB/s minimum ceiling
        if (ExternalMaxScale.HasValue)
        {
            _targetMax = Math.Max(32.0 * 1024.0, ExternalMaxScale.Value);
        }
        else
        {
            double maxRate = 32.0 * 1024.0;
            for (int i = 0; i < capacity; i++)
            {
                if (ShowDownload && down[i] > maxRate) maxRate = down[i];
                if (ShowUpload && up[i] > maxRate) maxRate = up[i];
            }
            _targetMax = maxRate * 1.15;
        }

        if (Math.Abs(_renderedMax - 32.0 * 1024.0) < 1.0)
        {
            _renderedMax = _targetMax;
        }

        _downSeries = down;
        _upSeries = up;

        BeginSample(snapshot, TimeSpan.FromSeconds(1), down, up, capacity);
    }

    protected override void OnAnimationFrame(double elapsedSeconds, bool finished)
    {
        if (_isPaused) return;
        if (finished || Math.Abs(_targetMax - _renderedMax) < 1.0)
        {
            _renderedMax = _targetMax;
            return;
        }
        // Smooth scale transition so scale adjustments don't jump vertically
        _renderedMax += (_targetMax - _renderedMax) * 0.18;
    }

    protected internal override bool HasVisualMotion(float[]? primary, float[]? secondary, int capacity) =>
        base.HasVisualMotion(primary, secondary, capacity) || Math.Abs(_targetMax - _renderedMax) >= 1.0;

    protected internal override bool HasVisualDelta(
        float[]? previousPrimary,
        float[]? previousSecondary,
        float[]? primary,
        float[]? secondary,
        int capacity) =>
        base.HasVisualDelta(previousPrimary, previousSecondary, primary, secondary, capacity) ||
        Math.Abs(_targetMax - _renderedMax) >= 1.0;

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!ShowHoverInspection) return;

        _hoverPos = e.GetPosition(this);
        var now = Stopwatch.GetTimestamp();
        if ((now - _lastHoverRenderTimestamp) * 60 < Stopwatch.Frequency)
        {
            return;
        }

        _lastHoverRenderTimestamp = now;
        InvalidateVisual();
    }

    protected override void OnMouseLeave(MouseEventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hoverPos.HasValue)
        {
            _hoverPos = null;
            InvalidateVisual();
        }
    }

    [SuppressMessage("Naming", "CA1725", Justification = "The parameter name is part of the WPF override contract.")]
    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);

        double w = ActualWidth;
        double h = ActualHeight;
        if (w < 20 || h < 10) return;

        EnsurePaints();
        if (ThemePaintColors && _chromeStale) ApplyThemeChrome();

        double timeAxisHeight = (ShowTimeLabels && !CompactMode) ? 19.0 : 0.0;
        double plotWidth = w;
        double plotHeight = Math.Max(10.0, h - timeAxisHeight);
        var plotRect = new Rect(0, 0, plotWidth, plotHeight);

        // 1. Draw Plot Card Background and subtle border
        var bgBrush = PlotBackground ?? (CompactMode ? Brushes.Transparent : _plotBg);
        var borderPen = ShowPlotBorder
            ? (PlotBorderBrush != null ? new Pen(PlotBorderBrush, 1.0) : _plotBorderPen)
            : null;

        if (bgBrush != Brushes.Transparent || borderPen != null)
        {
            dc.DrawRoundedRectangle(bgBrush, borderPen, plotRect, CornerRadius, CornerRadius);
        }

        // 2. Draw Subtle Grid Lines & Scale Markers
        double currentMax = _renderedMax > 0 ? _renderedMax : 32.0 * 1024.0;
        var dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;

        if (ShowGrid)
        {
            // Horizontal reference lines (25%, 50%, 75%)
            for (int step = 1; step <= 3; step++)
            {
                double gy = plotRect.Bottom - (step * 0.25 * plotHeight);
                dc.DrawLine(_gridPen, new Point(plotRect.Left + 1, gy), new Point(plotRect.Right - 1, gy));

                // Scale value label on the 50% line if scale labels are enabled
                if (ShowScaleLabels && !CompactMode && step == 2)
                {
                    string scaleStr = NetworkSpeedService.FormatSpeed(currentMax * 0.5);
                    var scaleFt = new FormattedText(
                        scaleStr,
                        CultureInfo.CurrentCulture,
                        System.Windows.FlowDirection.LeftToRight,
                        AxisTypeface,
                        9.0,
                        _axisText,
                        dpi);
                    dc.DrawText(scaleFt, new Point(plotRect.Right - scaleFt.Width - 8, gy - scaleFt.Height - 2));
                }
            }

            // Subtle vertical division lines
            if (!CompactMode)
            {
                int vSteps = MaxSamples > 60 ? 5 : 4;
                for (int step = 1; step < vSteps; step++)
                {
                    double gx = plotRect.Left + ((double)step / vSteps * plotWidth);
                    dc.DrawLine(_gridPen, new Point(gx, plotRect.Top + 1), new Point(gx, plotRect.Bottom - 1));
                }
            }
        }

        // 3. Clip and Render Data Curves
        int capacity = Math.Max(2, MaxSamples);
        double clipRadius = Math.Max(0.0, CornerRadius - 1.0);
        var clipGeo = new RectangleGeometry(new Rect(plotRect.Left + 1, plotRect.Top + 1, Math.Max(0, plotRect.Width - 2), Math.Max(0, plotRect.Height - 2)), clipRadius, clipRadius);
        dc.PushClip(clipGeo);

        SetHistoryWidth(plotWidth, capacity);
        dc.PushTransform(HistoryTransform);

        // Draw Download Spline (Cyan Glow)
        if (ShowDownload && _downSeries != null && _downSeries.Length > 0)
        {
            _downDrawing.Draw(dc, _downSeries, plotRect, currentMax, capacity, PrimaryPrefix, _downFill, _downPen);
        }

        // Draw Upload Spline (Emerald Green Glow)
        if (ShowUpload && _upSeries != null && _upSeries.Length > 0)
        {
            _upDrawing.Draw(dc, _upSeries, plotRect, currentMax, capacity, SecondaryPrefix, _upFill, _upPen);
        }

        dc.Pop(); // HistoryTransform
        dc.Pop(); // Clip

        // 3b. Render Paused Badge inside plot area if paused
        if (_isPaused)
        {
            string pauseText = "⏸ " + Strings.T("ChartPausedBadge");
            var pauseFt = new FormattedText(
                pauseText,
                CultureInfo.CurrentCulture,
                System.Windows.FlowDirection.LeftToRight,
                AxisBoldTypeface,
                9.5,
                _pausedText,
                dpi);

            double badgeWidth = pauseFt.Width + 14;
            double badgeHeight = pauseFt.Height + 5;
            double badgeTop = Math.Min(
                plotRect.Top + PausedBadgeTopOffset,
                Math.Max(plotRect.Top + 2, plotRect.Bottom - badgeHeight - 4));
            var badgeRect = new Rect(plotRect.Left + 10, badgeTop, badgeWidth, badgeHeight);
            dc.DrawRoundedRectangle(_pausedBg, _pausedBorderPen, badgeRect, 5, 5);
            dc.DrawText(pauseFt, new Point(badgeRect.Left + 7, badgeRect.Top + 2.5));
        }

        // 4. Render Time Axis Labels Below Graph
        if (ShowTimeLabels && !CompactMode)
        {
            double textY = plotRect.Bottom + 4;

            if (MaxSamples <= 60)
            {
                // 1-minute scale
                var ft60 = new FormattedText("-60s", CultureInfo.CurrentCulture, System.Windows.FlowDirection.LeftToRight, AxisTypeface, 9.5, _axisText, dpi);
                dc.DrawText(ft60, new Point(plotRect.Left + 4, textY));

                var ft45 = new FormattedText("-45s", CultureInfo.CurrentCulture, System.Windows.FlowDirection.LeftToRight, AxisTypeface, 9.5, _axisText, dpi);
                dc.DrawText(ft45, new Point(plotRect.Left + (plotWidth * 0.25) - (ft45.Width / 2.0), textY));

                var ft30 = new FormattedText("-30s", CultureInfo.CurrentCulture, System.Windows.FlowDirection.LeftToRight, AxisTypeface, 9.5, _axisText, dpi);
                dc.DrawText(ft30, new Point(plotRect.Left + (plotWidth * 0.50) - (ft30.Width / 2.0), textY));

                var ft15 = new FormattedText("-15s", CultureInfo.CurrentCulture, System.Windows.FlowDirection.LeftToRight, AxisTypeface, 9.5, _axisText, dpi);
                dc.DrawText(ft15, new Point(plotRect.Left + (plotWidth * 0.75) - (ft15.Width / 2.0), textY));
            }
            else if (MaxSamples <= 300)
            {
                // 5-minute scale (300s): ticks at -5m, -4m, -3m, -2m, -1m, Ahora
                string[] labels = { "-5m", "-4m", "-3m", "-2m", "-1m" };
                for (int i = 0; i < 5; i++)
                {
                    double ratio = i / 5.0;
                    var ft = new FormattedText(labels[i], CultureInfo.CurrentCulture, System.Windows.FlowDirection.LeftToRight, AxisTypeface, 9.5, _axisText, dpi);
                    double posX = i == 0 ? plotRect.Left + 4 : plotRect.Left + (plotWidth * ratio) - (ft.Width / 2.0);
                    dc.DrawText(ft, new Point(posX, textY));
                }
            }
            else
            {
                // 10-minute scale (600s): ticks at -10m, -8m, -6m, -4m, -2m, Ahora
                string[] labels = { "-10m", "-8m", "-6m", "-4m", "-2m" };
                for (int i = 0; i < 5; i++)
                {
                    double ratio = i / 5.0;
                    var ft = new FormattedText(labels[i], CultureInfo.CurrentCulture, System.Windows.FlowDirection.LeftToRight, AxisTypeface, 9.5, _axisText, dpi);
                    double posX = i == 0 ? plotRect.Left + 4 : plotRect.Left + (plotWidth * ratio) - (ft.Width / 2.0);
                    dc.DrawText(ft, new Point(posX, textY));
                }
            }

            // Ahora / Now
            string nowLabel = Strings.T("TimeNow");
            var ftNow = new FormattedText(nowLabel, CultureInfo.CurrentCulture, System.Windows.FlowDirection.LeftToRight, AxisBoldTypeface, 9.5, _axisAccent, dpi);
            dc.DrawText(ftNow, new Point(plotRect.Right - ftNow.Width - 4, textY));
        }

        // 5. Interactive Hover Guide & Floating Tooltip Pill
        if (_hoverPos.HasValue && ShowHoverInspection && _downSeries != null && _downSeries.Length > 0)
        {
            double mx = _hoverPos.Value.X;
            if (mx >= plotRect.Left && mx <= plotRect.Right)
            {
                double stepX = plotWidth / (capacity - 1);
                int count = _downSeries.Length;
                double startX = plotRect.Left + plotWidth - (count - 1) * stepX;
                int hoverIdx = (int)Math.Round((mx - HistoryOffset - startX) / stepX);

                if (hoverIdx >= 0 && hoverIdx < count)
                {
                    double ptX = startX + hoverIdx * stepX + HistoryOffset;
                    float downVal = _downSeries[hoverIdx];
                    float upVal = _upSeries != null && hoverIdx < _upSeries.Length ? _upSeries[hoverIdx] : 0f;

                    // Draw vertical guide line
                    var guidePen = new Pen(new SolidColorBrush(Color.FromArgb(140, 255, 255, 255)), 1.0)
                    {
                        DashStyle = DashStyles.Dot
                    };
                    guidePen.Freeze();
                    dc.DrawLine(guidePen, new Point(ptX, plotRect.Top + 2), new Point(ptX, plotRect.Bottom - 2));

                    // Highlight dots on the visible curves
                    double usableH = Math.Max(1.0, plotHeight - 6.0);
                    double normDown = Math.Clamp(downVal / currentMax, 0.0, 1.0);
                    double normUp = Math.Clamp(upVal / currentMax, 0.0, 1.0);
                    double ptYDown = (plotRect.Bottom - 1.0) - (normDown * usableH);
                    double ptYUp = (plotRect.Bottom - 1.0) - (normUp * usableH);

                    SolidColorBrush? downCoreBrush = null;
                    if (ShowDownload)
                    {
                        var downColor = ResolvedDownloadColor;
                        var downHaloBrush = new SolidColorBrush(Color.FromArgb(70, downColor.R, downColor.G, downColor.B));
                        downHaloBrush.Freeze();
                        downCoreBrush = new SolidColorBrush(downColor);
                        downCoreBrush.Freeze();
                        dc.DrawEllipse(downHaloBrush, null, new Point(ptX, ptYDown), 5.5, 5.5);
                        dc.DrawEllipse(downCoreBrush, null, new Point(ptX, ptYDown), 3.0, 3.0);
                        dc.DrawEllipse(WhiteBrush, null, new Point(ptX, ptYDown), 1.2, 1.2);
                    }

                    SolidColorBrush? upCoreBrush = null;
                    if (ShowUpload)
                    {
                        var upColor = ResolvedUploadColor;
                        var upHaloBrush = new SolidColorBrush(Color.FromArgb(70, upColor.R, upColor.G, upColor.B));
                        upHaloBrush.Freeze();
                        upCoreBrush = new SolidColorBrush(upColor);
                        upCoreBrush.Freeze();
                        dc.DrawEllipse(upHaloBrush, null, new Point(ptX, ptYUp), 5.5, 5.5);
                        dc.DrawEllipse(upCoreBrush, null, new Point(ptX, ptYUp), 3.0, 3.0);
                        dc.DrawEllipse(WhiteBrush, null, new Point(ptX, ptYUp), 1.2, 1.2);
                    }

                    // Formatted Tooltip text
                    int secondsAgo = count - 1 - hoverIdx;
                    string timeText = FormatRelativeTime(secondsAgo);

                    var ftTime = new FormattedText(
                        timeText,
                        CultureInfo.CurrentCulture,
                        System.Windows.FlowDirection.LeftToRight,
                        AxisBoldTypeface,
                        9.0,
                        _axisText,
                        dpi);

                    FormattedText? ftDown = (ShowDownload && downCoreBrush != null)
                        ? new FormattedText($"↓ {NetworkSpeedService.FormatSpeed(downVal)}", CultureInfo.CurrentCulture, System.Windows.FlowDirection.LeftToRight, AxisBoldTypeface, 9.5, downCoreBrush, dpi)
                        : null;

                    FormattedText? ftUp = (ShowUpload && upCoreBrush != null)
                        ? new FormattedText($"↑ {NetworkSpeedService.FormatSpeed(upVal)}", CultureInfo.CurrentCulture, System.Windows.FlowDirection.LeftToRight, AxisBoldTypeface, 9.5, upCoreBrush, dpi)
                        : null;

                    if (plotRect.Height < 80)
                    {
                        // Compact 2-line layout
                        double speedsW = (ftDown?.Width ?? 0) + (ftUp != null ? (ftDown != null ? 8.0 : 0) + ftUp.Width : 0);
                        double tipW = Math.Max(ftTime.Width + 14.0, speedsW) + 16.0;
                        double speedH = Math.Max(ftDown?.Height ?? 0, ftUp?.Height ?? 0);
                        double tipH = ftTime.Height + speedH + 9.0;

                        double tipX = ptX + 10;
                        if (tipX + tipW > plotRect.Right - 6) tipX = ptX - tipW - 10;
                        tipX = Math.Clamp(tipX, plotRect.Left + 4, Math.Max(plotRect.Left + 4, plotRect.Right - tipW - 4));
                        double tipY = Math.Clamp(_hoverPos.Value.Y - tipH / 2.0, plotRect.Top + 4, Math.Max(plotRect.Top + 4, plotRect.Bottom - tipH - 4));
                        var tipRect = new Rect(tipX, tipY, tipW, tipH);

                        dc.DrawRoundedRectangle(_tooltipBg, _tooltipBorderPen, tipRect, 5, 5);

                        // Vector clock icon
                        double clockRadius = 3.5;
                        double clockCx = tipRect.Left + 8.5;
                        double clockCy = tipRect.Top + 3.0 + (ftTime.Height / 2.0);
                        dc.DrawEllipse(null, _clockPen, new Point(clockCx, clockCy), clockRadius, clockRadius);
                        dc.DrawLine(_clockPen, new Point(clockCx, clockCy), new Point(clockCx, clockCy - 2.0));
                        dc.DrawLine(_clockPen, new Point(clockCx, clockCy), new Point(clockCx + 1.5, clockCy));

                        dc.DrawText(ftTime, new Point(tipRect.Left + 15.0, tipRect.Top + 2.5));

                        double curX = tipRect.Left + 8.0;
                        double speedY = tipRect.Top + ftTime.Height + 4.5;
                        if (ftDown != null)
                        {
                            dc.DrawText(ftDown, new Point(curX, speedY));
                            curX += ftDown.Width + 8.0;
                        }
                        if (ftUp != null)
                        {
                            dc.DrawText(ftUp, new Point(curX, speedY));
                        }
                    }
                    else
                    {
                        // Standard 3-line layout
                        double maxDataW = Math.Max(ftDown?.Width ?? 0, ftUp?.Width ?? 0);
                        double tipW = Math.Max(ftTime.Width + 15.0, maxDataW) + 18.0;
                        double tipH = ftTime.Height + (ftDown != null ? ftDown.Height + 2.0 : 0) + (ftUp != null ? ftUp.Height + 2.0 : 0) + 12.0;

                        double tipX = ptX + 12;
                        if (tipX + tipW > plotRect.Right - 8) tipX = ptX - tipW - 12;
                        tipX = Math.Clamp(tipX, plotRect.Left + 4, Math.Max(plotRect.Left + 4, plotRect.Right - tipW - 4));
                        double tipY = Math.Clamp(_hoverPos.Value.Y - tipH / 2.0, plotRect.Top + 6, Math.Max(plotRect.Top + 6, plotRect.Bottom - tipH - 6));
                        var tipRect = new Rect(tipX, tipY, tipW, tipH);

                        dc.DrawRoundedRectangle(_tooltipBg, _tooltipBorderPen, tipRect, 6, 6);

                        // Draw crisp vector clock icon
                        double clockRadius = 4.0;
                        double clockLeft = tipX + 8.0;
                        double clockCenterY = tipY + 4.0 + (ftTime.Height / 2.0);
                        var clockCenter = new Point(clockLeft + clockRadius, clockCenterY);

                        dc.DrawEllipse(null, _clockPen, clockCenter, clockRadius, clockRadius);
                        dc.DrawLine(_clockPen, clockCenter, new Point(clockCenter.X, clockCenter.Y - 2.5));
                        dc.DrawLine(_clockPen, clockCenter, new Point(clockCenter.X + 2.0, clockCenter.Y));

                        dc.DrawText(ftTime, new Point(clockLeft + (clockRadius * 2.0) + 5.0, tipY + 4.0));

                        double curY = tipY + 4.0 + ftTime.Height + 2.0;
                        if (ftDown != null)
                        {
                            dc.DrawText(ftDown, new Point(tipX + 8.0, curY));
                            curY += ftDown.Height + 2.0;
                        }
                        if (ftUp != null)
                        {
                            dc.DrawText(ftUp, new Point(tipX + 8.0, curY));
                        }
                    }
                }
            }
        }
    }

    private static string FormatRelativeTime(int secondsAgo)
    {
        if (secondsAgo <= 0) return Strings.T("TimeNow");
        if (secondsAgo < 60) return string.Format(Strings.T("TimeSecondsAgo"), secondsAgo);

        int m = secondsAgo / 60;
        int s = secondsAgo % 60;
        if (s == 0) return string.Format(Strings.T("TimeMinutesAgo"), m);
        return Strings.T("StatsSecondsShort", m, s);
    }

    private static void OnPaintsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TrafficGraphControl c)
        {
            c._cachedDownColor = null;
            c._cachedUpColor = null;
            c.InvalidateVisual();
        }
    }

    private void EnsurePaints()
    {
        // Resolve through the theme, not the property: a control that has not been
        // loaded yet has never run SyncThemePaintColors, and it must still paint the
        // palette instead of the legacy defaults.
        var down = ResolvedDownloadColor;
        if (_cachedDownColor != down)
        {
            _cachedDownColor = down;
            _downFill = CreateGradient(down, 110, 10);
            _downPen = CreatePen(down, 1.8);
        }

        var up = ResolvedUploadColor;
        if (_cachedUpColor != up)
        {
            _cachedUpColor = up;
            _upFill = CreateGradient(up, 115, 12);
            _upPen = CreatePen(up, 1.8);
        }
    }

    private static LinearGradientBrush CreateGradient(Color color, byte topAlpha, byte bottomAlpha)
    {
        var brush = new LinearGradientBrush(
            Color.FromArgb(topAlpha, color.R, color.G, color.B),
            Color.FromArgb(bottomAlpha, color.R, color.G, color.B),
            90.0);
        brush.Freeze();
        return brush;
    }

    private static Pen CreatePen(Color color, double thickness)
    {
        var pen = new Pen(CreateBrush(color), thickness)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round,
            LineJoin = PenLineJoin.Round
        };
        pen.Freeze();
        return pen;
    }

    private static SolidColorBrush CreateBrush(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    private static Pen CreatePen(Brush brush, double thickness)
    {
        var pen = new Pen(brush, thickness);
        pen.Freeze();
        return pen;
    }
}

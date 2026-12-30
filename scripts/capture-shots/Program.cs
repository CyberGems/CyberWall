using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using CyberWall.Common.Geo;
using CyberWall.Common.I18n;
using CyberWall.Common.Models;
using CyberWall.Common.Settings;
using CyberWall.Service.Engine;
using CyberWall.UI;
using CyberWall.UI.Controls;
using CyberWall.UI.Converters;
using CyberWall.UI.Dialogs;
using CyberWall.UI.Popup;
using CyberWall.UI.Services;
using CyberWall.UI.Tray;
using CyberWall.UI.Views;
using DrawingBitmap = System.Drawing.Bitmap;
using DrawingColor = System.Drawing.Color;
using DrawingFont = System.Drawing.Font;
using DrawingFontStyle = System.Drawing.FontStyle;
using DrawingGraphics = System.Drawing.Graphics;
using DrawingGraphicsPath = System.Drawing.Drawing2D.GraphicsPath;
using DrawingPen = System.Drawing.Pen;
using DrawingSolidBrush = System.Drawing.SolidBrush;
using DrawingStringFormat = System.Drawing.StringFormat;
using MediaColor = System.Windows.Media.Color;
using MediaColors = System.Windows.Media.Colors;
using WpfBrush = System.Windows.Media.Brush;
using WpfImage = System.Windows.Controls.Image;

// In-process WPF capture host for CyberWall's 10 website gallery views.
// Seeds realistic CyberGems/developer data strictly in memory (zero elevation,
// zero writes to %ProgramData%\CyberWall, zero settings changes on disk).
//
// Usage: cyberwall-capture <en|es> <outDir>
internal static class Program
{
    private const double MainWidth = 1260;
    private const double MainHeight = 740;
    private const string AdapterName = "Ethernet · CyberGems LAN";

    private sealed record SampleApp(
        string Path,
        string Name,
        string Glyph,
        string BgFrom,
        string BgTo,
        Verdict Verdict,
        Direction Direction,
        string Iso2,
        string[] RecentCountries,
        string Ip,
        int Port,
        int Pid,
        double DownBps,
        double UpBps,
        long BytesIn,
        long BytesOut);

    private static readonly SampleApp[] AllowedApps =
    [
        new(@"C:\Apps\CyberStudio\studio-sync.exe", "CyberStudio Sync", "S", "#0284c7", "#0369a1",
            Verdict.Allow, Direction.Both, "US", ["US", "DE"], "198.51.100.77", 443, 6844,
            6_840_000, 1_180_000, 1_420_000_000, 240_000_000),
        new(@"C:\Apps\CodeStudio\Code.exe", "Code Studio", "</>", "#2563eb", "#1d4ed8",
            Verdict.Allow, Direction.Outbound, "IE", ["IE"], "192.0.2.45", 443, 4120,
            2_150_000, 420_000, 620_000_000, 98_000_000),
        new(@"C:\Apps\CyberGems\CyberFeeds.exe", "CyberFeeds", "R", "#0891b2", "#0e7490",
            Verdict.Allow, Direction.Outbound, "DE", ["DE", "NL"], "198.51.100.112", 443, 4488,
            840_000, 110_000, 310_000_000, 24_000_000),
        new(@"C:\Program Files\Git\cmd\git.exe", "Git for Windows", "G", "#ea580c", "#c2410c",
            Verdict.Allow, Direction.Outbound, "US", ["US"], "192.0.2.18", 443, 3318,
            490_000, 340_000, 185_000_000, 88_000_000),
        new(@"C:\Apps\CyberGems\CyberNotes.exe", "CyberNotes", "N", "#7c3aed", "#6d28d9",
            Verdict.Allow, Direction.Outbound, "ES", ["ES"], "198.51.100.190", 443, 3092,
            180_000, 52_000, 74_000_000, 19_000_000),
        new(@"C:\Apps\CyberGems\CyberPaste.exe", "CyberPaste", "P", "#059669", "#047857",
            Verdict.Allow, Direction.Outbound, "SE", ["SE"], "198.51.100.52", 443, 2740,
            125_000, 28_000, 41_000_000, 12_000_000),
    ];

    private static readonly SampleApp[] BlockedApps =
    [
        new(@"C:\Apps\LegacyUpdater\updater.exe", "LegacyUpdater", "!", "#d97706", "#b45309",
            Verdict.Block, Direction.Both, "CN", ["CN"], "203.0.113.88", 443, 8140, 0, 0, 0, 0),
        new(@"C:\Apps\TelemetryAgent\beacon.exe", "TelemetryAgent", "T", "#dc2626", "#b91c1c",
            Verdict.Block, Direction.Both, "US", ["US"], "203.0.113.19", 443, 7712, 0, 0, 0, 0),
        new(@"C:\Apps\MediaStudio\crash-reporter.exe", "Crash Reporter", "x", "#e11d48", "#be123c",
            Verdict.Block, Direction.Both, "GB", ["GB"], "203.0.113.64", 443, 6640, 0, 0, 0, 0),
        new(@"D:\Archive\Tools\old-sync.exe", "Old Sync Utility", "O", "#475569", "#334155",
            Verdict.Block, Direction.Both, "FR", ["FR"], "203.0.113.142", 8080, 5912, 0, 0, 0, 0),
        new(@"C:\Apps\AdTracker\telemetry.exe", "AdTracker", "A", "#9333ea", "#7e22ce",
            Verdict.Block, Direction.Both, "DE", ["DE"], "203.0.113.201", 9001, 9320, 0, 0, 0, 0),
    ];

    [STAThread]
    private static int Main(string[] args)
    {
        var lang = args.Length > 0 ? args[0].Trim().ToLowerInvariant() : "en";
        var outDir = args.Length > 1 ? Path.GetFullPath(args[1]) : Path.GetFullPath("shots");
        Directory.CreateDirectory(outDir);

        var targetLang = lang == "es" ? Languages.Spanish : Languages.English;
        var culture = System.Globalization.CultureInfo.GetCultureInfo(targetLang.CultureName);
        System.Globalization.CultureInfo.CurrentCulture = culture;
        System.Globalization.CultureInfo.CurrentUICulture = culture;
        System.Globalization.CultureInfo.DefaultThreadCurrentCulture = culture;
        System.Globalization.CultureInfo.DefaultThreadCurrentUICulture = culture;

        var tempProfile = Path.Combine(Path.GetTempPath(), $"cyberwall-capture-profile-{lang}-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempProfile);
        Environment.SetEnvironmentVariable("CYBERWALL_USER_DATA_DIR", tempProfile);

        try
        {
            typeof(App).GetProperty("SkipStartupForTests", BindingFlags.NonPublic | BindingFlags.Static)!
                .SetValue(null, true);

            var app = new App();
            app.InitializeComponent();

            var settings = AppSettings.Load();
            settings.Language = targetLang;
            settings.OnboardingCompleted = true;
            settings.HasSeenTrayPinTip = true;
            settings.TrafficWidgetVisible = false;
            settings.FirewallEnabled = false;
            settings.FirewallMode = FirewallMode.Ask;
            settings.Theme = AppTheme.CyberWall;
            settings.AccentTint = "cyan";
            settings.AllowedRulesExpanded = true;
            settings.BlockedRulesExpanded = true;
            settings.TrafficWidgetShowGraph = true;
            settings.TrafficWidgetShowSession = true;
            settings.TrafficWidgetCompactMode = false;
            settings.TrafficWidgetMiniMode = false;
            settings.MinimizeToTrayOnClose = true;
            settings.RunAtStartup = true;

            typeof(App).GetProperty(nameof(App.Settings))!
                .GetSetMethod(true)!
                .Invoke(null, [settings]);
            Strings.Current = targetLang;
            CyberWall.UI.Localization.Loc.Instance.Refresh();
            ThemeManager.Apply(AppTheme.CyberWall, "cyan");

            // Seed icons, GeoIP cache, live speeds, bandwidth consumers and log entries.
            SeedIcons();
            SeedGeoCache();
            var (history, snapshot) = SeedNetworkSpeed();
            SeedProcessBandwidthAndActivity();
            var logEntries = BuildConnectionLogEntries();

            var win = new MainWindow
            {
                Width = MainWidth,
                Height = MainHeight,
                WindowStartupLocation = WindowStartupLocation.Manual,
                Left = -32000,
                Top = -32000,
                ShowInTaskbar = false,
            };

            win.Show();
            PumpUi(350);

            // Freeze real background samplers (_running = true, timer = Infinite) so Start() becomes a no-op
            // and nothing can ever overwrite our seeded CyberGems LAN telemetry.
            FreezeBackgroundSamplers();
            SeedIcons();
            SeedGeoCache();
            (history, snapshot) = SeedNetworkSpeed();
            SeedProcessBandwidthAndActivity();

            // Force clean visual Protection Active state without modifying Windows Firewall.
            ApplyMainWindowSeeds(win, history, snapshot, logEntries, lang);
            PumpUi(250);

            // 1. main (Default Dark)
            if (Strings.Current != targetLang)
                throw new InvalidOperationException($"ASSERT FAIL: Strings.Current drifted to {Strings.Current.Code} before main-{lang}");
            ApplyTheme(win, AppTheme.CyberWall);
            win.SelectTab(MainTab.Firewall);
            SeedGeoCache();
            ApplyMainWindowSeeds(win, history, snapshot, logEntries, lang);
            ApplyProtectionActiveVisual(win);
            PumpUi(220);
            SeedGeoCache();
            ApplyMainWindowSeeds(win, history, snapshot, logEntries, lang);
            ApplyProtectionActiveVisual(win);
            AssertRuleRowsPopulated(win, $"main-{lang}");
            SaveWindowPng(win, Path.Combine(outDir, $"main-{lang}.png"));

            // 2. main-light
            ApplyTheme(win, AppTheme.Light);
            SeedGeoCache();
            ApplyMainWindowSeeds(win, history, snapshot, logEntries, lang);
            ApplyProtectionActiveVisual(win);
            PumpUi(220);
            SeedGeoCache();
            ApplyMainWindowSeeds(win, history, snapshot, logEntries, lang);
            ApplyProtectionActiveVisual(win);
            AssertRuleRowsPopulated(win, $"main-light-{lang}");
            SaveWindowPng(win, Path.Combine(outDir, $"main-light-{lang}.png"));

            // 3. main-gray
            ApplyTheme(win, AppTheme.Gray);
            SeedGeoCache();
            ApplyMainWindowSeeds(win, history, snapshot, logEntries, lang);
            ApplyProtectionActiveVisual(win);
            PumpUi(220);
            SeedGeoCache();
            ApplyMainWindowSeeds(win, history, snapshot, logEntries, lang);
            ApplyProtectionActiveVisual(win);
            AssertRuleRowsPopulated(win, $"main-gray-{lang}");
            SaveWindowPng(win, Path.Combine(outDir, $"main-gray-{lang}.png"));

            // Back to Default Dark for feature views
            ApplyTheme(win, AppTheme.CyberWall);
            ApplyProtectionActiveVisual(win);

            // 4. traffic
            win.SelectTab(MainTab.TrafficMonitor);
            SeedProcessBandwidthAndActivity();
            SeedTrafficMonitorView(win, history, snapshot);
            PumpUi(220);
            SaveWindowPng(win, Path.Combine(outDir, $"traffic-{lang}.png"));

            // 5. connections
            win.SelectTab(MainTab.ConnectionsLog);
            SeedConnectionsLogView(win, logEntries);
            PumpUi(200);
            SaveWindowPng(win, Path.Combine(outDir, $"connections-{lang}.png"));

            // 6. statistics
            win.SelectTab(MainTab.Statistics);
            SeedStatisticsView(win, logEntries, snapshot);
            PumpUi(200);
            SaveWindowPng(win, Path.Combine(outDir, $"statistics-{lang}.png"));

            // 7. settings (General & Appearance scrolled to top)
            win.SelectTab(MainTab.Settings);
            ScrollSettingsToTop(win);
            PumpUi(220);
            SaveWindowPng(win, Path.Combine(outDir, $"settings-{lang}.png"));

            // 8. prompt (side-by-side single + 3-card stacked PromptStackWindow)
            ApplyTheme(win, AppTheme.CyberWall);
            CapturePrompt(Path.Combine(outDir, $"prompt-{lang}.png"));

            // 9. alerts (FirstActivityToast + AutoBlockToast + 2-card AppInfoToast stack)
            ApplyTheme(win, AppTheme.CyberWall);
            CaptureAlerts(Path.Combine(outDir, $"alerts-{lang}.png"));

            // 10. widget (3x2 transparent showcase: Full top, Compact bottom x Dark/Gray/Light)
            CaptureWidgetShowcase(history, snapshot, Path.Combine(outDir, $"widget-{lang}.png"));

            // 11. tray-menu (transparent card left + right-aligned Pause flyout, no Dev badge)
            if (Strings.Current != targetLang)
                throw new InvalidOperationException($"ASSERT FAIL: Strings.Current drifted to {Strings.Current.Code} before tray-menu-{lang}");
            ApplyTheme(win, AppTheme.CyberWall);
            CaptureTrayMenu(win, lang, Path.Combine(outDir, $"tray-menu-{lang}.png"));

            win.Close();
            Console.WriteLine($"CyberWall ({lang}) capture completed: 11 PNGs -> {outDir}");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            return 1;
        }
        finally
        {
            try { Directory.Delete(tempProfile, recursive: true); } catch { }
        }
    }

    private static void PumpUi(int ms)
    {
        var frame = new DispatcherFrame();
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms) };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            frame.Continue = false;
        };
        timer.Start();
        Dispatcher.PushFrame(frame);
    }

    private static void ApplyTheme(MainWindow win, AppTheme theme)
    {
        App.Settings.Theme = theme;
        ThemeManager.Apply(theme, "cyan");
        win.UpdateLayout();
    }

    private static void FreezeBackgroundSamplers()
    {
        var nss = NetworkSpeedService.Instance;
        typeof(NetworkSpeedService).GetField("_running", BindingFlags.NonPublic | BindingFlags.Instance)?.SetValue(nss, true);
        if (typeof(NetworkSpeedService).GetField("_timer", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(nss) is System.Threading.Timer t1)
            t1.Change(System.Threading.Timeout.Infinite, System.Threading.Timeout.Infinite);

        var pbs = ProcessBandwidthService.Instance;
        typeof(ProcessBandwidthService).GetField("_running", BindingFlags.NonPublic | BindingFlags.Instance)?.SetValue(pbs, true);
        if (typeof(ProcessBandwidthService).GetField("_aggregationTimer", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(pbs) is System.Threading.Timer t2)
            t2.Change(System.Threading.Timeout.Infinite, System.Threading.Timeout.Infinite);

        var ptt = ProcessTrafficTracker.Instance;
        if (typeof(ProcessTrafficTracker).GetField("_timer", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(ptt) is System.Threading.Timer t3)
            t3.Change(System.Threading.Timeout.Infinite, System.Threading.Timeout.Infinite);
    }

    private static void SeedIcons()
    {
        foreach (var item in AllowedApps.Concat(BlockedApps))
        {
            var img = CreateAppIcon(item.Glyph, item.BgFrom, item.BgTo);
            PathToIconConverter.UpdateCache(item.Path, img, null, notify: false);
        }
    }

    private static BitmapImage CreateAppIcon(string glyph, string fromHex, string toHex)
    {
        const int size = 64;
        using var bmp = new DrawingBitmap(size, size, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        using (var g = DrawingGraphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            g.Clear(DrawingColor.Transparent);
            using var path = RoundedRect(new RectangleF(2, 2, size - 4, size - 4), 14);
            using var brush = new System.Drawing.Drawing2D.LinearGradientBrush(
                new RectangleF(0, 0, size, size),
                ColorTranslator.FromHtml(fromHex),
                ColorTranslator.FromHtml(toHex),
                LinearGradientMode.Vertical);
            g.FillPath(brush, path);

            var fontSize = glyph.Length >= 3 ? 20f : 27f;
            using var font = new DrawingFont("Segoe UI", fontSize, DrawingFontStyle.Bold, GraphicsUnit.Pixel);
            using var sf = new DrawingStringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center,
            };
            g.DrawString(glyph, font, System.Drawing.Brushes.White, new RectangleF(0, 1, size, size), sf);
        }
        using var ms = new MemoryStream();
        bmp.Save(ms, ImageFormat.Png);
        ms.Position = 0;
        var bi = new BitmapImage();
        bi.BeginInit();
        bi.StreamSource = ms;
        bi.CacheOption = BitmapCacheOption.OnLoad;
        bi.EndInit();
        bi.Freeze();
        return bi;
    }

    private static DrawingGraphicsPath RoundedRect(RectangleF bounds, float radius)
    {
        var path = new DrawingGraphicsPath();
        float d = radius * 2;
        path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
        path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
        path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    private static void SeedGeoCache()
    {
        var cacheField = typeof(GeoCountry).GetField("Cache", BindingFlags.NonPublic | BindingFlags.Static);
        if (cacheField?.GetValue(null) is not Dictionary<string, GeoResult> cache) return;
        var readyField = typeof(GeoCountry).GetField("_ready", BindingFlags.NonPublic | BindingFlags.Static);
        readyField?.SetValue(null, true);

        foreach (var item in AllowedApps.Concat(BlockedApps))
        {
            cache[item.Ip] = new GeoResult(GeoKind.Country, item.Iso2);
        }
    }

    private static (List<TrafficHistoryPoint> History, NetworkSpeedSnapshot Snapshot) SeedNetworkSpeed()
    {
        var nss = NetworkSpeedService.Instance;
        var history = new List<TrafficHistoryPoint>(60);
        var now = DateTime.Now;
        // Realistic smooth wave profile for 60s Download/Upload graph.
        double[] downProfile =
        [
            4.2, 5.1, 6.4, 7.8, 9.2, 8.6, 6.9, 5.4, 4.8, 5.6,
            7.2, 9.8, 12.1, 13.4, 11.8, 9.4, 7.1, 6.2, 7.0, 8.9,
            10.5, 11.2, 9.8, 8.1, 6.5, 5.9, 7.4, 10.2, 13.8, 15.1,
            14.2, 11.9, 9.5, 7.6, 6.8, 8.1, 10.4, 12.9, 14.6, 13.3,
            11.1, 8.8, 7.3, 6.4, 7.9, 10.6, 13.9, 17.2, 19.8, 22.1,
            24.4, 25.8, 24.9, 22.4, 19.7, 17.5, 18.8, 21.6, 24.1, 25.28,
        ];
        double[] upProfile =
        [
            0.6, 0.7, 0.9, 1.1, 1.4, 1.3, 1.0, 0.8, 0.7, 0.9,
            1.1, 1.6, 2.1, 2.3, 1.9, 1.5, 1.2, 1.0, 1.1, 1.4,
            1.8, 2.0, 1.7, 1.3, 1.0, 0.9, 1.2, 1.7, 2.2, 2.5,
            2.3, 1.9, 1.5, 1.2, 1.1, 1.4, 1.9, 2.4, 2.6, 2.3,
            1.9, 1.5, 1.2, 1.0, 1.3, 1.8, 2.5, 2.9, 3.2, 3.5,
            3.7, 3.84, 3.6, 3.1, 2.7, 2.4, 2.6, 3.1, 3.5, 3.75,
        ];
        for (int i = 0; i < 60; i++)
        {
            history.Add(new TrafficHistoryPoint(
                now.AddSeconds(i - 59),
                downProfile[i] * 1_000_000,
                upProfile[i] * 1_000_000));
        }
        var snapshot = new NetworkSpeedSnapshot(
            25_280_000,
            3_750_000,
            2_840_000_000L, // ~2.64 GB
            512_000_000L,   // ~488 MB
            AdapterName,
            true);

        typeof(NetworkSpeedService).GetField("_sessionTotalBytesReceived", BindingFlags.NonPublic | BindingFlags.Instance)
            ?.SetValue(nss, snapshot.TotalBytesReceived);
        typeof(NetworkSpeedService).GetField("_sessionTotalBytesSent", BindingFlags.NonPublic | BindingFlags.Instance)
            ?.SetValue(nss, snapshot.TotalBytesSent);
        if (typeof(NetworkSpeedService).GetField("_history", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(nss) is List<TrafficHistoryPoint> hField)
        {
            hField.Clear();
            hField.AddRange(history);
        }
        typeof(NetworkSpeedService).GetProperty(nameof(NetworkSpeedService.CurrentSnapshot))!
            .GetSetMethod(true)!
            .Invoke(nss, [snapshot]);
        return (history, snapshot);
    }

    private static void SeedProcessBandwidthAndActivity()
    {
        var pbs = ProcessBandwidthService.Instance;
        var bwField = typeof(ProcessBandwidthService).GetField("_appBandwidths", BindingFlags.NonPublic | BindingFlags.Instance);
        if (bwField?.GetValue(pbs) is ConcurrentDictionary<string, ProcessBandwidthUsage> bwDict)
        {
            bwDict.Clear();
            foreach (var app in AllowedApps)
            {
                bwDict[app.Path] = new ProcessBandwidthUsage(
                    app.Path, app.Name, app.DownBps, app.UpBps, app.BytesIn, app.BytesOut)
                {
                    Geo = new GeoResult(GeoKind.Country, app.Iso2),
                };
            }
        }

        var ptt = ProcessTrafficTracker.Instance;
        var geoField = typeof(ProcessTrafficTracker).GetField("_appGeoCache", BindingFlags.NonPublic | BindingFlags.Instance);
        if (geoField?.GetValue(ptt) is ConcurrentDictionary<string, GeoResult> geoDict)
        {
            foreach (var app in AllowedApps.Concat(BlockedApps))
            {
                geoDict[app.Path] = new GeoResult(GeoKind.Country, app.Iso2);
            }
        }
    }

    private static List<ConnectionLogEntry> BuildConnectionLogEntries()
    {
        var list = new List<ConnectionLogEntry>();
        var baseTime = new DateTime(2026, 12, 30, 14, 38, 42);
        var entries = new (int SecOffset, SampleApp App, Verdict Verdict, Direction Dir)[]
        {
            (0,   AllowedApps[0], Verdict.Allow, Direction.Outbound),
            (-3,  BlockedApps[0], Verdict.Block, Direction.Outbound),
            (-8,  AllowedApps[1], Verdict.Allow, Direction.Outbound),
            (-15, BlockedApps[1], Verdict.Block, Direction.Outbound),
            (-21, AllowedApps[2], Verdict.Allow, Direction.Outbound),
            (-29, AllowedApps[0], Verdict.Allow, Direction.Inbound),
            (-38, BlockedApps[2], Verdict.Block, Direction.Outbound),
            (-47, AllowedApps[3], Verdict.Allow, Direction.Outbound),
            (-56, BlockedApps[4], Verdict.Block, Direction.Inbound),
            (-64, AllowedApps[4], Verdict.Allow, Direction.Outbound),
            (-73, BlockedApps[3], Verdict.Block, Direction.Outbound),
            (-82, AllowedApps[5], Verdict.Allow, Direction.Outbound),
            (-91, AllowedApps[1], Verdict.Allow, Direction.Outbound),
            (-99, AllowedApps[2], Verdict.Allow, Direction.Outbound),
        };
        foreach (var (offset, app, verdict, dir) in entries)
        {
            var ts = baseTime.AddSeconds(offset);
            var endpoint = $"{app.Ip}:{app.Port}";
            var entry = new ConnectionLogEntry
            {
                Timestamp = ts,
                TimestampText = ts.ToString("yyyy-MM-dd HH:mm:ss"),
                Verdict = verdict,
                Direction = dir,
                AppPath = app.Path,
                DisplayName = app.Name,
                RemoteEndpoint = endpoint,
                RemoteAddress = app.Ip,
                RemotePort = app.Port,
                ProcessId = app.Pid.ToString(),
                RawLine = $"{ts:yyyy-MM-dd HH:mm:ss} | {verdict} | {dir} | {app.Path} | {endpoint} | PID {app.Pid}",
                Geo = new GeoResult(GeoKind.Country, app.Iso2),
                GeoResolved = true,
            };
            list.Add(entry);
        }
        return list;
    }

    private static void ApplyMainWindowSeeds(
        MainWindow win,
        List<TrafficHistoryPoint> history,
        NetworkSpeedSnapshot snapshot,
        List<ConnectionLogEntry> logEntries,
        string lang)
    {
        var allowedRows = AllowedApps.Select(a =>
        {
            var row = new AppRuleRow
            {
                Rule = new AppRule
                {
                    AppPath = a.Path,
                    Verdict = a.Verdict,
                    Direction = a.Direction,
                    InboundVerdict = a.Direction == Direction.Both ? Verdict.Allow : Verdict.Block,
                    OutboundVerdict = Verdict.Allow,
                },
                Geo = new GeoResult(GeoKind.Country, a.Iso2),
                RecentCountries = a.RecentCountries,
            };
            row.ActivityLevel = ProcessActivityLevel.ActiveAllowed;
            row.DownloadBps = a.DownBps;
            row.UploadBps = a.UpBps;
            row.HasActiveBandwidth = true;
            row.BandwidthSpeedText = NetworkSpeedService.FormatSpeed(a.DownBps);
            return row;
        }).ToList();

        var blockedRows = BlockedApps.Select(b =>
        {
            var row = new AppRuleRow
            {
                Rule = new AppRule
                {
                    AppPath = b.Path,
                    Verdict = b.Verdict,
                    Direction = b.Direction,
                },
                Geo = new GeoResult(GeoKind.Country, b.Iso2),
                RecentCountries = b.RecentCountries,
            };
            row.ActivityLevel = ProcessActivityLevel.BlockedAttempts;
            return row;
        }).ToList();

        // Populate _svc.Store._rules in memory (zero disk writes) so any RefreshRules() keeps our 11 sample rules.
        var allRules = allowedRows.Select(r => r.Rule).Concat(blockedRows.Select(r => r.Rule)).ToList();
        if (typeof(MainWindow).GetField("_svc", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(win) is FirewallService svc)
        {
            if (typeof(CyberWall.Service.Rules.RuleStore).GetField("_rules", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(svc.Store)
                is Dictionary<string, AppRule> storeDict)
            {
                storeDict.Clear();
                foreach (var rule in allRules)
                    storeDict[AppRule.Normalize(rule.AppPath)] = rule;
            }
        }
        if (typeof(MainWindow).GetField("_lastRemoteByApp", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(win)
            is Dictionary<string, string> lastRemote)
        {
            lastRemote.Clear();
            foreach (var app in AllowedApps.Concat(BlockedApps))
                lastRemote[AppRule.Normalize(app.Path)] = app.Ip;
        }
        if (typeof(MainWindow).GetField("_recentCountriesByApp", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(win)
            is Dictionary<string, List<string>> recentCountries)
        {
            recentCountries.Clear();
            foreach (var app in AllowedApps.Concat(BlockedApps))
                recentCountries[AppRule.Normalize(app.Path)] = [.. app.RecentCountries];
        }

        // Cancel any pending async rule refresh reading stale rules.
        if (typeof(MainWindow).GetField("_refreshRulesDebounceTimer", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(win) is DispatcherTimer rt)
            rt.Stop();
        var genField = typeof(MainWindow).GetField("_refreshGeneration", BindingFlags.NonPublic | BindingFlags.Instance);
        if (genField != null)
        {
            var cur = (int)(genField.GetValue(win) ?? 0);
            genField.SetValue(win, cur + 1000);
        }
        // Populate _all with only our 11 neutral sample rules so expander headers read (6) / (5).
        typeof(MainWindow).GetField("_all", BindingFlags.NonPublic | BindingFlags.Instance)?.SetValue(win, allRules);

        // Hide real notification badge count leaked from disk.
        if (win.FindName("NotifBadge") is FrameworkElement nb) nb.Visibility = Visibility.Collapsed;
        if (win.FindName("NotifBadgeText") is TextBlock nbt) nbt.Text = "0";

        if (win.FindName("RulesLoadingOverlay") is FrameworkElement overlay) overlay.Visibility = Visibility.Collapsed;
        if (win.FindName("RulesLoadingBar") is FrameworkElement bar) bar.Visibility = Visibility.Collapsed;
        if (win.FindName("AllowedSectionBorder") is FrameworkElement ab) ab.Visibility = Visibility.Visible;
        if (win.FindName("BlockedSectionBorder") is FrameworkElement bb) bb.Visibility = Visibility.Visible;

        if (win.FindName("AllowedGrid") is DataGrid allowedGrid)
        {
            allowedGrid.ItemsSource = allowedRows;
            allowedGrid.SelectedItem = null;
        }
        if (win.FindName("BlockedGrid") is DataGrid blockedGrid)
        {
            blockedGrid.ItemsSource = blockedRows;
            blockedGrid.SelectedItem = null;
        }

        typeof(MainWindow).GetMethod("UpdateExpanderHeaders", BindingFlags.NonPublic | BindingFlags.Instance)?.Invoke(win, null);
        if (win.FindName("AllowedCountText") is TextBlock act) act.Text = $"({allowedRows.Count})";
        if (win.FindName("BlockedCountText") is TextBlock bct) bct.Text = $"({blockedRows.Count})";

        if (win.FindName("FirewallTrafficGraph") is TrafficGraphControl graph)
        {
            graph.UpdateData(history, snapshot);
        }
        typeof(MainWindow).GetMethod("UpdateFirewallTelemetry", BindingFlags.NonPublic | BindingFlags.Instance)?.Invoke(win, [snapshot]);
        if (win.FindName("FirewallDownSpeedText") is TextBlock downTxt) downTxt.Text = NetworkSpeedService.FormatSpeed(snapshot.DownloadBps);
        if (win.FindName("FirewallUpSpeedText") is TextBlock upTxt) upTxt.Text = NetworkSpeedService.FormatSpeed(snapshot.UploadBps);

        SeedTrafficMonitorView(win, history, snapshot);
        SeedConnectionsLogView(win, logEntries);
        SeedStatisticsView(win, logEntries, snapshot);
    }

    private static void ApplyProtectionActiveVisual(MainWindow win)
    {
        // Keep _svc un-elevated/off, display Protection Active visually in the UI.
        if (win.FindName("MasterToggle") is ToggleButton mt)
        {
            var loadingField = typeof(MainWindow).GetField("_loading", BindingFlags.NonPublic | BindingFlags.Instance);
            loadingField?.SetValue(win, true);
            mt.IsChecked = true;
            loadingField?.SetValue(win, false);
        }
        if (win.FindName("ProtectionStatusPanel") is ProtectionStatusView psv)
        {
            var resolve = typeof(ProtectionStatusView).GetMethod("Resolve", BindingFlags.NonPublic | BindingFlags.Static);
            var apply = typeof(ProtectionStatusView).GetMethod("ApplyPresentation", BindingFlags.NonPublic | BindingFlags.Instance);
            if (resolve != null && apply != null)
            {
                var presentation = resolve.Invoke(null, [false, false, true, true, true, FirewallMode.Ask]);
                if (presentation != null) apply.Invoke(psv, [presentation]);
            }
        }
        if (win.FindName("FooterStatusText") is TextBlock footer)
            footer.Text = Strings.T("StatusFooter", Strings.T("FooterAdminActive"));
        win.UpdateLayout();
    }

    private static void AssertRuleRowsPopulated(MainWindow win, string shotName)
    {
        var allowedCount = (win.FindName("AllowedGrid") as DataGrid)?.Items.Count ?? 0;
        var blockedCount = (win.FindName("BlockedGrid") as DataGrid)?.Items.Count ?? 0;
        if (allowedCount != AllowedApps.Length || blockedCount != BlockedApps.Length)
            throw new InvalidOperationException($"ASSERT FAIL: {shotName} has Allowed={allowedCount} Blocked={blockedCount}, expected {AllowedApps.Length}/{BlockedApps.Length}.");
    }

    private static void SeedTrafficMonitorView(MainWindow win, List<TrafficHistoryPoint> history, NetworkSpeedSnapshot snapshot)
    {
        if (win.FindName("TrafficMonitorTabContent") is not TrafficMonitorView tmv) return;
        SeedProcessBandwidthAndActivity();
        tmv.UpdateData();
        if (tmv.FindName("LiveTrafficGraph") is TrafficGraphControl ltg)
            ltg.UpdateData(history, snapshot);
        tmv.UpdateLayout();
    }

    private static void SeedConnectionsLogView(MainWindow win, List<ConnectionLogEntry> logEntries)
    {
        if (win.FindName("ConnectionsLogTabContent") is not ConnectionsLogView clv) return;
        var items = logEntries.Select(entry => new LogItem
        {
            Timestamp = entry.TimestampText,
            Verdict = entry.Verdict,
            Direction = entry.Direction,
            AppPath = entry.AppPath,
            DisplayName = entry.DisplayName,
            RemoteEndpoint = entry.RemoteEndpoint,
            ProcessId = entry.ProcessId,
            RawLine = entry.RawLine,
            Geo = entry.Geo,
        }).ToList();
        typeof(ConnectionsLogView).GetField("_allItems", BindingFlags.NonPublic | BindingFlags.Instance)?.SetValue(clv, items);
        typeof(ConnectionsLogView).GetField("_entries", BindingFlags.NonPublic | BindingFlags.Instance)?.SetValue(clv, logEntries);
        typeof(ConnectionsLogView).GetMethod("ApplyFilter", BindingFlags.NonPublic | BindingFlags.Instance)?.Invoke(clv, null);
        if (clv.FindName("PathInfoText") is TextBlock pit)
            pit.Text = @"C:\ProgramData\CyberWall\blocked.log";
        clv.UpdateLayout();
    }

    private static void SeedStatisticsView(MainWindow win, List<ConnectionLogEntry> logEntries, NetworkSpeedSnapshot snapshot)
    {
        if (win.FindName("StatisticsTabContent") is not StatisticsView sv) return;
        typeof(StatisticsView).GetField("_entries", BindingFlags.NonPublic | BindingFlags.Instance)?.SetValue(sv, logEntries);
        if (sv.FindName("PeriodCombo") is System.Windows.Controls.ComboBox cb) cb.SelectedIndex = 4; // AllTime
        typeof(StatisticsView).GetMethod("UpdateSessionVolume", BindingFlags.NonPublic | BindingFlags.Instance)?.Invoke(sv, null);
        typeof(StatisticsView).GetMethod("ComputeDashboard", BindingFlags.NonPublic | BindingFlags.Instance)?.Invoke(sv, null);
        sv.UpdateLayout();
    }

    private static void ScrollSettingsToTop(MainWindow win)
    {
        if (win.FindName("SettingsTabContent") is not FrameworkElement settingsView) return;
        if (FindChild<ScrollViewer>(settingsView) is ScrollViewer sv) sv.ScrollToTop();
        settingsView.UpdateLayout();
    }

    private static T? FindChild<T>(DependencyObject root) where T : DependencyObject
    {
        int count = VisualTreeHelper.GetChildrenCount(root);
        for (int i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T match) return match;
            var nested = FindChild<T>(child);
            if (nested != null) return nested;
        }
        return null;
    }

    private static void SaveWindowPng(Window win, string path)
    {
        win.UpdateLayout();
        var w = Math.Max(1, (int)Math.Round(win.ActualWidth));
        var h = Math.Max(1, (int)Math.Round(win.ActualHeight));
        var rtb = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
        rtb.Render(win);

        // Flatten onto the theme's BgBrush so rounded chrome looks clean (no corner artifacts).
        var bgBrush = System.Windows.Application.Current?.TryFindResource("BgBrush") as WpfBrush;
        var dv = new DrawingVisual();
        using (var dc = dv.RenderOpen())
        {
            dc.DrawRectangle(bgBrush ?? System.Windows.Media.Brushes.Black, null, new Rect(0, 0, w, h));
            dc.DrawImage(rtb, new Rect(0, 0, w, h));
        }
        var flat = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
        flat.Render(dv);

        SaveBitmapSource(flat, path);
        Console.WriteLine($"Captured {Path.GetFileName(path)} ({w}x{h})");
    }

    private static void CapturePrompt(string outPng)
    {
        SeedGeoCache();

        using var singleBmp = RenderPromptStackWindow(
            remainingSeconds: 292,
            items: [AllowedApps[0]]);

        using var stackBmp = RenderPromptStackWindow(
            remainingSeconds: 284,
            items: [AllowedApps[1], BlockedApps[0], BlockedApps[1]]);

        const int gapX = 48;
        int totalW = singleBmp.Width + gapX + stackBmp.Width;
        int totalH = Math.Max(singleBmp.Height, stackBmp.Height);

        if (stackBmp.Height > 760)
            throw new InvalidOperationException($"ASSERT FAIL: prompt stack height={stackBmp.Height}px exceeds 760px.");
        if (totalW > 1480)
            throw new InvalidOperationException($"ASSERT FAIL: prompt combined width={totalW}px exceeds 1480px.");

        using var canvas = new DrawingBitmap(totalW, totalH, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        using (var g = DrawingGraphics.FromImage(canvas))
        {
            g.Clear(DrawingColor.Transparent);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.DrawImage(singleBmp, 0, totalH - singleBmp.Height);
            g.DrawImage(stackBmp, singleBmp.Width + gapX, totalH - stackBmp.Height);
        }
        canvas.Save(outPng, ImageFormat.Png);
        Console.WriteLine($"Captured {Path.GetFileName(outPng)} ({totalW}x{totalH}, single={singleBmp.Width}x{singleBmp.Height}, stack={stackBmp.Width}x{stackBmp.Height})");
    }

    private static DrawingBitmap RenderPromptStackWindow(int remainingSeconds, SampleApp[] items)
    {
        var win = new PromptStackWindow(isPreview: false)
        {
            ShowInTaskbar = false,
            Left = -32000,
            Top = -32000,
        };
        if (typeof(PromptStackWindow).GetField("_countdownTimer", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(win) is DispatcherTimer ct)
            ct.Stop();
        typeof(PromptStackWindow).GetField("_remaining", BindingFlags.NonPublic | BindingFlags.Instance)?.SetValue(win, remainingSeconds);
        typeof(PromptStackWindow).GetMethod("UpdateCountdownLabel", BindingFlags.NonPublic | BindingFlags.Instance)?.Invoke(win, null);

        foreach (var app in items)
        {
            var ev = new ConnectionEvent
            {
                AppPath = app.Path,
                RemoteAddress = app.Ip,
                RemotePort = app.Port,
                Direction = Direction.Outbound,
                Protocol = "TCP",
                ProcessId = app.Pid,
                Timestamp = DateTime.UtcNow,
            };
            win.AddCard(ev);
        }

        win.Show();
        win.Left = -32000;
        win.Top = -32000;
        PumpUi(250);
        win.Left = -32000;
        win.Top = -32000;

        if (typeof(PromptStackWindow).GetField("_cards", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(win) is List<PromptCardControl> cards)
        {
            for (int i = 0; i < cards.Count && i < items.Length; i++)
            {
                var card = cards[i];
                var app = items[i];
                if (card.FindName("TitleLbl") is TextBlock t) t.Text = app.Name;
                if (card.FindName("AppLbl") is TextBlock a) a.Text = Strings.T("AppWantsToConnect", Path.GetFileName(app.Path));
                var geo = new GeoResult(GeoKind.Country, app.Iso2);
                if (card.FindName("CountryMark") is object cm)
                    cm.GetType().GetMethod("Apply", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)?.Invoke(cm, [geo]);
                if (card.FindName("CountryLbl") is TextBlock cl)
                {
                    cl.Text = CountryDisplay.Label(geo);
                    cl.Visibility = Visibility.Visible;
                }
            }
        }

        if (typeof(PromptStackWindow).GetField("_countdownTimer", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(win) is DispatcherTimer ct2)
            ct2.Stop();
        win.UpdateLayout();
        PumpUi(120);

        var rtb = RenderTransparentElement(win);
        var bmp = TrimToBitmap(rtb, padding: 10);
        win.Close();
        return bmp;
    }

    private static void CaptureAlerts(string outPng)
    {
        // Left-top: FirstActivityToast (CyberFeeds)
        var evFirst = new ConnectionEvent
        {
            AppPath = AllowedApps[2].Path,
            RemoteAddress = AllowedApps[2].Ip,
            RemotePort = AllowedApps[2].Port,
            Direction = Direction.Outbound,
            Protocol = "TCP",
            ProcessId = AllowedApps[2].Pid,
            Timestamp = DateTime.UtcNow,
        };
        var firstToast = new FirstActivityToast(evFirst)
        {
            ShowInTaskbar = false,
            Left = -32000,
            Top = -32000,
        };
        if (typeof(FirstActivityToast).GetField("_autoCloseTimer", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(firstToast) is DispatcherTimer ft)
            ft.Stop();
        if (firstToast.FindName("DescLbl") is TextBlock fdl)
            fdl.Text = Strings.T("FirstNetworkActivityDesc", "CyberFeeds");
        firstToast.Show();
        firstToast.Left = -32000;
        firstToast.Top = -32000;
        PumpUi(180);
        firstToast.UpdateLayout();
        using var firstBmp = TrimToBitmap(RenderTransparentElement(firstToast), padding: 8);
        firstToast.Close();

        // Left-bottom: AutoBlockToast (LegacyUpdater with Undo)
        var evBlock = new ConnectionEvent
        {
            AppPath = BlockedApps[0].Path,
            RemoteAddress = BlockedApps[0].Ip,
            RemotePort = BlockedApps[0].Port,
            Direction = Direction.Outbound,
            Protocol = "TCP",
            ProcessId = BlockedApps[0].Pid,
            Timestamp = DateTime.UtcNow,
        };
        var blockToast = new AutoBlockToast(evBlock, onUndo: null)
        {
            ShowInTaskbar = false,
            Left = -32000,
            Top = -32000,
        };
        if (typeof(AutoBlockToast).GetField("_autoCloseTimer", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(blockToast) is DispatcherTimer bt)
            bt.Stop();
        if (blockToast.FindName("DescLbl") is TextBlock bdl)
            bdl.Text = Strings.T("AutoBlockedDesc", "LegacyUpdater");
        blockToast.Show();
        blockToast.Left = -32000;
        blockToast.Top = -32000;
        PumpUi(180);
        blockToast.UpdateLayout();
        using var blockBmp = TrimToBitmap(RenderTransparentElement(blockToast), padding: 8);
        blockToast.Close();

        // Right: AppInfoToast 2-card system & app-change stack
        var infoToast = new AppInfoToast
        {
            ShowInTaskbar = false,
            Left = -32000,
            Top = -32000,
        };
        infoToast.AddOrUpdateItem(
            Strings.T("NotifAppVersionChangedTitle"),
            Strings.T("NotifAppVersionChangedDesc", "Code Studio", "1.94.0", "1.95.2"),
            AllowedApps[1].Path,
            ToastBadgeType.Warning,
            null);
        infoToast.AddOrUpdateItem(
            Strings.T("NotifInternetRestoredTitle"),
            Strings.T("NotifInternetRestoredDesc"),
            null,
            ToastBadgeType.Success,
            null);
        if (typeof(AppInfoToast).GetField("_autoCloseTimer", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(infoToast) is DispatcherTimer it)
            it.Stop();
        infoToast.Show();
        infoToast.Left = -32000;
        infoToast.Top = -32000;
        PumpUi(220);
        infoToast.UpdateLayout();
        using var infoBmp = TrimToBitmap(RenderTransparentElement(infoToast), padding: 8);
        infoToast.Close();

        const int gapX = 44;
        const int gapY = 24;
        int leftW = Math.Max(firstBmp.Width, blockBmp.Width);
        int leftH = firstBmp.Height + gapY + blockBmp.Height;
        int totalW = leftW + gapX + infoBmp.Width;
        int totalH = Math.Max(leftH, infoBmp.Height);

        using var canvas = new DrawingBitmap(totalW, totalH, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        using (var g = DrawingGraphics.FromImage(canvas))
        {
            g.Clear(DrawingColor.Transparent);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int leftTop = (totalH - leftH) / 2;
            g.DrawImage(firstBmp, (leftW - firstBmp.Width) / 2, leftTop);
            g.DrawImage(blockBmp, (leftW - blockBmp.Width) / 2, leftTop + firstBmp.Height + gapY);
            g.DrawImage(infoBmp, leftW + gapX, (totalH - infoBmp.Height) / 2);
        }
        canvas.Save(outPng, ImageFormat.Png);
        Console.WriteLine($"Captured {Path.GetFileName(outPng)} ({totalW}x{totalH}, first={firstBmp.Width}x{firstBmp.Height}, block={blockBmp.Width}x{blockBmp.Height}, info={infoBmp.Width}x{infoBmp.Height})");
    }

    private static void CaptureWidgetShowcase(List<TrafficHistoryPoint> history, NetworkSpeedSnapshot snapshot, string outPng)
    {
        var themes = new[] { AppTheme.CyberWall, AppTheme.Gray, AppTheme.Light };
        var fullShots = new List<DrawingBitmap>();
        var compactShots = new List<DrawingBitmap>();

        foreach (var theme in themes)
        {
            App.Settings.Theme = theme;
            ThemeManager.Apply(theme, "cyan");

            App.Settings.TrafficWidgetCompactMode = false;
            App.Settings.TrafficWidgetMiniMode = false;
            fullShots.Add(RenderOneWidget(history, snapshot));

            App.Settings.TrafficWidgetCompactMode = true;
            App.Settings.TrafficWidgetMiniMode = false;
            compactShots.Add(RenderOneWidget(history, snapshot));
        }

        // Restore Default Dark & Full mode
        App.Settings.Theme = AppTheme.CyberWall;
        App.Settings.TrafficWidgetCompactMode = false;
        App.Settings.TrafficWidgetMiniMode = false;
        ThemeManager.Apply(AppTheme.CyberWall, "cyan");

        const int gapX = 28;
        const int gapY = 26;
        int colW = fullShots.Max(b => b.Width);
        int row1H = fullShots.Max(b => b.Height);
        int row2H = compactShots.Max(b => b.Height);
        int totalW = colW * 3 + gapX * 2;
        int totalH = row1H + gapY + row2H;

        using var canvas = new DrawingBitmap(totalW, totalH, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        using (var g = DrawingGraphics.FromImage(canvas))
        {
            g.Clear(DrawingColor.Transparent);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            for (int c = 0; c < 3; c++)
            {
                int x = c * (colW + gapX) + (colW - fullShots[c].Width) / 2;
                g.DrawImage(fullShots[c], x, (row1H - fullShots[c].Height) / 2);

                int cx = c * (colW + gapX) + (colW - compactShots[c].Width) / 2;
                g.DrawImage(compactShots[c], cx, row1H + gapY + (row2H - compactShots[c].Height) / 2);
            }
        }
        canvas.Save(outPng, ImageFormat.Png);
        foreach (var b in fullShots.Concat(compactShots)) b.Dispose();
        Console.WriteLine($"Captured {Path.GetFileName(outPng)} ({totalW}x{totalH})");
    }

    private static DrawingBitmap RenderOneWidget(List<TrafficHistoryPoint> history, NetworkSpeedSnapshot snapshot)
    {
        var w = new FloatingTrafficWidget
        {
            ShowInTaskbar = false,
            Left = -32000,
            Top = -32000,
        };
        w.SetFirewallState(ProtectionState.Active, FirewallMode.Ask);
        w.Show();
        PumpUi(180);
        // Refresh widget labels/sparklines from our frozen NetworkSpeedService snapshot.
        w.GetType().GetMethod("RefreshData", BindingFlags.NonPublic | BindingFlags.Instance)?.Invoke(w, null);
        if (w.FindName("WidgetTrafficGraph") is TrafficGraphControl wg)
            wg.UpdateData(history, snapshot);
        if (w.FindName("DownSparkGraph") is TrafficGraphControl ds)
            ds.UpdateData(history, snapshot);
        if (w.FindName("UpSparkGraph") is TrafficGraphControl us)
            us.UpdateData(history, snapshot);
        w.UpdateLayout();
        PumpUi(120);

        var rtb = RenderTransparentElement(w);
        var bmp = TrimToBitmap(rtb, padding: 8);
        w.Close();
        return bmp;
    }

    private static void CaptureTrayMenu(MainWindow owner, string lang, string outPng)
    {
        var screen = System.Windows.Forms.Screen.PrimaryScreen!.Bounds;
        var anchorX = (int)(screen.Left + screen.Width * 0.25);
        var anchorY = (int)(screen.Top + screen.Height * 0.45);
        var tray = new TrayContextMenuWindow(owner, new FirewallService(), new System.Drawing.Point(anchorX, anchorY));
        typeof(TrayContextMenuWindow)
            .GetField("_isClosing", BindingFlags.NonPublic | BindingFlags.Instance)!
            .SetValue(tray, true);
        tray.Show();
        PumpUi(650);

        // Hide Debug/Dev chip so capture matches installed release builds.
        if (tray.FindName("HeaderDevBadge") is FrameworkElement devBadge)
            devBadge.Visibility = Visibility.Collapsed;

        // Show Protection Active visually inside the tray card.
        var updatingField = typeof(TrayContextMenuWindow).GetField("_updatingUi", BindingFlags.NonPublic | BindingFlags.Instance);
        updatingField?.SetValue(tray, true);
        if (tray.FindName("MasterSwitch") is ToggleButton ms)
        {
            ms.IsChecked = true;
            ms.IsEnabled = true;
        }
        updatingField?.SetValue(tray, false);
        if (tray.FindName("ProtectionStatusText") is TextBlock ps)
            ps.Text = Strings.T("ProtectionActive");
        if (tray.FindName("ProtectionModeText") is TextBlock pm)
            pm.Text = Strings.T("ModeAsk");
        if (tray.FindName("StatusDot") is System.Windows.Shapes.Shape dot)
            dot.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, "BadgeAllowFgBrush");

        var btn = tray.FindName("PauseAlertsBtn") as System.Windows.Controls.Button
            ?? throw new InvalidOperationException("PauseAlertsBtn not found");
        btn.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice, 0)
        {
            RoutedEvent = UIElement.MouseEnterEvent,
            Source = btn,
        });
        PumpUi(650);
        tray.UpdateLayout();

        var panel = tray.FindName("PauseAlertsFlyout") as FrameworkElement
            ?? throw new InvalidOperationException("PauseAlertsFlyout not found");
        var slot = tray.FindName("FlyoutSlot") as Grid
            ?? throw new InvalidOperationException("FlyoutSlot not found");
        if (panel.Visibility != Visibility.Visible)
            throw new InvalidOperationException("ASSERT FAIL: PauseAlertsFlyout not visible after hover.");

        var panelTop = panel.TranslatePoint(new System.Windows.Point(0, 0), slot).Y;
        var triggerTop = btn.TranslatePoint(new System.Windows.Point(0, 0), slot).Y;
        var expected = Math.Clamp(triggerTop, 0, Math.Max(0, slot.ActualHeight - panel.ActualHeight));
        if (Math.Abs(panelTop - expected) > 2)
            throw new InvalidOperationException($"ASSERT FAIL: Pause flyout top={panelTop:F1}, expected={expected:F1}.");

        var rtb = RenderTransparentElement(tray);
        SaveTrimmedPng(rtb, outPng, padding: 12);
        tray.Close();
        Console.WriteLine($"Captured {Path.GetFileName(outPng)} (flyoutTop={panelTop:F1}, expected={expected:F1})");
    }

    private static RenderTargetBitmap RenderTransparentElement(Window w)
    {
        w.UpdateLayout();
        var width = Math.Max(1, (int)Math.Round(w.ActualWidth));
        var height = Math.Max(1, (int)Math.Round(w.ActualHeight));
        var rtb = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        rtb.Render(w);
        return rtb;
    }

    private static DrawingBitmap TrimToBitmap(BitmapSource src, int padding)
    {
        using var ms = new MemoryStream();
        var enc = new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(src));
        enc.Save(ms);
        ms.Position = 0;
        using var full = new DrawingBitmap(ms);

        int minX = full.Width, minY = full.Height, maxX = -1, maxY = -1;
        for (int y = 0; y < full.Height; y++)
        {
            for (int x = 0; x < full.Width; x++)
            {
                if (full.GetPixel(x, y).A > 4)
                {
                    if (x < minX) minX = x;
                    if (y < minY) minY = y;
                    if (x > maxX) maxX = x;
                    if (y > maxY) maxY = y;
                }
            }
        }
        if (maxX < minX || maxY < minY) return new DrawingBitmap(full);

        minX = Math.Max(0, minX - padding);
        minY = Math.Max(0, minY - padding);
        maxX = Math.Min(full.Width - 1, maxX + padding);
        maxY = Math.Min(full.Height - 1, maxY + padding);
        var rect = new Rectangle(minX, minY, maxX - minX + 1, maxY - minY + 1);
        var trimmed = new DrawingBitmap(rect.Width, rect.Height, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        using (var g = DrawingGraphics.FromImage(trimmed))
        {
            g.Clear(DrawingColor.Transparent);
            g.DrawImage(full, new Rectangle(0, 0, rect.Width, rect.Height), rect, GraphicsUnit.Pixel);
        }
        return trimmed;
    }

    private static void SaveTrimmedPng(BitmapSource src, string outPng, int padding)
    {
        using var trimmed = TrimToBitmap(src, padding);
        trimmed.Save(outPng, ImageFormat.Png);
    }

    private static void SaveBitmapSource(BitmapSource src, string outPng)
    {
        using var fs = new FileStream(outPng, FileMode.Create, FileAccess.Write);
        var enc = new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(src));
        enc.Save(fs);
    }
}

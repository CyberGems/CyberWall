using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using CyberWall.Common.I18n;
using CyberWall.Common.Settings;
using CyberWall.Service.Engine;
using CyberWall.UI;
using CyberWall.UI.Services;
using CyberWall.UI.Tray;
using DrawingBitmap = System.Drawing.Bitmap;
using DrawingBrushes = System.Drawing.Brushes;
using DrawingColor = System.Drawing.Color;
using DrawingFont = System.Drawing.Font;
using DrawingFontStyle = System.Drawing.FontStyle;
using DrawingGraphics = System.Drawing.Graphics;
using DrawingPen = System.Drawing.Pen;
using DrawingRectangleF = System.Drawing.RectangleF;
using DrawingSolidBrush = System.Drawing.SolidBrush;
using DrawingStringFormat = System.Drawing.StringFormat;

// Capture host for the tray-menu gallery composite (SUITE-CAPTURES):
// shows the real TrayContextMenuWindow with the Pause-alerts flyout open,
// ASSERTS the flyout top matches its trigger row (clamped inside the slot),
// renders the window and composites it over the 1060x680 gallery backdrop.
// Settings are patched in memory only (language + firewall disabled so the
// ctor cannot enable filtering); nothing on disk is modified.
//
// Usage: cyberwall-tray-capture <en|es> <anchorX> <anchorY> <outPng>
internal static class Program
{
    private static readonly (string Title, string Subtitle) En = (
        "CyberWall System Tray Menu",
        "Live protection toggle, timed alert mute flyout, floating traffic widget, and audit logs");
    private static readonly (string Title, string Subtitle) Es = (
        "Menú en la bandeja del sistema de CyberWall",
        "Interruptor de protección, pausa temporal de alertas, widget flotante de tráfico y registro");

    [STAThread]
    private static int Main(string[] args)
    {
        var lang = args.Length > 0 ? args[0] : "en";
        var anchorX = args.Length > 1 ? int.Parse(args[1]) : 480;
        var anchorY = args.Length > 2 ? int.Parse(args[2]) : 450;
        var outPng = args.Length > 3 ? args[3] : "tray-menu-en.png";

        var app = new App();
        app.InitializeComponent();

        var settings = AppSettings.Load();
        settings.Language = lang == "es" ? Languages.Spanish : Languages.English;
        settings.FirewallEnabled = false;
        settings.Theme = AppTheme.CyberWall;
        typeof(App).GetProperty(nameof(App.Settings))!
            .GetSetMethod(true)!
            .Invoke(null, new object[] { settings });
        Strings.Current = settings.Language;

        var svc = new FirewallService();
        var win = new MainWindow();
        var tray = new TrayContextMenuWindow(win, svc, new System.Drawing.Point(anchorX, anchorY));
        // The window closes itself on Deactivated (tray menus dismiss on focus
        // loss); this host is not the foreground app, so pre-set the closing
        // guard to keep the staged window alive for layout + render.
        typeof(TrayContextMenuWindow)
            .GetField("_isClosing", BindingFlags.NonPublic | BindingFlags.Instance)!
            .SetValue(tray, true);
        tray.Show();

        var exitCode = 0;
        // Pump a private frame instead of Application.Run(): Run would fire
        // App.OnStartup, which reloads Settings from disk (theme/language)
        // and spawns a second main window behind the staged tray window.
        var frame = new DispatcherFrame();
        var hoverTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(900) };
        hoverTimer.Tick += (_, _) =>
        {
            hoverTimer.Stop();
            try
            {
                var btn = tray.FindName("PauseAlertsBtn") as Button
                    ?? throw new InvalidOperationException("PauseAlertsBtn not found");
                var enterArgs = new MouseEventArgs(Mouse.PrimaryDevice, 0)
                {
                    RoutedEvent = UIElement.MouseEnterEvent,
                    Source = btn,
                };
                btn.RaiseEvent(enterArgs);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex);
                exitCode = 3;
                frame.Continue = false;
                return;
            }

            var captureTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(700) };
            captureTimer.Tick += (_, _) =>
            {
                captureTimer.Stop();
                try
                {
                    // The never-shown MainWindow's deferred Loaded path re-applies
                    // the on-disk theme inside this host; pin the capture theme
                    // (the in-memory settings already carry it) before rendering.
                    App.Settings.Theme = AppTheme.CyberWall;
                    ThemeManager.Apply(AppTheme.CyberWall, App.Settings.AccentTint);
                    tray.UpdateLayout();
                    exitCode = CaptureAndAssert(tray, lang, outPng);
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine(ex);
                    exitCode = 4;
                }
                frame.Continue = false;
            };
            captureTimer.Start();
        };
        hoverTimer.Start();

        Dispatcher.PushFrame(frame);
        return exitCode;
    }

    private static int CaptureAndAssert(TrayContextMenuWindow tray, string lang, string outPng)
    {
        var btn = tray.FindName("PauseAlertsBtn") as FrameworkElement;
        var panel = tray.FindName("PauseAlertsFlyout") as FrameworkElement;
        var slot = tray.FindName("FlyoutSlot") as Grid;
        if (btn == null || panel == null || slot == null)
        {
            Console.Error.WriteLine("ASSERT FAIL: tray elements not found");
            return 3;
        }
        if (panel.Visibility != Visibility.Visible)
        {
            Console.Error.WriteLine("ASSERT FAIL: Pause flyout is not visible after hover");
            return 2;
        }

        // Settle layout like the next frame would in the real (activated) window.
        tray.UpdateLayout();
        // Slot-relative coordinates, the same basis the app positions with:
        // window-relative transforms include window chrome offsets that cancel
        // out of the slot-relative comparison anyway.
        var panelTop = panel.TranslatePoint(new System.Windows.Point(0, 0), slot).Y;
        var triggerTop = btn.TranslatePoint(new System.Windows.Point(0, 0), slot).Y;
        var expected = Math.Clamp(
            triggerTop,
            0,
            Math.Max(0, slot.ActualHeight - panel.ActualHeight));
        Console.WriteLine(
            $"panelTopInSlot={panelTop:F1} triggerTopInSlot={triggerTop:F1} expected={expected:F1} slotH={slot.ActualHeight:F1} panelH={panel.ActualHeight:F1} marginTop={panel.Margin.Top:F1} va={panel.VerticalAlignment}");
        if (Math.Abs(panelTop - expected) > 2)
        {
            Console.Error.WriteLine("ASSERT FAIL: Pause flyout is not aligned with its trigger row");
            return 2;
        }

        var dpi = VisualTreeHelper.GetDpi(tray);
        var w = (int)Math.Ceiling(tray.ActualWidth * dpi.DpiScaleX);
        var h = (int)Math.Ceiling(tray.ActualHeight * dpi.DpiScaleY);
        if (w < 100 || h < 100)
        {
            Console.Error.WriteLine($"ASSERT FAIL: tray window too small ({w}x{h})");
            return 2;
        }
        var rtb = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
        rtb.Render(tray);
        using var shotStream = new MemoryStream();
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(rtb));
        encoder.Save(shotStream);
        shotStream.Position = 0;
        using var shot = new DrawingBitmap(shotStream);

        var (title, subtitle) = lang == "es" ? Es : En;
        using var canvas = new DrawingBitmap(1060, 680);
        using (var g = DrawingGraphics.FromImage(canvas))
        {
            g.Clear(ColorTranslator.FromHtml("#070b13"));
            using (var pen = new DrawingPen(DrawingColor.FromArgb(13, 126, 166, 255), 1))
            {
                for (var x = 0; x <= 1060; x += 26) g.DrawLine(pen, x, 0, x, 680);
                for (var y = 0; y <= 680; y += 26) g.DrawLine(pen, 0, y, 1060, y);
            }
            for (var i = 48; i >= 1; i--)
            {
                var alpha = (int)(10 * (1.0 - i / 49.0));
                using var brush = new DrawingSolidBrush(DrawingColor.FromArgb(alpha, 38, 140, 165));
                var rx = 360 * i / 48f;
                var ry = 250 * i / 48f;
                g.FillEllipse(brush, 700 - rx, 295 - ry, rx * 2, ry * 2);
            }
            var sf = new DrawingStringFormat { Alignment = StringAlignment.Center };
            using (var titleFont = new DrawingFont("Segoe UI", 29, DrawingFontStyle.Bold, GraphicsUnit.Pixel))
            {
                g.DrawString(title, titleFont, DrawingBrushes.White, new DrawingRectangleF(0, 32, 1060, 44), sf);
            }
            using (var subFont = new DrawingFont("Segoe UI", 14, DrawingFontStyle.Regular, GraphicsUnit.Pixel))
            using (var subBrush = new DrawingSolidBrush(System.Drawing.ColorTranslator.FromHtml("#8fa0b3")))
            {
                g.DrawString(subtitle, subFont, subBrush, new DrawingRectangleF(0, 72, 1060, 26), sf);
            }
            sf.Dispose();

            var scale = Math.Min(900.0 / shot.Width, 545.0 / shot.Height);
            if (scale > 1) scale = 1;
            var dw = (int)(shot.Width * scale);
            var dh = (int)(shot.Height * scale);
            g.DrawImage(shot, (1060 - dw) / 2, 108, dw, dh);
        }
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPng))!);
        canvas.Save(outPng, ImageFormat.Png);
        Console.WriteLine($"Captured {outPng}");
        return 0;
    }
}

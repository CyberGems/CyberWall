using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CyberWall.Common.Models;
using CyberWall.Common.Settings;
using CyberWall.UI;
using CyberWall.UI.Controls;
using CyberWall.UI.Services;

namespace CyberWall.Tests;

/// <summary>
/// The taskbar overlay reports the protection state beside the tray icon and the
/// status panel. These tests pin down the shared state colors, the rendering of
/// the badge in every theme and the rule that healthy protection keeps the plain
/// app icon.
/// </summary>
public class TaskbarOverlayTests
{
    [Theory]
    [InlineData(ProtectionState.Disabled, "BadgeBlockFgBrush")]
    [InlineData(ProtectionState.Limited, "BadgeWarnFgBrush")]
    [InlineData(ProtectionState.Enabling, "AccentBrush")]
    [InlineData(ProtectionState.ServiceManaged, "BadgeAllowFgBrush")]
    [InlineData(ProtectionState.Active, "BadgeAllowFgBrush")]
    public void EveryProtectionStateNamesTheSameBrushAsTheStatusPanel(ProtectionState state, string expectedKey)
    {
        Assert.Equal(expectedKey, ProtectionStatusView.BrushKeyFor(state));
    }

    [Fact]
    public void TheStatusPanelAndTheTaskbarOverlayShareOneColorPerState()
    {
        var cases = new[]
        {
            (Enabling: false, Owned: false, MasterOn: false, RealBlocking: false),
            (Enabling: true, Owned: false, MasterOn: false, RealBlocking: false),
            (Enabling: false, Owned: true, MasterOn: false, RealBlocking: false),
            (Enabling: false, Owned: false, MasterOn: true, RealBlocking: false),
            (Enabling: false, Owned: false, MasterOn: true, RealBlocking: true),
        };

        foreach (var item in cases)
        {
            var state = ProtectionStateResolver.Resolve(
                item.Enabling, item.Owned, item.MasterOn, item.RealBlocking);
            var status = ProtectionStatusView.Resolve(
                item.Enabling, item.Owned, item.MasterOn, item.RealBlocking, elevated: true, FirewallMode.Ask);

            Assert.Equal(ProtectionStatusView.BrushKeyFor(state), status.DotBrushKey);
        }
    }

    [Fact]
    public void HealthyProtectionKeepsThePlainTaskbarIcon()
    {
        Assert.Null(MainWindow.TaskbarOverlayBrushKey(ProtectionState.Active));
        Assert.Null(MainWindow.TaskbarOverlayBrushKey(ProtectionState.ServiceManaged));
        foreach (var state in new[]
                 {
                     ProtectionState.Disabled,
                     ProtectionState.Enabling,
                     ProtectionState.Limited,
                 })
        {
            Assert.Equal(
                ProtectionStatusView.BrushKeyFor(state),
                MainWindow.TaskbarOverlayBrushKey(state));
        }
    }

    [Theory]
    [InlineData(AppTheme.CyberWall)]
    [InlineData(AppTheme.Gray)]
    [InlineData(AppTheme.Light)]
    public void TheBadgePaintsTheStateColorInsideARingOnATransparentCanvas(AppTheme theme)
    {
        PromptStackWindowTests.RunInSta(() =>
        {
            try
            {
                ThemeManager.Apply(theme);
                var ink = (Color)ColorConverter.ConvertFromString(ThemeManager.ActivePalette.Bg)!;
                foreach (var state in new[]
                         {
                             ProtectionState.Disabled,
                             ProtectionState.Enabling,
                             ProtectionState.Limited,
                         })
                {
                    var key = ProtectionStatusView.BrushKeyFor(state);
                    var fill = ((SolidColorBrush)Application.Current.Resources[key]).Color;
                    var badge = Assert.IsType<RenderTargetBitmap>(
                        AppIconHelper.CreateStateBadgeImageSource(key));
                    Assert.Equal(32, badge.PixelWidth);
                    Assert.Equal(32, badge.PixelHeight);

                    var pixels = ReadPixels(badge);
                    foreach (var (x, y) in new[] { (0, 0), (31, 0), (0, 31), (31, 31), (4, 4) })
                        Assert.Equal(0, PixelAt(pixels, x, y).A);

                    var center = PixelAt(pixels, 16, 16);
                    Assert.Equal(255, center.A);
                    Assert.Equal(fill, center.Color);

                    var ring = PixelAt(pixels, 28, 16);
                    Assert.Equal(255, ring.A);
                    Assert.Equal(ink, ring.Color);
                }
            }
            finally
            {
                ThemeManager.Apply(AppTheme.CyberWall);
            }
        });
    }

    [Fact]
    public void SwitchingTheThemeRepaintsBothTheBadgeAndItsRing()
    {
        PromptStackWindowTests.RunInSta(() =>
        {
            try
            {
                ThemeManager.Apply(AppTheme.CyberWall);
                var dark = (RenderTargetBitmap)AppIconHelper.CreateStateBadgeImageSource("BadgeBlockFgBrush");
                var darkFill = PixelAt(ReadPixels(dark), 16, 16).Color;
                var darkRing = PixelAt(ReadPixels(dark), 28, 16).Color;

                ThemeManager.Apply(AppTheme.Light);
                var light = (RenderTargetBitmap)AppIconHelper.CreateStateBadgeImageSource("BadgeBlockFgBrush");
                var lightFill = PixelAt(ReadPixels(light), 16, 16).Color;
                var lightRing = PixelAt(ReadPixels(light), 28, 16).Color;

                Assert.NotEqual(darkFill, lightFill);
                Assert.NotEqual(darkRing, lightRing);
                Assert.Equal(((SolidColorBrush)Application.Current.Resources["BadgeBlockFgBrush"]).Color, lightFill);
                Assert.Equal((Color)ColorConverter.ConvertFromString(ThemeManager.ActivePalette.Bg)!, lightRing);
            }
            finally
            {
                ThemeManager.Apply(AppTheme.CyberWall);
            }
        });
    }

    private static byte[] ReadPixels(BitmapSource bitmap)
    {
        var stride = bitmap.PixelWidth * 4;
        var pixels = new byte[stride * bitmap.PixelHeight];
        bitmap.CopyPixels(pixels, stride, 0);
        return pixels;
    }

    private static Pixel PixelAt(byte[] pixels, int x, int y)
    {
        var index = (y * 32 + x) * 4;
        return new Pixel(
            pixels[index + 2],
            pixels[index + 1],
            pixels[index],
            pixels[index + 3]);
    }

    private readonly record struct Pixel(byte R, byte G, byte B, byte A)
    {
        public Color Color => Color.FromArgb(A, R, G, B);
    }
}

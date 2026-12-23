using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CyberWall.Common.Settings;
using CyberWall.UI.Controls;
using CyberWall.UI.Services;
using Color = System.Windows.Media.Color;
using PathShape = System.Windows.Shapes.Path;

namespace CyberWall.Tests;

public class AdaptiveBrandingTests
{
    private static readonly double[] RenderDpis = [96d, 120d];

    private static readonly string[] RequiredBrushKeys =
    [
        BrandPalettes.IconBaseBrushKey,
        BrandPalettes.IconMidBrushKey,
        BrandPalettes.IconBrightBrushKey,
        BrandPalettes.IconTabBrushKey,
        BrandPalettes.IconLineBrushKey,
        BrandPalettes.WordmarkPrefixBrushKey,
        BrandPalettes.WordmarkSuffixBrushKey,
    ];

    private static string RepoRoot =>
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));

    private static bool IsHex(string value) =>
        value.Length == 7 && value[0] == '#' && value[1..].All(Uri.IsHexDigit);

    private static bool IsMonochrome(string hex)
    {
        var color = (Color)ColorConverter.ConvertFromString(hex)!;
        return color.R == color.G && color.G == color.B;
    }

    [Fact]
    public void BrandPalettesCoversEveryThemeAndTintWithMonochromeGraySilver()
    {
        var themes = new[] { AppTheme.CyberWall, AppTheme.Gray, AppTheme.Light };
        foreach (var theme in themes)
        {
            foreach (var tint in AccentTints.All)
            {
                var palette = BrandPalettes.Resolve(theme, tint.Id);
                Assert.True(IsHex(palette.Base), $"{theme}/{tint.Id} base invalid: {palette.Base}");
                Assert.True(IsHex(palette.Mid), $"{theme}/{tint.Id} mid invalid: {palette.Mid}");
                Assert.True(IsHex(palette.Bright), $"{theme}/{tint.Id} bright invalid: {palette.Bright}");
                Assert.True(IsHex(palette.Tab), $"{theme}/{tint.Id} tab invalid: {palette.Tab}");
                Assert.True(IsHex(palette.Line), $"{theme}/{tint.Id} line invalid: {palette.Line}");
            }
        }

        var graySilver = BrandPalettes.Resolve(AppTheme.Gray, "silver");
        Assert.True(IsMonochrome(graySilver.Base));
        Assert.True(IsMonochrome(graySilver.Mid));
        Assert.True(IsMonochrome(graySilver.Bright));
        Assert.True(IsMonochrome(graySilver.Tab));
        Assert.True(IsMonochrome(graySilver.Line));

        Assert.Equal(BrandPalettes.Resolve(AppTheme.CyberWall, "cyan"), BrandPalettes.Resolve(AppTheme.CyberWall, "unknown"));
    }

    [Fact]
    public void FillBrandResourcesSeedsAllFrozenBrushesAndBrightColor()
    {
        foreach (var theme in new[] { AppTheme.CyberWall, AppTheme.Gray, AppTheme.Light })
        {
            foreach (var tint in AccentTints.All)
            {
                var resources = new ResourceDictionary();
                ThemeManager.FillBrandResources(resources, theme, tint.Id);

                foreach (var key in RequiredBrushKeys)
                {
                    var brush = Assert.IsType<SolidColorBrush>(resources[key]);
                    Assert.True(brush.IsFrozen, $"{key} should be frozen for {theme}/{tint.Id}");
                }

                var palette = BrandPalettes.Resolve(theme, tint.Id);
                var bright = (Color)ColorConverter.ConvertFromString(palette.Bright)!;
                var text = (Color)ColorConverter.ConvertFromString(ThemeManager.Get(theme).Text)!;

                Assert.Equal(bright, Assert.IsType<Color>(resources[BrandPalettes.IconBrightColorKey]));
                Assert.Equal(
                    BrandPalettes.PrefixColor(text),
                    Assert.IsType<SolidColorBrush>(resources[BrandPalettes.WordmarkPrefixBrushKey]).Color);
                Assert.Equal(
                    BrandPalettes.MixWordmarkSuffix(bright, text),
                    Assert.IsType<SolidColorBrush>(resources[BrandPalettes.WordmarkSuffixBrushKey]).Color);
            }
        }
    }

    [Fact]
    public Task BrandIconRendersAllThreePathsWithoutClippingAt76Dip() => OnSta(() =>
    {
        var iconXaml = File.ReadAllText(Path.Combine(RepoRoot, "src", "CyberWall.UI", "Controls", "BrandIcon.xaml"));
        Assert.DoesNotContain("x:Key=\"BrandIcon", iconXaml);

        var palette = BrandPalettes.Resolve(AppTheme.CyberWall, "rose");
        var tab = (Color)ColorConverter.ConvertFromString(palette.Tab)!;
        var bright = (Color)ColorConverter.ConvertFromString(palette.Bright)!;

        foreach (var dpi in RenderDpis)
        {
            var icon = new BrandIcon { Width = 76, Height = 76 };
            var host = new Border
            {
                Width = 76,
                Height = 76,
                UseLayoutRounding = true,
                SnapsToDevicePixels = true,
                Child = icon,
            };
            ThemeManager.FillBrandResources(host.Resources, AppTheme.CyberWall, "rose");
            host.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(ThemeManager.Get(AppTheme.CyberWall).Bg)!);

            var viewbox = Assert.IsType<Viewbox>(icon.Content);
            var outerCanvas = Assert.IsType<Canvas>(viewbox.Child);
            var innerCanvas = Assert.Single(outerCanvas.Children.OfType<Canvas>());
            var paths = innerCanvas.Children.OfType<PathShape>().ToList();
            Assert.Equal(3, paths.Count);
            foreach (var path in paths)
            {
                Assert.NotNull(path.Data);
                Assert.False(path.Data.Bounds.IsEmpty);
            }

            host.Measure(new Size(76, 76));
            host.Arrange(new Rect(0, 0, 76, 76));
            host.UpdateLayout();

            var scale = dpi / 96d;
            var pxWidth = (int)Math.Ceiling(76 * scale);
            var pxHeight = (int)Math.Ceiling(76 * scale);
            var bitmap = new RenderTargetBitmap(pxWidth, pxHeight, dpi, dpi, PixelFormats.Pbgra32);
            bitmap.Render(host);

            var pixels = new byte[pxWidth * pxHeight * 4];
            bitmap.CopyPixels(pixels, pxWidth * 4, 0);

            bool HasColorNear(Color target, int yStart, int yEnd)
            {
                for (var y = Math.Max(0, yStart); y < Math.Min(pxHeight, yEnd); y++)
                {
                    for (var x = 0; x < pxWidth; x++)
                    {
                        var i = (y * pxWidth + x) * 4;
                        var b = pixels[i];
                        var g = pixels[i + 1];
                        var r = pixels[i + 2];
                        if (Math.Abs(r - target.R) + Math.Abs(g - target.G) + Math.Abs(b - target.B) < 120)
                            return true;
                    }
                }
                return false;
            }

            Assert.True(HasColorNear(tab, 0, Math.Max(6, (int)Math.Ceiling(10 * scale))), $"Top shield border missing at {dpi} DPI");
            Assert.True(HasColorNear(tab, pxHeight - Math.Max(6, (int)Math.Ceiling(10 * scale)), pxHeight), $"Bottom shield tip clipped at {dpi} DPI");
            Assert.True(HasColorNear(bright, 0, pxHeight), $"Flame missing at {dpi} DPI");
        }
    });

    [Fact]
    public void InternalSurfacesUseBrandIconWhileOsAndTutorialStayFixedCyan()
    {
        string[] adaptedXamlFiles =
        [
            Path.Combine("src", "CyberWall.UI", "MainWindow.xaml"),
            Path.Combine("src", "CyberWall.UI", "Views", "AboutView.xaml"),
            Path.Combine("src", "CyberWall.UI", "Views", "SettingsView.xaml"),
            Path.Combine("src", "CyberWall.UI", "Tray", "TrayContextMenuWindow.xaml"),
            Path.Combine("src", "CyberWall.UI", "Dialogs", "OnboardingWindow.xaml"),
            Path.Combine("src", "CyberWall.UI", "Dialogs", "TrayPinTipWindow.xaml"),
            Path.Combine("src", "CyberWall.UI", "Dialogs", "UpdateNoticeWindow.xaml"),
            Path.Combine("src", "CyberWall.UI", "Popup", "AppInfoToast.xaml"),
            Path.Combine("src", "CyberWall.UI", "Popup", "PromptStackWindow.xaml"),
        ];

        foreach (var rel in adaptedXamlFiles)
        {
            var content = File.ReadAllText(Path.Combine(RepoRoot, rel));
            Assert.Contains("BrandIcon", content);
            Assert.DoesNotContain("Assets/CyberWall.png", content);
        }

        // Fixed official cyan surfaces must remain untouched
        var pinTipCs = File.ReadAllText(Path.Combine(RepoRoot, "src", "CyberWall.UI", "Dialogs", "TrayPinTipWindow.xaml.cs"));
        Assert.Contains("PinAnim.AppIconSource = AppIconHelper.CreateShieldImageSource(24);", pinTipCs);

        var iconHelper = File.ReadAllText(Path.Combine(RepoRoot, "src", "CyberWall.UI", "Services", "AppIconHelper.cs"));
        Assert.Contains("CyberWall.ico", iconHelper);

        var aboutCs = File.ReadAllText(Path.Combine(RepoRoot, "src", "CyberWall.UI", "Views", "AboutView.xaml.cs"));
        Assert.Contains("Assets/Suite/", aboutCs);
    }

    [Fact]
    public Task ClickingWordmarkRunWalksUpToBrandingContainerWithoutThrowing() => OnSta(() =>
    {
        var prefix = new Run("Cyber");
        var suffix = new Run("Wall");
        var text = new TextBlock();
        text.Inlines.Add(prefix);
        text.Inlines.Add(suffix);
        var container = new Border { Child = text };

        foreach (var run in new[] { prefix, suffix })
        {
            DependencyObject? current = run;
            var visited = new List<DependencyObject>();
            while (current != null)
            {
                visited.Add(current);
                current = VisualTreeWalk.GetParent(current);
            }

            Assert.Contains(text, visited);
            Assert.Contains(container, visited);
        }
    });

    [Fact]
    public void NoUnguardedVisualTreeHelperGetParentInUi()
    {
        var allowed = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "VisualTreeWalk.cs",
            "OnboardingWindow.xaml.cs",
        };

        var uiRoot = Path.Combine(RepoRoot, "src", "CyberWall.UI");
        var violations = new List<string>();
        foreach (var file in Directory.EnumerateFiles(uiRoot, "*.cs", SearchOption.AllDirectories))
        {
            if (file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase) ||
                file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (allowed.Contains(Path.GetFileName(file))) continue;

            var content = File.ReadAllText(file);
            if (content.Contains("VisualTreeHelper.GetParent(", StringComparison.Ordinal))
            {
                violations.Add(Path.GetRelativePath(RepoRoot, file));
            }
        }

        Assert.Empty(violations);
    }

    private static Task OnSta(Action action)
    {
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try { action(); completion.SetResult(); }
            catch (Exception exception) { completion.SetException(exception); }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return completion.Task.WaitAsync(TimeSpan.FromSeconds(30));
    }
}

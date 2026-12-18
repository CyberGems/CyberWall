using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using CyberWall.Common.Settings;
using CyberWall.UI.Services;

namespace CyberWall.Tests;

/// <summary>
/// The modal backdrop is a borderless owned veil over the owner window: it must
/// cover the owner exactly, never activate or take clicks, and stay below the
/// dialog it belongs to (non-topmost, owned by the same owner).
/// </summary>
public class ModalBackdropTests
{
    [Fact]
    public void CreateBackdropCoversTheOwnerWithoutActivatingOrHitTesting()
    {
        PromptStackWindowTests.RunInSta(() =>
        {
            var owner = new Window
            {
                Left = -10000, Top = -10000, Width = 640, Height = 420,
                ShowInTaskbar = false, ShowActivated = false,
                WindowStartupLocation = WindowStartupLocation.Manual
            };
            owner.Show();
            try
            {
                var backdrop = ModalBackdrop.CreateBackdrop(owner);

                Assert.Equal(owner, backdrop.Owner);
                Assert.Equal(owner.Left, backdrop.Left);
                Assert.Equal(owner.Top, backdrop.Top);
                Assert.Equal(owner.Width, backdrop.Width);
                Assert.Equal(owner.Height, backdrop.Height);
                Assert.Equal(WindowStyle.None, backdrop.WindowStyle);
                Assert.True(backdrop.AllowsTransparency);
                Assert.False(backdrop.ShowActivated);
                Assert.False(backdrop.Topmost);
                Assert.False(backdrop.ShowInTaskbar);
                Assert.False(backdrop.IsHitTestVisible);
            }
            finally { owner.Close(); }
        });
    }

    [Fact]
    public void BackdropDimIsDeeperOnDarkFacesThanOnTheLightFace()
    {
        PromptStackWindowTests.RunInSta(() =>
        {
            var owner = new Window
            {
                Left = -10000, Top = -10000, Width = 200, Height = 120,
                ShowInTaskbar = false, ShowActivated = false,
                WindowStartupLocation = WindowStartupLocation.Manual
            };
            owner.Show();
            var previous = ThemeManager.CurrentTheme;
            try
            {
                ThemeManager.Apply(AppTheme.CyberWall);
                var dark = DimAlpha(owner);
                ThemeManager.Apply(AppTheme.Light);
                var light = DimAlpha(owner);

                Assert.True(dark > light, "A dark face takes more of the veil than the pale one.");
                Assert.InRange(light, 0.40, 0.44);
                Assert.InRange(dark, 0.56, 0.60);
            }
            finally
            {
                ThemeManager.Apply(previous);
                owner.Close();
            }
        });
    }

    [Fact]
    public void BlurOwnerFrostsTheOwnerContentAndRestoresItOnDispose()
    {
        PromptStackWindowTests.RunInSta(() =>
        {
            var content = new Border { Opacity = 1 };
            var owner = ShowOwner(content);
            try
            {
                using (ModalBackdrop.BlurOwner(owner))
                {
                    var blur = Assert.IsType<BlurEffect>(content.Effect);
                    Assert.Equal(4, blur.Radius);
                    Assert.Equal(0.55, content.Opacity);
                }

                Assert.Null(content.Effect);
                Assert.Equal(1, content.Opacity);
            }
            finally { owner.Close(); }
        });
    }

    [Fact]
    public void BlurOwnerSkipsOwnersThatAreNotVisible()
    {
        PromptStackWindowTests.RunInSta(() =>
        {
            var content = new Border { Opacity = 1 };
            var owner = new Window { Content = content, ShowInTaskbar = false, ShowActivated = false };

            Assert.Null(ModalBackdrop.BlurOwner(owner));
            Assert.Null(content.Effect);
            Assert.Equal(1, content.Opacity);
            owner.Close();
        });
    }

    [Fact]
    public void NestedLeasesKeepTheFrostUntilTheLastDialogCloses()
    {
        PromptStackWindowTests.RunInSta(() =>
        {
            var content = new Border { Opacity = 1 };
            var owner = ShowOwner(content);
            try
            {
                var outer = ModalBackdrop.BlurOwner(owner);
                var inner = ModalBackdrop.BlurOwner(owner);

                inner!.Dispose();
                Assert.IsType<BlurEffect>(content.Effect);
                Assert.Equal(0.55, content.Opacity);

                outer!.Dispose();
                Assert.Null(content.Effect);
                Assert.Equal(1, content.Opacity);
            }
            finally { owner.Close(); }
        });
    }

    [Fact]
    public void ShowModelessDoesNotBlurTheOwnerContent()
    {
        PromptStackWindowTests.RunInSta(() =>
        {
            var content = new Border { Opacity = 1 };
            var owner = ShowOwner(content);
            var dialog = new Window
            {
                Owner = owner, Left = -10000, Top = -10000, Width = 200, Height = 120,
                ShowInTaskbar = false, ShowActivated = false,
                WindowStartupLocation = WindowStartupLocation.Manual
            };
            try
            {
                ModalBackdrop.ShowModeless(dialog);
                Assert.Null(content.Effect);
                Assert.Equal(1, content.Opacity);
            }
            finally
            {
                dialog.Close();
                owner.Close();
            }
        });
    }

    private static Window ShowOwner(Border content)
    {
        var owner = new Window
        {
            Content = content, Left = -10000, Top = -10000, Width = 320, Height = 200,
            ShowInTaskbar = false, ShowActivated = false,
            WindowStartupLocation = WindowStartupLocation.Manual
        };
        owner.Show();
        return owner;
    }

    private static double DimAlpha(Window owner)
    {
        var backdrop = ModalBackdrop.CreateBackdrop(owner);
        var border = Assert.IsType<Border>(backdrop.Content);
        var brush = Assert.IsType<SolidColorBrush>(border.Background);
        return brush.Color.A / 255.0;
    }
}

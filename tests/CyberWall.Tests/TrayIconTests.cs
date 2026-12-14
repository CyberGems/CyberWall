using System.Drawing;
using System.Windows;
using CyberWall.UI;
using CyberWall.UI.Services;

namespace CyberWall.Tests;

public class TrayIconTests
{
    [Fact]
    public void MutedTrayIconKeepsTheOriginalSilhouetteWithItsColorRemoved()
    {
        PromptStackWindowTests.RunInSta(() =>
        {
            foreach (var size in new[] { 16, 32 })
            {
                using var original = AppIconHelper.LoadOriginalBitmap(size);
                Assert.NotNull(original);
                Assert.Equal(size, original!.Width);

                using var muted = AppIconHelper.CreateMutedBitmap(size);
                Assert.Equal(original.Width, muted.Width);
                Assert.Equal(original.Height, muted.Height);

                var opaquePixels = 0;
                for (var y = 0; y < original.Height; y++)
                for (var x = 0; x < original.Width; x++)
                {
                    var source = original.GetPixel(x, y);
                    var result = muted.GetPixel(x, y);

                    // Same silhouette: the alpha channel is copied untouched.
                    Assert.Equal(source.A, result.A);
                    if (result.A == 0) continue;

                    opaquePixels++;
                    // Same mark, no color: every visible pixel is a gray level.
                    Assert.Equal(result.R, result.G);
                    Assert.Equal(result.G, result.B);
                }

                Assert.True(opaquePixels > size, $"{size}px muted icon must keep the mark visible.");
            }
        });
    }

    [Fact]
    public void MutedTrayIconNoLongerPaintsTheGenericFallbackShield()
    {
        PromptStackWindowTests.RunInSta(() =>
        {
            using var original = AppIconHelper.LoadOriginalBitmap(32);
            Assert.NotNull(original);
            using var muted = AppIconHelper.CreateMutedBitmap(32);

            // The generic fallback always fills the middle of the mark with the same flat
            // gradient and a rounded badge, so a desaturated original differs from it while
            // both keep the full canvas transparent around the mark.
            Assert.Equal(0, muted.GetPixel(0, 0).A);
            Assert.Equal(0, muted.GetPixel(31, 31).A);

            var identicalPixels = 0;
            var total = 0;
            for (var y = 0; y < original.Height; y++)
            for (var x = 0; x < original.Width; x++)
            {
                total++;
                var source = original.GetPixel(x, y);
                var luminance = (299 * source.R + 587 * source.G + 114 * source.B) / 1000;
                var result = muted.GetPixel(x, y);
                if (source.A == result.A && result.R == luminance && result.G == luminance && result.B == luminance)
                    identicalPixels++;
            }

            Assert.Equal(total, identicalPixels);
        });
    }
}

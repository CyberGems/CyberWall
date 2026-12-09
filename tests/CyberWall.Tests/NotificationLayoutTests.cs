using System.Reflection;
using System.Windows;
using System.Windows.Threading;
using CyberWall.Common.Models;
using CyberWall.Common.Settings;
using CyberWall.UI;
using CyberWall.UI.Popup;
using CyberWall.UI.Services;

namespace CyberWall.Tests;

public class NotificationLayoutTests
{
    public static IEnumerable<object[]> Positions => Enum.GetValues<PopupPosition>()
        .Select(position => new object[] { position });

    [Theory]
    [MemberData(nameof(Positions))]
    public void MixedHeightStacksShareAnAnchorWithoutVisibleOverlap(PopupPosition position)
    {
        var area = new System.Drawing.Rectangle(-1920, -200, 1920, 1080);
        var sizes = new[] { (WidthPx: 846, HeightPx: 620), (WidthPx: 681, HeightPx: 340) };
        var origins = PopupWindowHelper.ComputeNotificationOrigins(area, sizes, 1.5, 1.5, position);
        var cards = sizes.Select((size, i) => new System.Drawing.Rectangle(
            origins[i].LeftPx + 30, origins[i].TopPx + 30, size.WidthPx - 60, size.HeightPx - 60)).ToArray();

        Assert.All(cards, card => Assert.True(area.Contains(card)));
        Assert.False(cards[0].IntersectsWith(cards[1]));
    }

    public static IEnumerable<object[]> ThemesAndArrivalOrders =>
        from theme in Enum.GetValues<AppTheme>()
        from infoFirst in new[] { true, false }
        select new object[] { theme, infoFirst };

    [Theory]
    [MemberData(nameof(ThemesAndArrivalOrders))]
    public void RealWindowsReflowWhenEitherStackArrivesGrowsOrCloses(AppTheme theme, bool infoFirst)
    {
        PromptStackWindowTests.RunInSta(() =>
        {
            var settingsProperty = typeof(App).GetProperty(nameof(App.Settings), BindingFlags.Static | BindingFlags.Public)!;
            var previousSettings = App.Settings;
            settingsProperty.SetValue(null, new AppSettings { NotificationMonitor = 0, NotificationPosition = PopupPosition.BottomRight });
            ThemeManager.Apply(theme);
            var info = new AppInfoToast("System notification", "Connection status changed.") { Opacity = 0, Topmost = false };
            var prompts = new PromptStackWindow { Opacity = 0, Topmost = false };
            try
            {
                prompts.AddCard(MakeEvent("One"));
                if (infoFirst) { info.Show(); prompts.Show(); }
                else { prompts.Show(); info.Show(); }
                PumpLayout();
                AssertSeparate(info, prompts);

                prompts.AddCard(MakeEvent("Two"));
                info.AddOrUpdateItem("Another status", string.Join(" ", Enumerable.Repeat("Network status changed.", 40)), null, ToastBadgeType.Info, null);
                PumpLayout();
                AssertSeparate(info, prompts);
                var screen = PopupWindowHelper.GetSortedScreens()[0];
                var (_, scaleY) = PopupWindowHelper.GetMonitorScale(screen);
                Assert.True(info.ActualHeight + prompts.ActualHeight - 14 <= screen.WorkingArea.Height / scaleY - 16 + 2,
                    "Both stacks must fit vertically in the work area, with scrolling for excess cards.");

                double separatedTop = info.Top;
                prompts.Close();
                PumpLayout();
                Assert.True(info.Top > separatedTop);
            }
            finally
            {
                if (prompts.IsVisible) prompts.Close();
                info.Close();
                ThemeManager.Apply(AppTheme.CyberWall);
                settingsProperty.SetValue(null, previousSettings);
            }
        });
    }

    private static ConnectionEvent MakeEvent(string name) => new()
    {
        AppPath = $@"C:\Tests\{name}.exe", RemoteAddress = "192.0.2.1", RemotePort = 443,
        Protocol = "TCP", Direction = Direction.Outbound
    };

    private static void PumpLayout()
    {
        var frame = new DispatcherFrame();
        Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ContextIdle, new Action(() => frame.Continue = false));
        Dispatcher.PushFrame(frame);
    }

    private static void AssertSeparate(Window info, Window prompts)
    {
        var infoCard = new Rect(info.Left + 20, info.Top + 20, info.ActualWidth - 40, info.ActualHeight - 40);
        var promptCard = new Rect(prompts.Left + 20, prompts.Top + 20, prompts.ActualWidth - 40, prompts.ActualHeight - 40);
        Assert.False(infoCard.IntersectsWith(promptCard), $"Info {infoCard} overlaps permissions {promptCard}");
    }
}

using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using CyberWall.Common.Settings;
using CyberWall.UI.Dialogs;
using CyberWall.UI.Services;

namespace CyberWall.Tests;

public class UpdateNoticeLayeringTests
{
    [DllImport("user32.dll")] private static extern IntPtr GetWindow(IntPtr window, uint command);
    [DllImport("user32.dll")] private static extern bool IsWindowEnabled(IntPtr window);

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void NoticeStaysAboveAndUsableWhenAboutIsOpen(bool ownerTopmost, bool noticeAlreadyOpen)
    {
        PromptStackWindowTests.RunInSta(() =>
        {
            var owner = new Window { Left = -10000, Top = -10000, Width = 200, Height = 120, ShowActivated = false, ShowInTaskbar = false, Topmost = ownerTopmost };
            owner.Show();
            var about = new AboutWindow(new AppSettings { ShowAppRecommendations = false }) { Owner = owner, Left = -10000, Top = -10000, WindowStartupLocation = WindowStartupLocation.Manual, ShowActivated = false };
            var notice = new UpdateNoticeWindow { Opacity = 0, Left = -10000, Top = -10000, WindowStartupLocation = WindowStartupLocation.Manual, ShowActivated = false };
            var current = UpdateService.GetCurrentVersion();
            notice.Render(new UpdateCheckResult(current, new Version(current.Major + 1, 0), "vNext", "https://example.invalid/release", null, null, null, null, true, null), UpdatePhase.Available, default, false, false, null);
            if (noticeAlreadyOpen) notice.Show();
            about.Activated += (_, _) => notice.EnsureAboveAbout();
            about.Loaded += (_, _) => notice.EnsureAboveAbout();
            var above = false;
            var usable = false;
            var ownerBlocked = false;
            about.Loaded += (_, _) => about.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, () =>
            {
                try
                {
                    if (!noticeAlreadyOpen) notice.Show();
                    notice.EnsureAboveAbout();
                    var noticeHandle = new WindowInteropHelper(notice).Handle;
                    usable = IsWindowEnabled(noticeHandle) && notice.IsEnabled;
                    ownerBlocked = !IsWindowEnabled(new WindowInteropHelper(owner).Handle);
                    for (var previous = GetWindow(new WindowInteropHelper(about).Handle, 3); previous != IntPtr.Zero; previous = GetWindow(previous, 3))
                    {
                        if (previous == noticeHandle) { above = true; break; }
                    }
                }
                finally { about.Close(); }
            });
            try
            {
                about.ShowDialog();
                Assert.True(above, "The update notice must stay above About.");
                Assert.True(usable, "The update notice must remain interactive during About.");
                Assert.True(ownerBlocked, "About must keep its owner disabled.");
            }
            finally { notice.Close(); about.Close(); owner.Close(); }
        });
    }
}

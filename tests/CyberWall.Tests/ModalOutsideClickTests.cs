using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using CyberWall.UI.Services;
using Xunit;

namespace CyberWall.Tests;

public class ModalOutsideClickTests
{
    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool EnableWindow(IntPtr hwnd, bool enable);

    [Fact]
    public Task OutsideClickDismissesAModalWithoutReplayingTheClick() => OnSta(() =>
    {
        var owner = CreateWindow();
        owner.Show();
        var dialog = CreateWindow();
        dialog.Owner = owner;
        var clicks = 0;
        var nativeResult = IntPtr.Zero;
        using var observer = new ModalOutsideClick(dialog, () => { clicks++; dialog.Close(); }, true, owner);
        var timeout = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
        timeout.Tick += (_, _) => dialog.Close();
        dialog.Loaded += (_, _) =>
        {
            timeout.Start();
            nativeResult = SendCursor(owner, 0x0201);
        };
        try
        {
            dialog.ShowDialog();
            Assert.Equal(1, clicks);
            Assert.Equal(new IntPtr(1), nativeResult);
            Assert.True(owner.IsEnabled);
        }
        finally
        {
            timeout.Stop();
            owner.Close();
        }
    });

    [Fact]
    public Task HoverEnabledOwnersAndNestedModalsDoNotDismissTheDialog() => OnSta(() =>
    {
        var owner = CreateWindow();
        owner.Show();
        var dialog = CreateWindow();
        dialog.Owner = owner;
        dialog.Show();
        var clicks = 0;
        using var observer = new ModalOutsideClick(dialog, () => clicks++, true, owner);
        try
        {
            SendCursor(owner, 0x0201);
            Drain();
            Assert.Equal(0, clicks);

            EnableWindow(new WindowInteropHelper(owner).Handle, false);
            SendCursor(owner, 0x0200);
            Drain();
            Assert.Equal(0, clicks);

            EnableWindow(new WindowInteropHelper(dialog).Handle, false);
            SendCursor(owner, 0x0201);
            Drain();
            Assert.Equal(0, clicks);

            EnableWindow(new WindowInteropHelper(dialog).Handle, true);
            SendCursor(owner, 0x0201);
            Drain();
            Assert.Equal(1, clicks);

            SendCursor(owner, 0x0201);
            observer.Dispose();
            Drain();
            Assert.Equal(1, clicks);
            SendCursor(owner, 0x0201);
            Drain();
            Assert.Equal(1, clicks);
        }
        finally
        {
            EnableWindow(new WindowInteropHelper(owner).Handle, true);
            dialog.Close();
            owner.Close();
        }
    });

    private static IntPtr SendCursor(Window window, int mouseMessage)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        return SendMessage(hwnd, 0x0020, hwnd, new IntPtr((mouseMessage << 16) | 0xfffe));
    }

    private static void Drain() => Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);

    private static Window CreateWindow() => new()
    {
        Left = -10000, Top = -10000, Width = 200, Height = 120,
        ShowInTaskbar = false, ShowActivated = false, WindowStartupLocation = WindowStartupLocation.Manual
    };

    private static Task OnSta(Action action)
    {
        PromptStackWindowTests.RunInSta(action);
        return Task.CompletedTask;
    }
}

using System.Windows;
using System.Windows.Interop;
using System.Runtime.InteropServices;

namespace CyberWall.UI.Services;

/// <summary>Observes clicks Windows rejects on the disabled windows behind a modal.</summary>
internal sealed class ModalOutsideClick : IDisposable
{
    private const int WmSetCursor = 0x0020;
    private readonly Window _dialog;
    private readonly Action _onClick;
    private readonly bool _suppressBeep;
    private readonly List<HwndSource> _sources = [];
    private bool _disposed;

    public ModalOutsideClick(Window dialog, Action onClick, bool suppressBeep, params Window[] surfaces)
    {
        _dialog = dialog;
        _onClick = onClick;
        _suppressBeep = suppressBeep;
        foreach (var surface in surfaces)
        {
            if (HwndSource.FromHwnd(new WindowInteropHelper(surface).Handle) is not { } source || _sources.Contains(source)) continue;
            source.AddHook(WindowMessage);
            _sources.Add(source);
        }
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsWindowEnabled(IntPtr hwnd);

    private IntPtr WindowMessage(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        // Disabled HWNDs do not receive WPF mouse events. WM_SETCURSOR carries the
        // button-down that makes DefWindowProc beep, without intercepting other apps.
        if (_disposed || message != WmSetCursor || IsWindowEnabled(hwnd) || !_dialog.IsVisible ||
            !IsWindowEnabled(new WindowInteropHelper(_dialog).Handle)) return IntPtr.Zero;
        var mouseMessage = (int)((lParam.ToInt64() >> 16) & 0xffff);
        if (mouseMessage is not (0x0201 or 0x0204 or 0x0207 or 0x020B)) return IntPtr.Zero;

        _dialog.Dispatcher.BeginInvoke(() =>
        {
            if (!_disposed && _dialog.IsVisible && IsWindowEnabled(new WindowInteropHelper(_dialog).Handle)) _onClick();
        });
        // Dismissible dialogs consume this click, so it cannot reach the owner.
        // Blocking dialogs leave native handling, including the sound, intact.
        if (_suppressBeep)
        {
            handled = true;
            return new IntPtr(1);
        }
        return IntPtr.Zero;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        foreach (var source in _sources) source.RemoveHook(WindowMessage);
        _sources.Clear();
    }
}

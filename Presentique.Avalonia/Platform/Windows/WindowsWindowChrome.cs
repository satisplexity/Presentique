using Avalonia.Controls;
using Avalonia.Threading;
using Window = Presentique.Avalonia.Controls.Window;

namespace Presentique.Avalonia.Platform.Windows;

internal sealed class WindowsWindowChrome : IDisposable
{
    private readonly Window window;
    private readonly nint hwnd;
    private nint lastSizeState = -1;
    private bool pending, disposed;

    internal WindowsWindowChrome(Window window, nint hwnd)
    {
        this.window = window;
        this.hwnd = hwnd;
        WindowsWindowInterop.ConfigureChrome(hwnd);
        Win32Properties.AddWndProcHookCallback(window, Observe);
    }

    private nint Observe(nint handle, uint message, nint wParam, nint lParam, ref bool handled)
    {
        const uint size = 0x0005, styleChanged = 0x007D, compositionChanged = 0x031E;
        if (handle != hwnd || disposed)
            return 0;
        if (message == size)
        {
            if (lastSizeState == wParam)
                return 0;
            lastSizeState = wParam;
        }
        else if (message is not (styleChanged or compositionChanged))
            return 0;

        if (!pending)
        {
            pending = true;
            Dispatcher.UIThread.Post(Refresh, DispatcherPriority.Send);
        }
        return 0;
    }

    private void Refresh()
    {
        try
        {
            if (!disposed && WindowsWindowInterop.Handle(window) == hwnd)
                WindowsWindowInterop.ConfigureChrome(hwnd);
        }
        finally
        {
            pending = false;
        }
    }

    public void Dispose()
    {
        if (disposed)
            return;
        disposed = true;
        Win32Properties.RemoveWndProcHookCallback(window, Observe);
    }
}

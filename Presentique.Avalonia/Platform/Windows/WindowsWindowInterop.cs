using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Platform;

namespace Presentique.Avalonia.Platform.Windows;

internal static class WindowsWindowInterop
{
    internal static nint Handle(Controls.Window window) =>
        OperatingSystem.IsWindows() && window.TryGetPlatformHandle() is { HandleDescriptor: "HWND" } handle
            ? handle.Handle : 0;

    internal static bool MotionAllowed()
    {
        var info = new AnimationInfo { Size = Marshal.SizeOf<AnimationInfo>() };
        return SystemParametersInfo(0x1042, 0, out int clientAnimations, 0) && clientAnimations != 0
            && SystemParametersInfo(0x0048, info.Size, ref info, 0) && info.MinimizeAnimations != 0;
    }

    internal static (uint, uint) WithSystemMenu(uint style, uint extendedStyle) =>
        (style | 0x00080000u, extendedStyle); // WS_SYSMENU

    internal static bool IsSnapped(nint hwnd) =>
        OperatingSystem.IsWindowsVersionAtLeast(10, 0, 18362) && IsWindowArranged(hwnd);

    internal static PixelRect? Bounds(nint hwnd) =>
        GetWindowRect(hwnd, out var r) ? new PixelRect(r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top) : null;

    internal static bool SetBounds(nint hwnd, PixelRect r) =>
        SetWindowPos(hwnd, 0, r.X, r.Y, r.Width, r.Height, 0x0014); // NOACTIVATE | NOZORDER

    internal static bool ChangingBounds(nint hwnd, nint parameter)
    {
        var proposed = Marshal.PtrToStructure<WindowPosition>(parameter);
        if ((proposed.Flags & 3) == 3 || Bounds(hwnd) is not { } current)
        {
            return false;
        }

        return (proposed.Flags & 1) == 0 && (proposed.Width != current.Width || proposed.Height != current.Height)
            || (proposed.Flags & 2) == 0 && (proposed.X != current.X || proposed.Y != current.Y);
    }

    internal static bool ReadNormalPlacement(nint hwnd, out NativeRect normal)
    {
        var placement = new WindowPlacement { Size = Marshal.SizeOf<WindowPlacement>() };
        bool success = GetWindowPlacement(hwnd, ref placement);
        normal = placement.Normal;
        return success;
    }

    internal static void RestoreNormalPlacement(nint hwnd, NativeRect normal)
    {
        var placement = new WindowPlacement { Size = Marshal.SizeOf<WindowPlacement>() };
        if (GetWindowPlacement(hwnd, ref placement) && placement.Show == 3) // SW_SHOWMAXIMIZED
        {
            placement.Normal = normal;
            SetWindowPlacement(hwnd, ref placement);
        }
    }

    internal static PixelPoint TaskbarTarget(Screen screen, PixelPoint center)
    {
        var bounds = screen.Bounds;
        var work = screen.WorkingArea;
        var data = new AppBarData { Size = Marshal.SizeOf<AppBarData>() };
        if (SHAppBarMessage(5, ref data) != 0 && data.Rect.Right > data.Rect.Left && data.Rect.Bottom > data.Rect.Top
            && data.Rect.Right > bounds.X && data.Rect.Left < bounds.Right
            && data.Rect.Bottom > bounds.Y && data.Rect.Top < bounds.Bottom)
        {
            return new PixelPoint(Math.Clamp(center.X, data.Rect.Left, data.Rect.Right - 1),
                Math.Clamp(center.Y, data.Rect.Top, data.Rect.Bottom - 1));
        }

        // Secondary monitors can have an auto-hidden appbar and an unreserved work area.
        int[] insets = [work.X - bounds.X, work.Y - bounds.Y, bounds.Right - work.Right, bounds.Bottom - work.Bottom];
        int edge = insets.Max() > 0 ? Array.IndexOf(insets, insets.Max()) : 3;
        for (int i = 0; i < insets.Length; i++)
        {
            data.Edge = i;
            data.Rect = new NativeRect { Left = bounds.X, Top = bounds.Y, Right = bounds.Right, Bottom = bounds.Bottom };
            if (SHAppBarMessage(0xB, ref data) != 0) // ABM_GETAUTOHIDEBAREX
            {
                edge = i;
                break;
            }
        }

        int x = Math.Clamp(center.X, bounds.X, bounds.Right - 1);
        int y = Math.Clamp(center.Y, bounds.Y, bounds.Bottom - 1);
        return edge switch
        {
            0 => new PixelPoint(bounds.X, y),
            1 => new PixelPoint(x, bounds.Y),
            2 => new PixelPoint(bounds.Right - 1, y),
            _ => new PixelPoint(x, bounds.Bottom - 1)
        };
    }

    // DWMWA_TRANSITIONS_FORCEDISABLED is a set-only DWM attribute.
    internal static bool SetTransitions(nint hwnd, int disabled) =>
        DwmSetWindowAttribute(hwnd, 3, ref disabled, sizeof(int)) == 0;

    [StructLayout(LayoutKind.Sequential)]
    internal struct NativeRect { public int Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential)]
    private struct WindowPlacement
    {
        public int Size, Flags, Show;
        public int MinX, MinY, MaxX, MaxY;
        public NativeRect Normal;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WindowPosition
    {
        public nint Window, After;
        public int X, Y, Width, Height;
        public uint Flags;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct AppBarData
    {
        public int Size;
        public nint Window;
        public uint Callback;
        public int Edge;
        public NativeRect Rect;
        public nint Param;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct AnimationInfo { public int Size, MinimizeAnimations; }

    [DllImport("shell32.dll")]
    private static extern nuint SHAppBarMessage(uint message, ref AppBarData data);

    [DllImport("user32.dll")]
    private static extern bool GetWindowPlacement(nint hwnd, ref WindowPlacement placement);

    [DllImport("user32.dll")]
    private static extern bool SetWindowPlacement(nint hwnd, ref WindowPlacement placement);

    [DllImport("user32.dll")]
    private static extern bool IsWindowArranged(nint hwnd);

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(nint hwnd, out NativeRect rect);

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(nint hwnd, nint after, int x, int y, int width, int height, uint flags);

    [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW")]
    private static extern bool SystemParametersInfo(uint action, int param, out int value, uint flags);

    [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW")]
    private static extern bool SystemParametersInfo(uint action, int param, ref AnimationInfo value, uint flags);

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(nint hwnd, uint attribute, ref int value, int size);
}

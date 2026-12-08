using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Threading;
using Presentique.Avalonia.Platform.Windows;
using Window = Presentique.Avalonia.Controls.Window;
using Role = Avalonia.Input.WindowDecorationsElementRole;

namespace Presentique.Avalonia.Animations;

internal sealed class WindowAnimator
{
    private readonly Window window;
    private readonly DispatcherTimer timer = new(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(16) };
    private readonly Stopwatch clock = new();
    private nint hwnd;
    private Role action;
    private WindowState initialState;
    private TimeSpan delay, duration;
    private PixelRect start, end;
    private PixelRect? resetBounds;
    private WindowsWindowInterop.NativeRect? normalPlacement;
    private IDisposable? transformLease, opacityLease;
    private MatrixTransform? transform;
    private Control? surface;
    private double opacity;
    private Matrix originalTransform;
    private bool started, internalChange, restoreDwm, finishing;

    internal WindowAnimator(Window window)
    {
        this.window = window;
        timer.Tick += Tick;
        if (WindowsWindowInterop.Handle(window) != 0)
            Win32Properties.AddWindowStylesCallback(window, WindowsWindowInterop.WithSystemMenu);
    }

    internal void Attach()
    {
        if (hwnd != 0)
            return;
        hwnd = WindowsWindowInterop.Handle(window);
        if (hwnd != 0)
        {
            Win32Properties.AddWndProcHookCallback(window, ObserveNativeInput);
            window.PropertyChanged += OnPropertyChanged;
            window.Screens.Changed += OnScreensChanged;
        }
    }

    internal void Detach()
    {
        Cancel();
        if (hwnd != 0)
        {
            window.Screens.Changed -= OnScreensChanged;
            window.PropertyChanged -= OnPropertyChanged;
            Win32Properties.RemoveWndProcHookCallback(window, ObserveNativeInput);
            Win32Properties.RemoveWindowStylesCallback(window, WindowsWindowInterop.WithSystemMenu);
            hwnd = 0;
        }
    }

    internal bool Request(Role role)
    {
        if (!Allowed(role))
            return false;
        if (action != Role.None || finishing)
            return true;

        initialState = window.WindowState;
        if (hwnd == 0 || !window.IsWindowAnimationEnabled || window.WindowAnimationDuration == TimeSpan.Zero
            || !WindowsWindowInterop.MotionAllowed() || WindowsWindowInterop.IsSnapped(hwnd)
            || initialState is not (WindowState.Normal or WindowState.Maximized)
            || role == Role.MaximizeButton && HasManagedSize())
        {
            Commit(role);
            return true;
        }

        action = role;
        delay = window.WindowAnimationDelay;
        duration = window.WindowAnimationDuration;
        clock.Restart();
        timer.Start();
        return true;
    }

    private bool Allowed(Role role) => role switch
    {
        Role.CloseButton => true,
        Role.MinimizeButton => window.CanMinimize,
        Role.MaximizeButton => window.CanMaximize && window.CanResize,
        _ => false
    };

    // Avalonia writes Width and Height back on native resize. Let it handle bound or auto-sized windows.
    private bool HasManagedSize() => window.SizeToContent != SizeToContent.Manual
        || BindingOperations.GetBindingExpressionBase(window, Window.WidthProperty) != null
        || BindingOperations.GetBindingExpressionBase(window, Window.HeightProperty) != null;

    private void Tick(object? sender, EventArgs e)
    {
        if (!Allowed(action))
        {
            Cancel();
            return;
        }
        if (clock.Elapsed < delay)
            return;
        if (!started)
        {
            started = true;
            if (!Prepare())
            {
                Finish();
                return;
            }
        }

        double t = Math.Min(1, (clock.Elapsed - delay).TotalSeconds / duration.TotalSeconds);
        internalChange = true;
        try
        {
            if (!Draw(t) || t >= 1)
                Finish();
        }
        finally
        {
            internalChange = false;
        }
    }

    private bool Prepare()
    {
        if (window.Screens.ScreenFromWindow(window) is not { } screen ||
            WindowsWindowInterop.Bounds(hwnd) is not { } bounds)
            return false;

        start = bounds;
        restoreDwm = WindowsWindowInterop.SetTransitions(hwnd, 1);
        if (!restoreDwm)
            return false;
        if (action == Role.MaximizeButton)
        {
            if (initialState == WindowState.Maximized)
            {
                // Let Windows resolve the restore placement, including monitor/work-area changes.
                internalChange = true;
                try
                {
                    window.SetCurrentValue(Window.WindowStateProperty, WindowState.Normal);
                    if (WindowsWindowInterop.Bounds(hwnd) is not { } restored)
                        return false;
                    resetBounds = end = restored;
                    return WindowsWindowInterop.SetBounds(hwnd, start);
                }
                finally { internalChange = false; }
            }

            var work = screen.WorkingArea;
            var client = window.PointToScreen(default);
            var pixels = PixelSize.FromSize(window.ClientSize, window.RenderScaling);
            int frameWidth = start.Width - pixels.Width, frameHeight = start.Height - pixels.Height;
            double scale = screen.Scaling;
            int width = (int)Math.Round(Math.Clamp(work.Width / scale, window.MinWidth, Math.Max(window.MinWidth, window.MaxWidth)) * scale);
            int height = (int)Math.Round(Math.Clamp(work.Height / scale, window.MinHeight, Math.Max(window.MinHeight, window.MaxHeight)) * scale);
            end = new PixelRect(work.X - (client.X - start.X), work.Y - (client.Y - start.Y),
                width + frameWidth, height + frameHeight);
            if (!WindowsWindowInterop.ReadNormalPlacement(hwnd, out var normal))
                return false;
            normalPlacement = normal;
            resetBounds = start;
            return true;
        }

        surface = window.AnimationSurface;
        if (surface == null || window.ActualTransparencyLevel != WindowTransparencyLevel.Transparent)
            return false;
        opacity = surface.Opacity;
        originalTransform = surface.RenderTransform?.Value ?? Matrix.Identity;
        transform = new MatrixTransform(originalTransform);
        transformLease = surface.SetValue(Visual.RenderTransformProperty, transform, BindingPriority.Animation);
        PixelPoint center = start.Center;
        PixelPoint target = action == Role.MinimizeButton ? WindowsWindowInterop.TaskbarTarget(screen, center)
            : new PixelPoint(center.X, center.Y - (int)Math.Round(48 * screen.Scaling));
        end = new PixelRect(start.X + target.X - center.X, start.Y + target.Y - center.Y, start.Width, start.Height);
        if (initialState == WindowState.Normal)
            resetBounds = start;
        return true;
    }

    private bool Draw(double t)
    {
        if (action == Role.MaximizeButton)
        {
            double eased = t < 0.5 ? 4 * t * t * t : 1 - Math.Pow(-2 * t + 2, 3) / 2;
            return WindowsWindowInterop.SetBounds(hwnd, Interpolate(eased));
        }

        bool closing = action == Role.CloseButton;
        double movement = Math.Pow(closing ? Math.Max(0, (t - 0.3) / 0.7) : t, 3);
        double scale = closing ? 1 - 0.05 * Math.Pow(Math.Min(1, t / 0.3), 3) : 1 - 0.9 * movement;
        var bounds = Interpolate(movement);
        var matrix = Matrix.CreateScale(scale, scale);
        if (initialState == WindowState.Normal)
        {
            if (!WindowsWindowInterop.SetBounds(hwnd, bounds))
                return false;
        }
        else
        {
            // Moving a maximized HWND can change its native restore placement.
            matrix *= Matrix.CreateTranslation((bounds.X - start.X) / window.RenderScaling,
                (bounds.Y - start.Y) / window.RenderScaling);
        }
        transform!.Matrix = originalTransform * matrix;
        var previous = opacityLease;
        opacityLease = surface!.SetValue(Visual.OpacityProperty, opacity * (1 - movement), BindingPriority.Animation);
        previous?.Dispose();
        return true;
    }

    private PixelRect Interpolate(double t)
    {
        int Mix(int a, int b) => (int)Math.Round(a + ((double)b - a) * t);
        return new PixelRect(Mix(start.X, end.X), Mix(start.Y, end.Y),
            Mix(start.Width, end.Width), Mix(start.Height, end.Height));
    }

    private void Commit(Role role)
    {
        switch (role)
        {
            case Role.CloseButton:
                window.Close();
                break;
            case Role.MinimizeButton:
                window.SetCurrentValue(Window.WindowStateProperty, WindowState.Minimized);
                break;
            case Role.MaximizeButton:
                window.SetCurrentValue(Window.WindowStateProperty,
                    initialState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized);
                break;
        }
    }

    internal void Cancel() => Stop(false);
    private void Finish() => Stop(true);

    private void Stop(bool commit)
    {
        var role = action;
        if (role == Role.None)
            return;
        action = Role.None;
        finishing = true;
        timer.Stop();
        clock.Reset();
        started = false;
        var handle = hwnd;
        try
        {
            bool apply = commit && Allowed(role);
            // After maximizing, update only the saved normal placement. Rewinding the
            // visible HWND before maximizing would produce a full-size jump on the last frame.
            if ((!apply || normalPlacement == null) && resetBounds is { } bounds && window.WindowState == WindowState.Normal)
                WindowsWindowInterop.SetBounds(handle, bounds);
            resetBounds = null;
            if (apply)
            {
                Commit(role);
                if (normalPlacement is { } normal && hwnd != 0)
                    WindowsWindowInterop.RestoreNormalPlacement(handle, normal);
            }
        }
        finally
        {
            normalPlacement = null;
            opacityLease?.Dispose();
            transformLease?.Dispose();
            opacityLease = transformLease = null;
            transform = null;
            surface = null;
            if (restoreDwm && hwnd != 0)
                WindowsWindowInterop.SetTransitions(handle, 0);
            restoreDwm = false;
            finishing = false;
        }
    }

    private void OnScreensChanged(object? sender, EventArgs e) => Cancel();

    private void OnPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (action == Role.None || internalChange)
            return;
        if (e.Property == Window.IsWindowAnimationEnabledProperty && !window.IsWindowAnimationEnabled)
            Finish();
        else if (e.Property == Window.WindowStateProperty || !window.IsVisible || !Allowed(action))
            Cancel();
    }

    private nint ObserveNativeInput(nint handle, uint message, nint wParam, nint lParam, ref bool handled)
    {
        // Yield immediately to native move/resize, keyboard, Snap, display and settings changes.
        const uint systemCommand = 0x0112, enterSizeMove = 0x0231, displayChange = 0x007E;
        const uint dpiChanged = 0x02E0, settingChange = 0x001A, nonClientLeftDown = 0x00A1, positionChanging = 0x0046;
        if (!internalChange && action != Role.None &&
            (message is systemCommand or enterSizeMove or displayChange or dpiChanged or settingChange ||
             message == nonClientLeftDown && (wParam == 2 || (wParam >= 10 && wParam <= 17)) ||
             message == positionChanging && WindowsWindowInterop.ChangingBounds(handle, lParam)))
            Cancel();
        return 0;
    }
}

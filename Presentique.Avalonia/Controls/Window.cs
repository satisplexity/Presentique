using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Chrome;
using Avalonia.Input;
using Avalonia.Interactivity;
using AvaloniaControls = Avalonia.Controls;

namespace Presentique.Avalonia.Controls;

public class Window : AvaloniaControls.Window
{
    public Window()
    {
        AddHandler(Button.ClickEvent, OnCaptionButtonClick);
    }

    private void OnCaptionButtonClick(object? sender, RoutedEventArgs e)
    {
        if (e.Source is not Button button || button.TemplatedParent != this)
            return;

        switch (WindowDecorationProperties.GetElementRole(button))
        {
            case WindowDecorationsElementRole.MinimizeButton when CanMinimize:
                SetCurrentValue(WindowStateProperty, WindowState.Minimized);
                break;
            case WindowDecorationsElementRole.MaximizeButton when CanResize && CanMaximize:
                SetCurrentValue(WindowStateProperty, WindowState == WindowState.Maximized
                    ? WindowState.Normal
                    : WindowState.Maximized);
                break;
            case WindowDecorationsElementRole.CloseButton:
                Close();
                break;
            default:
                return;
        }

        e.Handled = true;
    }

    protected override Type StyleKeyOverride => typeof(Window);

    public static readonly StyledProperty<double> CornerSmoothingProperty =
        AvaloniaProperty.Register<Window, double>(nameof(CornerSmoothing), 2);

    public double CornerSmoothing
    {
        get => GetValue(CornerSmoothingProperty);
        set => SetValue(CornerSmoothingProperty, value);
    }

    public static readonly StyledProperty<double> DepthProperty =
        AvaloniaProperty.Register<Window, double>(nameof(Depth), 1);

    public double Depth
    {
        get => GetValue(DepthProperty);
        set => SetValue(DepthProperty, value);
    }

    public static readonly StyledProperty<double> LightStrengthProperty =
        AvaloniaProperty.Register<Window, double>(nameof(LightStrength), 1);

    public double LightStrength
    {
        get => GetValue(LightStrengthProperty);
        set => SetValue(LightStrengthProperty, value);
    }

    public static readonly StyledProperty<double> LightAngleProperty =
        AvaloniaProperty.Register<Window, double>(nameof(LightAngle), 45);

    public double LightAngle
    {
        get => GetValue(LightAngleProperty);
        set => SetValue(LightAngleProperty, value);
    }
}

using Avalonia;
using AvaloniaControls = Avalonia.Controls;

namespace Presentique.Avalonia.Controls;

public class Window : AvaloniaControls.Window
{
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

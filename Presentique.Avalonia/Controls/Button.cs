using Avalonia;
using Avalonia.Media;

using AvaloniaControls = Avalonia.Controls;

namespace Presentique.Avalonia.Controls;

public class Button : AvaloniaControls.Button
{
    public static readonly StyledProperty<StreamGeometry> IconProperty =
        AvaloniaProperty.Register<Button, StreamGeometry>(nameof(Icon));

    public StreamGeometry Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    public static readonly StyledProperty<double> CornerSmoothingProperty =
        AvaloniaProperty.Register<Button, double>(nameof(CornerSmoothing), 2);

    public double CornerSmoothing
    {
        get => GetValue(CornerSmoothingProperty);
        set => SetValue(CornerSmoothingProperty, value);
    }

    public static readonly StyledProperty<double> DepthProperty =
        AvaloniaProperty.Register<Button, double>(nameof(Depth), 1);

    public double Depth
    {
        get => GetValue(DepthProperty);
        set => SetValue(DepthProperty, value);
    }

    public static readonly StyledProperty<double> LightStrengthProperty =
        AvaloniaProperty.Register<Button, double>(nameof(LightStrength), 1);

    public double LightStrength
    {
        get => GetValue(LightStrengthProperty);
        set => SetValue(LightStrengthProperty, value);
    }

    public static readonly StyledProperty<double> LightAngleProperty =
        AvaloniaProperty.Register<Button, double>(nameof(LightAngle), 45);

    public double LightAngle
    {
        get => GetValue(LightAngleProperty);
        set => SetValue(LightAngleProperty, value);
    }
}

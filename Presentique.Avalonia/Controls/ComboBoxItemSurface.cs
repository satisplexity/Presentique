using Avalonia;
using Avalonia.Media;

namespace Presentique.Avalonia.Controls;

// The template animates colors on this surface. Each realized row owns its stops.
internal sealed class ComboBoxItemSurface : ReliefSurface
{
    public static readonly StyledProperty<Color> BaseColorProperty =
        AvaloniaProperty.Register<ComboBoxItemSurface, Color>(nameof(BaseColor));
    public static readonly StyledProperty<Color> EndColorProperty =
        AvaloniaProperty.Register<ComboBoxItemSurface, Color>(nameof(EndColor));

    public Color BaseColor
    {
        get => GetValue(BaseColorProperty);
        set => SetValue(BaseColorProperty, value);
    }

    public Color EndColor
    {
        get => GetValue(EndColorProperty);
        set => SetValue(EndColorProperty, value);
    }

    private readonly LinearGradientBrush fill = new()
    {
        StartPoint = new RelativePoint(0, .5, RelativeUnit.Relative),
        EndPoint = new RelativePoint(1, .5, RelativeUnit.Relative),
        GradientStops = { new GradientStop(default, 0), new GradientStop(default, .8), new GradientStop(default, 1) }
    };

    public ComboBoxItemSurface() => Background = fill;

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == BaseColorProperty)
            fill.GradientStops[0].Color = fill.GradientStops[1].Color = BaseColor;
        else if (change.Property == EndColorProperty)
            fill.GradientStops[2].Color = EndColor;
    }
}

using Avalonia;
using Avalonia.Controls.Primitives;
using Avalonia.Media;

namespace Presentique.Controls;

/// <summary>A horizontal, two-position rocker with a recessed frame and an illuminated indicator.</summary>
public class Switch : ToggleButton
{
    /// <summary>Identifies the <see cref="UncheckedBackground"/> property.</summary>
    public static readonly StyledProperty<IBrush?> UncheckedBackgroundProperty =
        AvaloniaProperty.Register<Switch, IBrush?>(nameof(UncheckedBackground));

    /// <summary>Identifies the <see cref="CheckedBackground"/> property.</summary>
    public static readonly StyledProperty<IBrush?> CheckedBackgroundProperty =
        AvaloniaProperty.Register<Switch, IBrush?>(nameof(CheckedBackground));

    /// <summary>Identifies the <see cref="IndicatorBrush"/> property.</summary>
    public static readonly StyledProperty<IBrush?> IndicatorBrushProperty =
        AvaloniaProperty.Register<Switch, IBrush?>(nameof(IndicatorBrush));

    /// <summary>Identifies the <see cref="IndicatorActiveBrush"/> property.</summary>
    public static readonly StyledProperty<IBrush?> IndicatorActiveBrushProperty =
        AvaloniaProperty.Register<Switch, IBrush?>(nameof(IndicatorActiveBrush));

    /// <summary>Identifies the <see cref="Depth"/> property.</summary>
    public static readonly StyledProperty<double> DepthProperty =
        AvaloniaProperty.Register<Switch, double>(nameof(Depth), 4,
            validate: value => double.IsFinite(value) && value >= 0);

    /// <summary>Identifies the <see cref="AnimationDuration"/> property.</summary>
    public static readonly StyledProperty<TimeSpan> AnimationDurationProperty =
        AvaloniaProperty.Register<Switch, TimeSpan>(nameof(AnimationDuration), TimeSpan.FromMilliseconds(180),
            validate: value => value >= TimeSpan.Zero);

    /// <summary>Identifies the <see cref="IsAnimationEnabled"/> property.</summary>
    public static readonly StyledProperty<bool> IsAnimationEnabledProperty =
        AvaloniaProperty.Register<Switch, bool>(nameof(IsAnimationEnabled), true);

    /// <summary>Gets or sets the rocker fill when off.</summary>
    public IBrush? UncheckedBackground
    {
        get => GetValue(UncheckedBackgroundProperty);
        set => SetValue(UncheckedBackgroundProperty, value);
    }

    /// <summary>Gets or sets the rocker fill when on.</summary>
    public IBrush? CheckedBackground
    {
        get => GetValue(CheckedBackgroundProperty);
        set => SetValue(CheckedBackgroundProperty, value);
    }

    /// <summary>Gets or sets the unlit indicator fill.</summary>
    public IBrush? IndicatorBrush
    {
        get => GetValue(IndicatorBrushProperty);
        set => SetValue(IndicatorBrushProperty, value);
    }

    /// <summary>Gets or sets the lit indicator fill.</summary>
    public IBrush? IndicatorActiveBrush
    {
        get => GetValue(IndicatorActiveBrushProperty);
        set => SetValue(IndicatorActiveBrushProperty, value);
    }

    /// <summary>Gets or sets the raised bevel width in device-independent pixels.</summary>
    public double Depth
    {
        get => GetValue(DepthProperty);
        set => SetValue(DepthProperty, value);
    }

    /// <summary>Gets or sets the duration of a full rocker stroke.</summary>
    public TimeSpan AnimationDuration
    {
        get => GetValue(AnimationDurationProperty);
        set => SetValue(AnimationDurationProperty, value);
    }

    /// <summary>Gets or sets the value indicating whether the rocker animates.</summary>
    public bool IsAnimationEnabled
    {
        get => GetValue(IsAnimationEnabledProperty);
        set => SetValue(IsAnimationEnabledProperty, value);
    }
}

using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Media;
using Presentique.Avalonia.Controls;
namespace Presentique.Controls;

internal sealed class RockerSurface : ReliefSurface
{
    public static readonly StyledProperty<double> TiltProperty =
        AvaloniaProperty.Register<RockerSurface, double>(nameof(Tilt), -1);
    public static readonly StyledProperty<TimeSpan> AnimationDurationProperty =
        Switch.AnimationDurationProperty.AddOwner<RockerSurface>();
    public static readonly StyledProperty<bool> IsAnimationEnabledProperty =
        Switch.IsAnimationEnabledProperty.AddOwner<RockerSurface>();
    public static readonly DirectProperty<RockerSurface, double> IndicatorOpacityProperty =
        AvaloniaProperty.RegisterDirect<RockerSurface, double>(nameof(IndicatorOpacity), s => s.IndicatorOpacity);

    private readonly MatrixTransform projection = new();
    private double indicatorOpacity;

    public RockerSurface()
    {
        RenderTransform = projection;
        UpdateTransitions();
    }

    public double Tilt
    {
        get => GetValue(TiltProperty);
        set => SetValue(TiltProperty, value);
    }

    public TimeSpan AnimationDuration
    {
        get => GetValue(AnimationDurationProperty);
        set => SetValue(AnimationDurationProperty, value);
    }

    public bool IsAnimationEnabled
    {
        get => GetValue(IsAnimationEnabledProperty);
        set => SetValue(IsAnimationEnabledProperty, value);
    }

    public double IndicatorOpacity => indicatorOpacity;

    public LinearGradientBrush Shade
    {
        get;
    } = new()
    {
        StartPoint = new RelativePoint(0, .5, RelativeUnit.Relative),
        EndPoint = new RelativePoint(1, .5, RelativeUnit.Relative),
        GradientStops = { new GradientStop(default, 0), new GradientStop(default, .5), new GradientStop(default, 1) }
    };

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == AnimationDurationProperty || change.Property == IsAnimationEnabledProperty)
            UpdateTransitions();
        if (change.Property == TiltProperty || change.Property == BoundsProperty)
            UpdateProjection();
    }

    private void UpdateTransitions()
    {
        Transitions = IsAnimationEnabled && AnimationDuration > TimeSpan.Zero
            ? new Transitions
            {
                new DoubleTransition { Property = TiltProperty, Duration = AnimationDuration, Easing = new RockerEasing() },
                new BrushTransition { Property = BackgroundProperty, Duration = AnimationDuration, Easing = new CubicEaseInOut() }
            }
            : null;
    }

    private void UpdateProjection()
    {
        // Perspective about the centre. Compensate for foreshortening at the ends
        // so the key stays inside its socket regardless of its aspect ratio.
        var half = Bounds.Width / 2;
        if (half <= 0)
            return;

        var slope = .105 * Tilt;
        projection.Matrix = new Matrix(1 - .025 * Tilt * Tilt, 0, slope / half,
                                       0, 1, 0,
                                       half * slope, 0, 1);

        // The socket shades the recessed half of the key.
        Shade.GradientStops[0].Color = Color.FromArgb((byte)(100 * Math.Clamp(-Tilt, 0, 1)), 0, 0, 0);
        Shade.GradientStops[2].Color = Color.FromArgb((byte)(100 * Math.Clamp(Tilt, 0, 1)), 0, 0, 0);
        SetAndRaise(IndicatorOpacityProperty, ref indicatorOpacity, Math.Clamp(.5 + Tilt, 0, 1));
    }

    private sealed class RockerEasing : Easing
    {
        public override double Ease(double progress)
        {
            // Smooth take-up, then a short overshoot of the detent.
            var t = Math.Min(progress / .8, 1);
            var settle = Math.Max((progress - .8) / .2, 0);
            return 1.025 * t * t * (3 - 2 * t) - .025 * settle * settle * (3 - 2 * settle);
        }
    }
}

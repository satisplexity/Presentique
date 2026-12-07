using Presentique.Avalonia.Rendering;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Metadata;
using Avalonia;

namespace Presentique.Avalonia.Controls;

public class ReliefSurface : Control
{
    private Decorator? contentHost;
    private SuperellipseGeometry cachedShape;
    private Geometry? cachedClip;

    public static readonly StyledProperty<Control?> ChildProperty =
        AvaloniaProperty.Register<ReliefSurface, Control?>(nameof(Child));

    [Content]
    public Control? Child
    {
        get => GetValue(ChildProperty);
        set => SetValue(ChildProperty, value);
    }

    public static readonly StyledProperty<Thickness> PaddingProperty =
        Decorator.PaddingProperty.AddOwner<ReliefSurface>();

    public Thickness Padding
    {
        get => GetValue(PaddingProperty);
        set => SetValue(PaddingProperty, value);
    }

    public static readonly StyledProperty<bool> ClipContentProperty =
        AvaloniaProperty.Register<ReliefSurface, bool>(nameof(ClipContent), true);

    public bool ClipContent
    {
        get => GetValue(ClipContentProperty);
        set => SetValue(ClipContentProperty, value);
    }

    public static readonly StyledProperty<IBrush?> BackgroundProperty =
        Border.BackgroundProperty.AddOwner<ReliefSurface>();
    
    public IBrush? Background
    { 
        get => GetValue(BackgroundProperty); 
        set => SetValue(BackgroundProperty, value); 
    }

    public static readonly StyledProperty<CornerRadius> CornerRadiusProperty =
        Border.CornerRadiusProperty.AddOwner<ReliefSurface>();
    
    public CornerRadius CornerRadius 
    { 
        get => GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    public static readonly StyledProperty<double> CornerSmoothingProperty =
        AvaloniaProperty.Register<ReliefSurface, double>
        (nameof(CornerSmoothing),2, validate: v => double.IsFinite(v) && v >= 0 && v <= 10);
    
    public double CornerSmoothing
    { 
        get => GetValue(CornerSmoothingProperty); 
        set => SetValue(CornerSmoothingProperty, value);
    }

    public static readonly StyledProperty<double> DepthProperty =
        AvaloniaProperty.Register<ReliefSurface, double>
        (nameof(Depth), 1, validate: double.IsFinite);
    
    public double Depth 
    { 
        get => GetValue(DepthProperty); 
        set => SetValue(DepthProperty, value); 
    }

    public static readonly StyledProperty<double> LightStrengthProperty =
        AvaloniaProperty.Register<ReliefSurface, double>
        (nameof(LightStrength), 1, validate: v => double.IsFinite(v) && v >= 0);
    
    public double LightStrength 
    {
        get => GetValue(LightStrengthProperty); 
        set => SetValue(LightStrengthProperty, value); 
    }

    public static readonly StyledProperty<double> LightAngleProperty =
        AvaloniaProperty.Register<ReliefSurface, double>
        (nameof(LightAngle), 45, validate: double.IsFinite);
    
    public double LightAngle 
    {
        get => GetValue(LightAngleProperty); 
        set => SetValue(LightAngleProperty, value); 
    }

    static ReliefSurface()
    {
        AffectsRender<ReliefSurface>(
            BackgroundProperty, 
            CornerRadiusProperty, 
            CornerSmoothingProperty,
            DepthProperty, 
            LightStrengthProperty,
            LightAngleProperty);

        AffectsMeasure<ReliefSurface>(ChildProperty, PaddingProperty);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ChildProperty)
        {
            if (contentHost is null && Child is not null)
            {
                contentHost = new Decorator { Padding = Padding };
                LogicalChildren.Add(contentHost);
                VisualChildren.Add(contentHost);
            }

            if (contentHost is not null)
            {
                contentHost.Child = Child;
            }
            UpdateClip();
        }
        else if (change.Property == PaddingProperty && contentHost is not null)
        {
            contentHost.Padding = Padding;
        }
        else if (change.Property == CornerRadiusProperty || change.Property == CornerSmoothingProperty
            || change.Property == ClipContentProperty || (change.Property == BoundsProperty
                && change.GetOldValue<Rect>().Size != Bounds.Size))
        {
            UpdateClip();
        }
    }

    private void UpdateClip()
    {
        if (contentHost is null)
        {
            return;
        }

        if (Child is null || !ClipContent)
        {
            contentHost.Clip = null;
            return;
        }

        var shape = SuperellipseGeometry.Create(Bounds.Size, CornerRadius, CornerSmoothing);
        if (cachedClip is null || cachedShape != shape)
        {
            cachedClip = shape.BuildClip();
            cachedShape = shape;
        }
        contentHost.Clip = cachedClip;
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        if (Child is null)
        {
            return new Size(Padding.Left + Padding.Right, Padding.Top + Padding.Bottom);
        }

        contentHost!.Measure(availableSize);
        return contentHost.DesiredSize;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        contentHost?.Arrange(new Rect(finalSize));
        return finalSize;
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);

        if (Bounds.Width <= 0 || Bounds.Height <= 0 || Background is null)
        {
            return;
        }
            
        context.Custom(new ReliefDrawOperation(
            new Rect(Bounds.Size),
            Background.ToImmutable(),
            CornerRadius,
            CornerSmoothing, 
            Depth,
            LightStrength, 
            LightAngle));
    }
}

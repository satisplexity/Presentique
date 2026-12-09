using Avalonia;
using Avalonia.Media;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;

using AvaloniaControls = Avalonia.Controls;

namespace Presentique.Avalonia.Controls;

public class Button : AvaloniaControls.Button
{
    public static readonly StyledProperty<StreamGeometry?> IconProperty =
        AvaloniaProperty.Register<Button, StreamGeometry?>(nameof(Icon));

    public StreamGeometry? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    public static readonly StyledProperty<bool> UseSquareShapeProperty =
        AvaloniaProperty.Register<Button, bool>(nameof(UseSquareShape), true);

    public static readonly StyledProperty<double> ContentSpacingProperty =
        AvaloniaProperty.Register<Button, double>(nameof(ContentSpacing), 5,
            validate: value => double.IsFinite(value) && value >= 0);

    public static readonly StyledProperty<IconPosition> IconPositionProperty =
        AvaloniaProperty.Register<Button, IconPosition>(nameof(IconPosition), IconPosition.Left);

    public bool UseSquareShape
    {
        get => GetValue(UseSquareShapeProperty);
        set => SetValue(UseSquareShapeProperty, value);
    }

    public double ContentSpacing
    {
        get => GetValue(ContentSpacingProperty);
        set => SetValue(ContentSpacingProperty, value);
    }

    public IconPosition IconPosition
    {
        get => GetValue(IconPositionProperty);
        set => SetValue(IconPositionProperty, value);
    }

    private PathIcon? iconPart;
    private double arrangedHeight = double.NaN;
    private bool HasContent => Content is string text ? !string.IsNullOrWhiteSpace(text) : Content != null;
    private bool IsSquare => Icon != null && !HasContent && UseSquareShape;

    static Button()
    {
        WidthProperty.OverrideMetadata<Button>(new StyledPropertyMetadata<double>(double.NaN,
            coerce: (owner, width) => owner is Button { IsSquare: true } button ? button.arrangedHeight : width));
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        iconPart = e.NameScope.Find<PathIcon>("PART_Icon");
        UpdateContentState();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        var property = change.Property;
        if (property == IconProperty || property == ContentProperty || property == UseSquareShapeProperty)
        {
            UpdateContentState();
            CoerceValue(WidthProperty);
            InvalidateMeasure();
        }
        else if (property == FontSizeProperty || property == FontFamilyProperty ||
                 property == FontWeightProperty || property == FontStyleProperty || property == FontStretchProperty)
            UpdateIconSize();
    }

    private void UpdateContentState()
    {
        PseudoClasses.Set(":has-icon", Icon != null);
        PseudoClasses.Set(":has-content", HasContent);
        PseudoClasses.Set(":square", IsSquare);
        UpdateIconSize();
    }

    private void UpdateIconSize()
    {
        if (iconPart == null || Icon == null)
            return;
        double size = FontSize;
        if (HasContent && Content is string &&
            FontManager.Current.TryGetGlyphTypeface(new Typeface(FontFamily, FontStyle, FontWeight, FontStretch), out var face))
            size *= (double)face.Metrics.LineSpacing / face.Metrics.DesignEmHeight;
        iconPart.Width = iconPart.Height = size;
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var desired = base.MeasureOverride(availableSize);
        return IsSquare && double.IsNaN(Height)
            ? new Size(Math.Clamp(desired.Height, MinHeight, Math.Max(MinHeight, MaxHeight)), desired.Height)
            : desired;
    }

    protected override void ArrangeCore(Rect finalRect)
    {
        base.ArrangeCore(finalRect);
        if (arrangedHeight != Bounds.Height)
        {
            arrangedHeight = Bounds.Height;
            if (IsSquare)
                CoerceValue(WidthProperty);
        }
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

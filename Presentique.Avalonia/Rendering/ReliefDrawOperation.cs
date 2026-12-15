using Avalonia;
using Avalonia.Media;
using Avalonia.Rendering.SceneGraph;
using Avalonia.Skia;
using Presentique.Avalonia.Controls;
using SkiaSharp;
namespace Presentique.Avalonia.Rendering;

internal sealed class ReliefDrawOperation(
    Rect bounds,
    IBrush? background,
    CornerRadius radii,
    double smoothing,
    double depth,
    double strength,
    double angle,
    Color glowColor = default,
    double glowOpacity = 0,
    SelectionGlowPosition glowPosition = SelectionGlowPosition.Bottom) : ICustomDrawOperation
{
    public Rect Bounds { get; } = bounds;

    private IBrush? Background { get; } = background;
    private SuperellipseGeometry Shape { get; } = SuperellipseGeometry.Create(bounds.Size, radii, smoothing);

    private double Depth { get; } = depth;
    private double Strength { get; } = strength;
    private double Angle { get; } = angle;

    private Color GlowColor { get; } = glowColor;
    private double GlowOpacity { get; } = glowOpacity;
    private SelectionGlowPosition GlowPosition { get; } = glowPosition;

    public void Dispose()
    {
    }

    public bool HitTest(Point p) => Background is not null && Shape.Contains(p);

    public bool Equals(ICustomDrawOperation? other)
        => other is ReliefDrawOperation operation
        && Equals(Background, operation.Background)
        && Shape == operation.Shape
        && Strength == operation.Strength
        && Bounds == operation.Bounds
        && Depth == operation.Depth
        && Angle == operation.Angle
        && GlowColor == operation.GlowColor
        && GlowOpacity == operation.GlowOpacity
        && GlowPosition == operation.GlowPosition;

    public void Render(ImmediateDrawingContext context)
    {
        ISkiaSharpApiLeaseFeature feature =
            context.TryGetFeature<ISkiaSharpApiLeaseFeature>()
            ?? throw new NotSupportedException("ReliefSurface requires the Avalonia Skia renderer.");

        using ISkiaSharpApiLease lease = feature.Lease();
        Draw(lease.SkCanvas, (float)lease.CurrentOpacity);
    }

    internal void Draw(SKCanvas canvas, float opacity = 1)
    {
        Size size = Shape.Size;
        SKRuntimeEffect effect = ReliefShader.Effect;

        using SKShader? fill = Background is null ? null : ReliefBrushConverter.Create(Background, size);
        using SKRuntimeEffectUniforms uniforms = CreateUniforms(effect, canvas.TotalMatrix, opacity);
        using var children = new SKRuntimeEffectChildren(effect) { ["background"] = fill };
        using SKShader shader = effect.ToShader(uniforms, children);
        using var paint = new SKPaint { Shader = shader, IsAntialias = true };

        canvas.DrawRect(new SKRect(0, 0, (float)size.Width, (float)size.Height), paint);
    }

    private SKRuntimeEffectUniforms CreateUniforms(SKRuntimeEffect effect, SKMatrix matrix, float opacity)
    {
        Size size = Shape.Size;
        double maximumDepth = Math.Min(size.Width, size.Height) / 2;

        return new SKRuntimeEffectUniforms(effect)
        {
            ["size"] = new[] { (float)size.Width, (float)size.Height },
            ["radii"] = new[] { (float)Shape.Radii.TopLeft, (float)Shape.Radii.TopRight, (float)Shape.Radii.BottomRight, (float)Shape.Radii.BottomLeft },
            ["exponent"] = (float)Shape.Exponent,
            ["depth"] = (float)Math.Clamp(Depth, -maximumDepth, maximumDepth),
            ["strength"] = (float)Math.Min(Strength, 100),
            ["light"] = GetLightDirection(),
            ["aa"] = (float)(0.75 / GetPixelScale(matrix)),
            ["overlay"] = Background is null ? 1f : 0f,
            ["glow"] = new[] { GlowColor.R / 255f, GlowColor.G / 255f, GlowColor.B / 255f,
                (float)(GlowColor.A / 255.0 * GlowOpacity) },
            ["glowOrigin"] = GlowPosition switch
            {
                SelectionGlowPosition.Left => new[] { 0f, 0.5f },
                SelectionGlowPosition.Top => new[] { 0.5f, 0f },
                SelectionGlowPosition.Right => new[] { 1f, 0.5f },
                _ => new[] { 0.5f, 1f }
            },
            ["opacity"] = opacity
        };
    }

    private float[] GetLightDirection()
    {
        double radians = Angle % 360 * Math.PI / 180;
        double normalization = Math.Sqrt(2);

        return
        [
            (float)(Math.Sin(radians) / normalization),
            (float)(-Math.Cos(radians) / normalization),
            (float)(1 / normalization)
        ];
    }

    private static double GetPixelScale(SKMatrix matrix)
    {
        double horizontalScale = Math.Sqrt(matrix.ScaleX * matrix.ScaleX + matrix.SkewY * matrix.SkewY);
        double verticalScale = Math.Sqrt(matrix.ScaleY * matrix.ScaleY + matrix.SkewX * matrix.SkewX);

        return Math.Max(0.001, Math.Min(horizontalScale, verticalScale));
    }
}

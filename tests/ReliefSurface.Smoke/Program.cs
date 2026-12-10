using Avalonia;
using Avalonia.Media;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Presentique.Avalonia.Controls;
using Presentique.Avalonia.Rendering;
using SkiaSharp;

static void Check(bool condition, string message)
{
    if (!condition) throw new Exception(message);
}
static SKBitmap Render(IBrush brush, double depth = 4, double strength = 1, double angle = 0,
    CornerRadius? corners = null, double smoothing = 2, float opacity = 1)
{
    var bitmap = new SKBitmap(200, 120);
    using var canvas = new SKCanvas(bitmap);
    canvas.Clear(SKColors.Transparent);
    new ReliefDrawOperation(new Rect(0, 0, 200, 120), brush.ToImmutable(), corners ?? new CornerRadius(24),
        smoothing, depth, strength, angle).Draw(canvas, opacity);
    return bitmap;
}
static double Brightness(SKColor c) => c.Red + c.Green + c.Blue;
var solid = new SolidColorBrush(Avalonia.Media.Color.Parse("#808080"));
using var raised = Render(solid);
using var inset = Render(solid, -4);
Check(raised.GetPixel(0, 0).Alpha == 0, "Corners must be transparent.");
Check(raised.GetPixel(100, 60) == new SKColor(128, 128, 128), "Flat face must preserve background.");
Check(Brightness(raised.GetPixel(100, 1)) > Brightness(raised.GetPixel(100, 118)), "Top light must illuminate top bevel.");
Check(Brightness(inset.GetPixel(100, 1)) < Brightness(inset.GetPixel(100, 118)), "Negative depth must reverse normals.");
foreach (var (position, x, y) in new[]
{
    (SelectionGlowPosition.Left, 5, 60),
    (SelectionGlowPosition.Top, 100, 5),
    (SelectionGlowPosition.Right, 194, 60),
    (SelectionGlowPosition.Bottom, 100, 114)
})
{
    using var bitmap = new SKBitmap(200, 120);
    using var canvas = new SKCanvas(bitmap);
    canvas.Clear(SKColors.Transparent);
    using var operation = new ReliefDrawOperation(new Rect(0, 0, 200, 120), solid, new CornerRadius(24),
        2, -3, 1, 0, Colors.Red, 0.62, position);
    operation.Draw(canvas);
    var peak = bitmap.GetPixel(x, y);
    var faceCenter = bitmap.GetPixel(100, 60);
    var opposite = bitmap.GetPixel(199 - x, 119 - y);
    var end = bitmap.GetPixel(x == 100 ? 30 : x, y == 60 ? 26 : y);
    Check(peak.Red > faceCenter.Red && faceCenter.Red >= opposite.Red && peak.Red > end.Red,
        $"{position} glow must fade inward and along the selected side.");
    Check(bitmap.GetPixel(0, 0).Alpha == 0, $"{position} glow must respect the corner geometry.");
}
using var flat = Render(solid, 0);
using var unlit = Render(solid, 4, 0);
Check(flat.GetPixel(100, 1) == unlit.GetPixel(100, 1), "Zero light and zero depth must leave the background unchanged.");
using var transparent = Render(new SolidColorBrush(Avalonia.Media.Color.Parse("#80808080")), opacity: 0.5f);
Check(Math.Abs(transparent.GetPixel(100, 60).Alpha - 64) <= 1, "Brush and control alpha must multiply.");
using var circular = Render(solid, corners: new CornerRadius(24), smoothing: 0);
Check(raised.GetPixel(4, 4).Alpha > circular.GetPixel(4, 4).Alpha, "Smoothing must change the superellipse contour.");
using var mixed = Render(solid, corners: new CornerRadius(0, 24, 40, 12));
Check(mixed.GetPixel(1, 1).Alpha > 200 && mixed.GetPixel(198, 1).Alpha == 0, "Corner radii must remain independent.");
var stops = new GradientStops { new(Colors.Red, 0), new(Colors.Blue, 1) };
IBrush[] brushes = [
    new LinearGradientBrush { StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative), EndPoint = new RelativePoint(1, 0, RelativeUnit.Relative), GradientStops = stops },
    new RadialGradientBrush { Center = new RelativePoint(0, 0, RelativeUnit.Relative), GradientOrigin = new RelativePoint(0, 0, RelativeUnit.Relative), RadiusX = new RelativeScalar(1, RelativeUnit.Relative), RadiusY = new RelativeScalar(1, RelativeUnit.Relative), GradientStops = stops },
    new ConicGradientBrush { GradientStops = stops }
];
foreach (var brush in brushes)
{
    using var bitmap = Render(brush);
    Check(bitmap.GetPixel(100, 60).Alpha == 255, $"{brush.GetType().Name} must render.");
    Check(bitmap.GetPixel(25, 60) != bitmap.GetPixel(175, 60), $"{brush.GetType().Name} must vary spatially.");
}
using var radial = Render(brushes[1]);
Check(radial.GetPixel(25, 1).Red > radial.GetPixel(25, 1).Blue, "Radial bevel near origin must use red background.");
Check(radial.GetPixel(175, 1).Blue > radial.GetPixel(175, 1).Red, "Radial bevel far from origin must use blue background.");
var identityBrush = new LinearGradientBrush
{
    StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
    EndPoint = new RelativePoint(1, 0, RelativeUnit.Relative),
    GradientStops = stops, Transform = new MatrixTransform(Matrix.Identity)
};
using var identity = Render(identityBrush, 0);
using var original = Render(brushes[0], 0);
Check(identity.GetPixel(100, 60) == original.GetPixel(100, 60), "Identity brush transform must preserve the shader.");
var shiftedRadial = new RadialGradientBrush
{
    Center = new RelativePoint(0, 0, RelativeUnit.Relative),
    GradientOrigin = new RelativePoint(0, 0, RelativeUnit.Relative),
    RadiusX = new RelativeScalar(1, RelativeUnit.Relative),
    RadiusY = new RelativeScalar(1, RelativeUnit.Relative), GradientStops = stops,
    Transform = new TranslateTransform(20, 0)
};
using var shifted = Render(shiftedRadial, 0);
using var radialFlat = Render(brushes[1], 0);
Check(shifted.GetPixel(120, 60) == radialFlat.GetPixel(100, 60), "Brush transform must compose with radial ellipse geometry.");
using var rightLight = Render(solid, angle: 90);
Check(Brightness(rightLight.GetPixel(198, 60)) > Brightness(rightLight.GetPixel(1, 60)), "Ninety degrees must light the right edge.");
using var oversized = Render(solid, corners: new CornerRadius(1000, 2000, 3000, 4000));
Check(oversized.GetPixel(100, 60).Alpha == 255, "Oversized corner radii must normalize without removing the face.");
using var montage = new SKBitmap(600, 240);
using (var canvas = new SKCanvas(montage))
{
    canvas.Clear(new SKColor(25, 25, 25));
    for (int i = 0; i < 3; i++)
    {
        using var top = Render(brushes[i]);
        using var bottom = Render(brushes[i], -4);
        canvas.DrawBitmap(top, i * 200, 0);
        canvas.DrawBitmap(bottom, i * 200, 120);
    }
}
if (args.Length > 0)
{
    using var image = SKImage.FromBitmap(montage);
    using var data = image.Encode(SKEncodedImageFormat.Png, 100);
    using var stream = File.Create(args[0]);
    data.SaveTo(stream);
}
Console.WriteLine("PASS: runtime shader compilation, three gradients, local bevel colors, lighting, inset, alpha, corners and smoothing.");

AppBuilder.Configure<Application>()
    .UseStandardRuntimePlatformSubsystem()
    .UseWindowingSubsystem(() => { }, "Smoke")
    .UseTextShapingSubsystem(() => { }, "Smoke")
    .UseSkia()
    .SetupWithoutStarting();

foreach (Panel group in new Panel[] { new Grid(), new StackPanel() })
{
    var source = new NavigationButton { IsChecked = true };
    var first = new NavigationButton();
    first.Bind(NavigationButton.IsCheckedProperty,
        new Avalonia.Data.Binding(nameof(source.IsChecked)) { Source = source });
    group.Children.Add(first);
    var second = new NavigationButton { IsChecked = true };
    group.Children.Add(second);
    Check(second.IsChecked && !first.IsChecked && !source.IsChecked,
        "Adding a checked sibling must clear the previous selection and update its binding.");

    var nested = new StackPanel();
    group.Children.Add(nested);
    var independent = new NavigationButton { IsChecked = true };
    nested.Children.Add(independent);
    source.IsChecked = true;
    Check(first.IsChecked && !second.IsChecked && independent.IsChecked,
        "Selecting through a binding must affect only immediate siblings.");
    group.Children.Remove(first);
    nested.Children.Add(first);
    Check(first.IsChecked && !independent.IsChecked, "Moving a selected button must reconcile its new group.");
    second.IsChecked = true;
    Check(first.IsChecked && second.IsChecked, "Moving a button must release it from its old group.");
}
Console.WriteLine("PASS: NavigationButton groups, initial selection, two-way binding and reparenting.");

var size = new Size(200, 120);
var normalized = SuperellipseGeometry.Create(size, new CornerRadius(0, 60, 180, 90), 10);
Check(normalized.Radii == new CornerRadius(0, 30, 90, 45), "Adjacent radii must scale proportionally.");
foreach (double smoothing in new[] { 0.0, 2.0, 10.0 })
{
    var corners = new CornerRadius(0, 80, 140, 50);
    var shape = SuperellipseGeometry.Create(size, corners, smoothing);
    var clip = shape.BuildClip();
    using var reference = Render(solid, depth: 0, corners: corners, smoothing: smoothing);
    for (int y = 0; y < reference.Height; y++)
    {
        for (int x = 0; x < reference.Width; x++)
        {
            byte alpha = reference.GetPixel(x, y).Alpha;
            if (alpha < 110 || alpha > 145)
            {
                var point = new Point(x + 0.5, y + 0.5);
                Check(clip.FillContains(point) == (alpha > 127), $"Clip differs from shader at {point} (n={shape.Exponent}).");
                Check(shape.Contains(point) == (alpha > 127), "Background hit test differs from shader.");
            }
        }
    }
}

foreach (Size extent in new[] { default(Size), new Size(0.001, 0.002), size })
{
    var extreme = SuperellipseGeometry.Create(extent, new CornerRadius(double.MaxValue), 10);
    Check(double.IsFinite(extreme.Radii.TopLeft) && extreme.Radii.TopLeft <= extent.Width,
        "Extreme radii must produce finite coordinates.");
    Check(double.IsFinite(extreme.BuildClip().Bounds.Width), "The clip must have finite bounds.");
}

var surface = new ReliefSurface { CornerRadius = new CornerRadius(30), Padding = new Thickness(5) };
var userClip = new RectangleGeometry(new Rect(0, 0, 90, 40));
surface.Child = new Border { Clip = userClip };
surface.Measure(size);
surface.Arrange(new Rect(size));
var host = (Decorator)surface.GetVisualChildren().Single();
var cached = host.Clip;
Check(cached is StreamGeometry && surface.Child.Bounds == new Rect(5, 5, 190, 110), "Padded child layout.");
surface.Depth++;
surface.LightStrength++;
surface.LightAngle++;
surface.Background = Brushes.Blue;
surface.Arrange(new Rect(10, 10, 200, 120));
Check(ReferenceEquals(cached, host.Clip), "Lighting and position must preserve the cached clip.");
surface.ClipContent = false;
Check(host.Clip is null && surface.Child.Clip == userClip, "Disabling clipping must preserve the user's clip.");
surface.Child = null;
surface.Child = new Border();
surface.ClipContent = true;
Check(ReferenceEquals(cached, host.Clip), "Toggling clipping and replacing content must reuse geometry.");
surface.CornerSmoothing++;
Check(!ReferenceEquals(cached, host.Clip), "A shape change must replace the clip.");
cached = host.Clip;
surface.Measure(size);
surface.Arrange(new Rect(0, 0, 160, 90));
Check(!ReferenceEquals(cached, host.Clip), "A size change must replace the clip.");
Console.WriteLine("PASS: shader/clip agreement, normalization, extreme radii, padding and clip caching.");

static SKBitmap RenderSurface(ReliefSurface target, Size extent)
{
    target.Measure(extent);
    target.Arrange(new Rect(extent));
    using var snapshot = new Avalonia.Media.Imaging.RenderTargetBitmap(
        new PixelSize((int)extent.Width, (int)extent.Height));
    snapshot.Render(target);
    using var stream = new MemoryStream();
    snapshot.Save(stream, Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
    stream.Position = 0;
    return SKBitmap.Decode(stream);
}

var content = new Border { Background = Brushes.CornflowerBlue };
var placementSurface = new ReliefSurface
{
    Background = Brushes.Red,
    CornerRadius = new CornerRadius(0, 40, 30, 20),
    Child = content,
    Depth = 16,
    LightAngle = 0
};
Check(placementSurface.ReliefPlacement == ReliefPlacement.Background, "Background must be the default.");
using var behind = RenderSurface(placementSurface, size);
var placementHost = (Decorator)placementSurface.GetVisualChildren().Single();
var originalClip = placementHost.Clip;
Rect originalBounds = content.Bounds;
placementSurface.ReliefPlacement = ReliefPlacement.Foreground;
using var above = RenderSurface(placementSurface, size);
var layer = (Control)placementSurface.GetVisualChildren().Last();
Check(!layer.IsHitTestVisible && !layer.Focusable && layer.Bounds.Size == size, "Overlay must be passive and cover the surface.");
Check(content == placementSurface.Child && content.Bounds == originalBounds && originalClip == placementHost.Clip,
    "Changing placement must preserve content, layout and clip.");
var center = behind.GetPixel(100, 60);
Check(above.GetPixel(100, 60) == center && above.GetPixel(198, 1).Alpha == 0, "Overlay must preserve center and clipped corner.");
Check(behind.GetPixel(100, 118) == center && Brightness(above.GetPixel(100, 118)) < Brightness(center),
    "Foreground bevel must shade opaque content.");
placementSurface.Depth = -16;
using var inverted = RenderSurface(placementSurface, size);
Check(Brightness(inverted.GetPixel(100, 1)) < Brightness(inverted.GetPixel(100, 118)), "Inset must reverse the bevel.");
Check(placementHost.Clip == originalClip, "Animated depth must reuse the clip.");
placementSurface.Depth = 0;
using var zeroDepth = RenderSurface(placementSurface, size);
placementSurface.Depth = 16;
placementSurface.LightStrength = 0;
using var zeroLight = RenderSurface(placementSurface, size);
Check(zeroDepth.GetPixel(100, 118) == center && zeroLight.GetPixel(100, 118) == center, "Disabled bevel must be invisible.");
placementSurface.LightStrength = 2;
placementSurface.ClipContent = false;
foreach (ReliefPlacement placement in Enum.GetValues<ReliefPlacement>())
{
    placementSurface.ReliefPlacement = placement;
    using var unclipped = RenderSurface(placementSurface, size);
    Check(unclipped.GetPixel(198, 1) == center, "Unclipped child outside the silhouette must retain its color.");
}
placementSurface.ClipContent = true;
Check(originalClip == placementHost.Clip, "Re-enabling clipping across placement changes must reuse the clip.");
placementSurface.Child = new ReliefSurface { Background = new SolidColorBrush(Colors.Green, 0.5) };
foreach (IBrush? brush in new IBrush?[] { null, Brushes.Transparent, new SolidColorBrush(Colors.Red, 0.5) })
{
    placementSurface.Background = brush;
    placementSurface.ReliefPlacement = ReliefPlacement.Background;
    using var flatCenter = RenderSurface(placementSurface, new Size(160, 90));
    placementSurface.ReliefPlacement = ReliefPlacement.Foreground;
    using var litCenter = RenderSurface(placementSurface, new Size(160, 90));
    Check(flatCenter.GetPixel(80, 45) == litCenter.GetPixel(80, 45) && litCenter.GetPixel(158, 1).Alpha == 0,
        "Resized nested translucent content must retain its center and silhouette.");
}
placementSurface.ReliefPlacement = ReliefPlacement.Background;
Check(placementSurface.GetVisualChildren().Single() == placementHost, "Background mode must remove the overlay.");
Console.WriteLine("PASS: composed foreground pixels, inversion, transparency, clipping, layer order, input flags, resize and placement switching.");

using var edgePass = new ReliefDrawOperation(new Rect(size), null, new CornerRadius(20), 2, 16, 2, 0);
using var opacityBitmap = new SKBitmap(200, 120);
using (var canvas = new SKCanvas(opacityBitmap))
{
    canvas.Clear(SKColors.Transparent);
    edgePass.Draw(canvas);
    byte fullAlpha = opacityBitmap.GetPixel(100, 118).Alpha;
    canvas.Clear(SKColors.Transparent);
    edgePass.Draw(canvas, 0.5f);
    Check(fullAlpha > 0 && Math.Abs(2 * opacityBitmap.GetPixel(100, 118).Alpha - fullAlpha) <= 2,
        "Foreground lighting must respect inherited opacity.");
    Check(opacityBitmap.GetPixel(100, 60).Alpha == 0 && opacityBitmap.GetPixel(0, 0).Alpha == 0,
        "An isolated edge pass must be transparent in the center and outside the shape.");
}

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Presentique.Avalonia.Demo.ViewModels;
using Presentique.Avalonia.Demo.Views;
using Bar = Presentique.Controls.ScrollBar;
using Surface = Presentique.Avalonia.Controls.ReliefSurface;

AppBuilder.Configure<Presentique.Avalonia.Demo.App>().UseSkia().UseHarfBuzz()
    .UseHeadless(new() { UseHeadlessDrawing = false }).SetupWithoutStarting();
var bar = new Bar { Orientation = Orientation.Horizontal, Minimum = 10, Maximum = 110,
    ViewportSize = 25, SmallChange = 2, LargeChange = 15, Value = 50 };
var window = new Window { Width = 400, Height = 400, Content = bar };
window.Show();

static void Pump(int milliseconds = 40)
{
    using var timeout = new CancellationTokenSource(milliseconds);
    Dispatcher.UIThread.MainLoop(timeout.Token);
}

static void Check(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
    Console.WriteLine("PASS " + message);
}

Point Center(Control control) => control.TranslatePoint(new Point(control.Bounds.Width / 2,
    control.Bounds.Height / 2), window)!.Value;

void Click(Control control, int hold = 0)
{
    var point = Center(control);
    window.MouseMove(point);
    window.MouseDown(point, MouseButton.Left);
    if (hold > 0) Pump(hold);
    window.MouseUp(point, MouseButton.Left);
    Pump();
}

Pump();
var track = bar.GetVisualDescendants().OfType<Track>().Single();
var thumb = track.Thumb!;
RepeatButton Button(string name) => bar.GetVisualDescendants().OfType<RepeatButton>().Single(b => b.Name == name);
var up = Button("PART_LineUpButton");
var down = Button("PART_LineDownButton");
var surface = thumb.GetVisualDescendants().OfType<Surface>().Single();
Check(surface.Background is ISolidColorBrush && surface.Depth > 0, "thumb uses raised themed surface");
var original = thumb.Bounds.Width;
bar.ViewportSize = 100;
Pump();
Check(thumb.Bounds.Width > original, "viewport resizes thumb");
bar.Maximum = 210;
Pump();
Check(thumb.Bounds.Width < track.Bounds.Width / 2, "range resizes thumb");
bar.Maximum = 110;
window.Width = 320;
Pump();
Check(track.Bounds.Width < 320, "control resizes with window");
window.Width = 400;
bar.ViewportSize = 0.1;
Pump();
Check(thumb.Bounds.Width >= 24, "thumb retains minimum hit target");
bar.ViewportSize = 25;
Pump();
Click(up);
Check(bar.Value == 48, "one small decrement");
Click(down, 900);
Check(bar.Value > 50, "holding step button repeats");
bar.Value = 50;
Pump();
Click(Button("PART_PageDownButton"));
Check(bar.Value == 65, "one large increment");
Click(Button("PART_PageUpButton"));
Check(bar.Value == 50, "one large decrement");
var start = Center(thumb);
window.MouseMove(start);
window.MouseDown(start, MouseButton.Left);
var end = start + new Vector(48, 0);
window.MouseMove(end);
Pump(300);
Check(bar.Value > 50 && surface.Depth == 1, "thumb drag updates value and pressed relief");
window.MouseUp(end, MouseButton.Left);
bar.Orientation = Orientation.Vertical;
Pump();
Check(Center(up).Y < Center(thumb).Y && Center(thumb).Y < Center(down).Y, "vertical part order");
bar.Value = bar.Minimum;
Pump();
var top = Center(thumb);
Click(up);
Check(bar.Value == bar.Minimum, "minimum clamps");
bar.Value = bar.Maximum;
Pump();
Click(down);
Check(bar.Value == bar.Maximum && Center(thumb).Y > top.Y, "maximum at bottom");
bar.IsEnabled = false;
Click(up);
Check(bar.Value == bar.Maximum && bar.Opacity < 1, "disabled bar ignores clicks");
bar.IsEnabled = true;
bar.Maximum = bar.Minimum;
Pump();
Click(down);
Check(bar.Value == bar.Minimum && track.Maximum == track.Minimum, "empty range ignores step input");
bar.Maximum = 110;
bar.Height = 18;
Pump();
Check(double.IsFinite(track.Bounds.Height) && bar.Value == bar.Minimum, "constrained layout keeps a finite track");
bar.Height = 200;
Pump();
Check(track.Bounds.Height > 100 && thumb.Bounds.Height > 0, "bar recovers after constrained layout");
var demo = new ScrollBarDemo { DataContext = new MainViewModel() };
window.Content = demo;
Pump(250);
var viewer = demo.GetVisualDescendants().OfType<ScrollViewer>().First(v => v.Name == "ExampleViewer");
var bars = viewer.GetVisualDescendants().OfType<Bar>().ToArray();
Check(bars.Length == 2 && bars.All(b => b.Maximum > 0 && b.ViewportSize > 0), "viewer supplies both ranges");
Check(bars.All(b => b.IsVisible && b.Bounds.Width > 0 && b.Bounds.Height > 0), "viewer arranges both bars");
var vertical = bars.Single(b => b.Orientation == Orientation.Vertical);
vertical.SetCurrentValue(Bar.ValueProperty, 18d);
Pump();
Check(viewer.Offset.Y == 18, "bar scrolls viewer");
viewer.Offset = new Vector(12, 8);
Pump();
Check(vertical.Value == 8 && bars.Single(b => b != vertical).Value == 12, "viewer scrolls both bars");
var hidden = demo.GetVisualDescendants().OfType<Bar>().Single(b => b.Height == 14);
Check(hidden.GetVisualDescendants().OfType<RepeatButton>().Where(b => b.Classes.Contains("line")).All(b => !b.IsVisible),
    "step buttons collapse");
var fill = vertical.GetVisualDescendants().OfType<Thumb>().Single().GetVisualDescendants().OfType<Surface>().Single();
Color PartColor() => ((ISolidColorBrush)fill.Background!).Color;
var initialColor = PartColor();
window.RequestedThemeVariant = window.ActualThemeVariant == ThemeVariant.Dark ? ThemeVariant.Light : ThemeVariant.Dark;
Pump(350);
Check(PartColor() != initialColor, "part color follows theme");
window.Close();

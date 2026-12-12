using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CommunityToolkit.Mvvm.Input;
using Presentique.Avalonia.Controls;
using Presentique.Avalonia.Demo.Views;
using Switch = Presentique.Controls.Switch;
using Window = Avalonia.Controls.Window;

AppBuilder.Configure<Presentique.Avalonia.Demo.App>().UseSkia().UseHarfBuzz()
    .UseHeadless(new() { UseHeadlessDrawing = false }).SetupWithoutStarting();

var demo = new SwitchDemo { Margin = new Thickness(16) };
var window = new Window { Width = 552, Height = 410, Content = demo, RequestedThemeVariant = ThemeVariant.Dark };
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

Pump(250);
var control = demo.FindControl<Switch>("Preview")!;
var state = demo.FindControl<CheckBox>("State")!;
T Part<T>(string name) where T : Control =>
    control.GetVisualDescendants().OfType<T>().Single(x => x.Name == name);
var rocker = Part<ReliefSurface>("Rocker");
var lamp = Part<Panel>("Lamp");
double Tilt() => rocker.RenderTransform!.Value.M13;
Check(Part<ReliefSurface>("Frame").Depth < 0 && rocker.Depth > 0 && Tilt() < 0 && lamp.Opacity == 0,
    "off position and relief");
Check(ControlAutomationPeer.CreatePeerForElement(control) is IToggleProvider, "toggle automation");
var clicks = 0;
control.Command = new RelayCommand(() => clicks++);
var point = control.TranslatePoint(new Point(42, 21), window)!.Value;
window.MouseMove(point);
Pump();
Check(rocker.LightStrength > 1, "hover lighting");
var off = Tilt();
window.MouseDown(point, MouseButton.Left);
Pump(450);
Check(Tilt() > off && Tilt() < 0, "press starts lowering the raised side");
window.MouseUp(point, MouseButton.Left);
Pump(260);
Check(clicks == 1 && state.IsChecked == true && Tilt() > 0 && lamp.Opacity == 1, "click, command and binding");
window.MouseMove(new Point(1, 1));
state.Focus();
control.Focus(NavigationMethod.Tab);
Pump();
Check(control.IsFocused && Part<Border>("FocusRing").IsVisible, "keyboard focus");
window.KeyPressQwerty(PhysicalKey.Space, RawInputModifiers.None);
window.KeyReleaseQwerty(PhysicalKey.Space, RawInputModifiers.None);
Pump(450);
Check(clicks == 2 && state.IsChecked == false && Math.Abs(Tilt() - off) < .000001, "Space toggles off");
control.IsEnabled = false;
window.MouseDown(point, MouseButton.Left);
window.MouseUp(point, MouseButton.Left);
Pump();
Check(clicks == 2 && control.IsChecked == false && control.Opacity < 1, "disabled ignores click");
control.IsEnabled = true;
control.AnimationDuration = TimeSpan.FromMilliseconds(300);
state.IsChecked = true;
Pump(110);
var mid = Tilt();
Check(mid > off && mid < -off, "binding starts transition");
state.IsChecked = false;
Check(Math.Abs(mid - Tilt()) < .0001, "reverse without jumping");
Pump(50);
state.IsChecked = true;
Pump(550);
Check(Tilt() > 0 && lamp.Opacity == 1 && Part<ReliefSurface>("Rocker") == rocker, "rapid toggles settle on same visual");
state.IsChecked = false;
Pump(70);
control.IsAnimationEnabled = false;
Check(Math.Abs(Tilt() - off) < .000001 && lamp.Opacity == 0, "animation opt-out");
control.IsAnimationEnabled = true;
control.AnimationDuration = TimeSpan.Zero;
state.IsChecked = true;
Check(Tilt() > 0 && lamp.Opacity == 1, "zero duration");
foreach (var theme in new[] { ThemeVariant.Dark, ThemeVariant.Light })
{
    window.RequestedThemeVariant = theme;
    Pump(350);
    using var frame = window.CaptureRenderedFrame()!;
    Check(frame != null && rocker.Background != null, $"render {theme}");
    if (args.Length > 0) frame!.Save(Path.Combine(args[0], $"switch-{theme.Key}.png"), Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
}
window.Close();

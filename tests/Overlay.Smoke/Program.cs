using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using P = Presentique.Avalonia.Controls;
using Presentique.Avalonia.Demo.Views;

AppBuilder.Configure<Presentique.Avalonia.Demo.App>().UseSkia().UseHarfBuzz()
    .UseHeadless(new() { UseHeadlessDrawing = false }).SetupWithoutStarting();

static void Pump(int ms = 50)
{
    using var timeout = new CancellationTokenSource(ms);
    Dispatcher.UIThread.MainLoop(timeout.Token);
}

static void Check(bool ok, string description)
{
    if (!ok) throw new InvalidOperationException(description);
    Console.WriteLine("PASS " + description);
}

var main = new Button { Content = "Client", HorizontalAlignment = global::Avalonia.Layout.HorizontalAlignment.Stretch,
    VerticalAlignment = global::Avalonia.Layout.VerticalAlignment.Stretch };
var inner = new Button { Content = "Panel" };
var host = new P.OverlayHost { Content = main };
var w = new Window { Width = 600, Height = 400, Content = host };
var state = new CheckBox { IsChecked = false };
host.DataContext = state;
var panel = new P.Overlay { Content = inner, IsModal = true, AnimationDuration = TimeSpan.Zero,
    Width = 180, Height = 90, CloseOnOutsideClick = true };
panel.Bind(P.Overlay.IsOpenProperty, new Binding("IsChecked"));
host.Overlays.Add(panel);
w.Show();
Pump(120);
main.Focus();
state.IsChecked = true;
Pump();
Check(panel.IsOpen && panel.Bounds.Width == 180, "inherited data context and size");
Check(!main.IsEffectivelyEnabled && !main.Focus() && inner.IsFocused, $"modal focus main={main.IsEffectivelyEnabled} inner={inner.IsFocused} current={w.FocusManager?.GetFocusedElement()}");
void KeyStroke(PhysicalKey key, RawInputModifiers mods = RawInputModifiers.None)
{
    w.KeyPressQwerty(key, mods);
    w.KeyReleaseQwerty(key, mods);
    Pump();
}
KeyStroke(PhysicalKey.Tab);
Check(!main.IsFocused, "tab");
KeyStroke(PhysicalKey.Tab, RawInputModifiers.Shift);
Check(!main.IsFocused, "shift-tab");
inner.Focus();
var upperButton = new Button { Content = "Second" };
var upper = new P.Overlay { Content = upperButton, IsModal = true, Animation = P.OverlayAnimation.None };
host.Overlays.Add(upper);
upper.Open();
Pump();
Check(upperButton.IsFocused && !inner.IsEffectivelyEnabled, "stack focus");
KeyStroke(PhysicalKey.Escape);
Check(!upper.IsOpen && panel.IsOpen && inner.IsFocused, "single escape and focus restore");
int clicks = 0;
main.Click += (_, _) => clicks++;
void ClickOutside()
{
    w.MouseDown(new Point(18, 18), MouseButton.Left);
    w.MouseUp(new Point(18, 18), MouseButton.Left);
    Pump();
}
ClickOutside();
Check(!panel.IsOpen && state.IsChecked == false && main.IsFocused && clicks == 0, "modal outside click and two-way close");
panel.IsModal = false;
panel.Open();
Pump();
ClickOutside();
Check(clicks == 1 && !panel.IsOpen, "non-modal click passes through");
state.IsChecked = true;
Pump();
Check(panel.IsOpen, "binding survives imperative changes");
panel.Width = panel.Height = double.NaN;
foreach (var placement in Enum.GetValues<P.OverlayPlacement>())
{
    panel.Placement = placement;
    Pump();
    var origin = panel.TranslatePoint(default, host)!.Value;
    var rect = new Rect(origin, panel.Bounds.Size);
    bool Match(double actual, double expected) => Math.Abs(actual - expected) < 1;
    var name = placement.ToString();
    Check((name.Contains("Left") ? Match(rect.Left, 0) : name.Contains("Right") ? Match(rect.Right, 600) : Match(rect.Center.X, 300)) &&
          (name.Contains("Top") ? Match(rect.Top, 0) : name.Contains("Bottom") ? Match(rect.Bottom, 400) : Match(rect.Center.Y, 200)) &&
          (placement is not (P.OverlayPlacement.Left or P.OverlayPlacement.Right or P.OverlayPlacement.Stretch) || Match(rect.Height, 400)) &&
          (placement is not (P.OverlayPlacement.Top or P.OverlayPlacement.Bottom or P.OverlayPlacement.Stretch) || Match(rect.Width, 600)),
          name + " " + rect);
}
w.Width = 740;
w.RequestedThemeVariant = ThemeVariant.Dark;
Pump();
Check(panel.Bounds.Width == host.Bounds.Width && panel.ActualThemeVariant == ThemeVariant.Dark, "resize and theme");
panel.Close();
panel.IsModal = true;
int opened = 0, closed = 0;
panel.Opened += (_, _) => opened++;
panel.Closed += (_, _) => closed++;
panel.AnimationDuration = TimeSpan.FromMilliseconds(100);
foreach (var animation in Enum.GetValues<P.OverlayAnimation>())
{
    panel.Animation = animation;
    opened = closed = 0;
    panel.Open();
    panel.Open();
    Pump(180);
    panel.Close();
    if (animation != P.OverlayAnimation.None) Check(!main.IsEffectivelyEnabled, "blocked while closing");
    Pump(180);
    Check(opened == 1 && closed == 1 && main.IsEffectivelyEnabled, animation.ToString());
}
panel.AnimationDuration = TimeSpan.FromMilliseconds(300);
opened = closed = 0;
panel.Open();
Pump(100);
panel.Close();
Pump(30);
panel.Open();
Pump(400);
Check(opened == 1 && closed == 0, "reversed transitions");
host.Overlays.Remove(panel);
Check(main.IsEffectivelyEnabled, "remove open panel");
var peer = new P.OverlayHost { Content = new Button { Content = "Other client" } };
var nested = new P.OverlayHost { Width = 260, Height = 140, Content = new Button() };
var nestedButton = new Button { Content = "Nested" };
var nestedPanel = new P.Overlay { Content = nestedButton, IsModal = true, Animation = P.OverlayAnimation.None };
nested.Overlays.Add(nestedPanel);
upper.Content = nested;
w.Content = null;
var split = new Grid { ColumnDefinitions = new("*,*"), Children = { host, peer } };
Grid.SetColumn(peer, 1);
w.Content = split;
Pump();
upper.Open();
nestedPanel.Open();
Pump();
Check(((Button)peer.Content!).IsEffectivelyEnabled && !main.IsEffectivelyEnabled, "independent hosts");
nestedButton.Focus();
nestedPanel.CloseOnEscape = false;
KeyStroke(PhysicalKey.Escape);
Check(nestedPanel.IsOpen && upper.IsOpen, "escape opt-out shields outer host");
nestedPanel.CloseOnEscape = true;
KeyStroke(PhysicalKey.Escape);
Check(!nestedPanel.IsOpen && upper.IsOpen, "escape routed to inner host");
var high = new P.Overlay { IsModal = true, Content = new Button(), Animation = P.OverlayAnimation.None, IsOpen = true };
host.Overlays.Add(high);
upper.ZIndex = 5;
Pump();
Check(!high.IsEffectivelyEnabled && upper.IsEffectivelyEnabled, "live z-order change");
upper.Close();
high.Close();
Check(main.IsEffectivelyEnabled, "client restored");
host.Overlays.Clear();
var measure = new P.OverlayHost { Content = new Border { Width = 30, Height = 20 } };
measure.Overlays.Add(new P.Overlay { Width = 700, Height = 500, IsOpen = true });
w.Content = measure;
Pump();
measure.Measure(Size.Infinity);
Check(measure.DesiredSize == new Size(30, 20), "overlay excluded from desired size");
w.Close();

var first = new P.Window { Width = 500, Height = 400, IsWindowAnimationEnabled = false };
var second = new P.Window { Width = 500, Height = 400, IsWindowAnimationEnabled = false };
first.Overlays.Add(panel);
first.Show();
second.Show();
Pump();
Check(first.GetVisualDescendants().OfType<P.OverlayHost>().Single().Overlays == first.Overlays &&
      second.Overlays.Count == 0 && panel.IsAttachedToVisualTree(), "independent windows");
var template = first.Template;
first.Template = null;
first.ApplyTemplate();
first.Template = template;
first.ApplyTemplate();
Pump();
Check(panel.IsAttachedToVisualTree(), "retemplate");
first.Close();
second.Close();
Check(!panel.IsAttachedToVisualTree(), "window cleanup");

var gallery = new MainWindow { IsWindowAnimationEnabled = false };
gallery.Show();
Pump(350);
void Snapshot(string name)
{
    if (Environment.GetEnvironmentVariable("GALLERY_SCREENSHOTS") == "1")
    {
        using var bitmap = gallery.CaptureRenderedFrame()!;
        bitmap.Save(Path.Combine(AppContext.BaseDirectory, name + ".png"), global::Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
    }
}
Snapshot("overview");
var menu = gallery.FindControl<StackPanel>("Menu")!;
var fields = gallery.FindControl<StackPanel>("Fields")!;
foreach (var button in menu.Children.OfType<P.NavigationButton>().ToArray())
{
    button.RaiseEvent(new global::Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
    Pump(150);
    if (Equals(button.Content, "Overlay"))
    {
        var local = gallery.FindControl<Grid>("Stage")!.Children.OfType<P.OverlayHost>().Single();
        var inspected = local.Overlays.Single();
        var toggle = fields.GetVisualDescendants().OfType<Presentique.Controls.Switch>().First();
        toggle.IsChecked = true;
        Check(inspected.IsOpen, "inspector opens preview");
        inspected.Close();
        Check(toggle.IsChecked == false, "inspector reflects close");
        inspected.Open();
        var placement = fields.GetVisualDescendants().OfType<P.ComboBox>().First();
        placement.SelectedIndex = (int)P.OverlayPlacement.Right;
        Check(inspected.Placement == P.OverlayPlacement.Right, "placement editor");
        var opacity = fields.GetVisualDescendants().OfType<Slider>().First();
        opacity.Value = .5;
        Check(inspected.Backdrop?.Opacity == .5, "backdrop editor");
        gallery.RequestedThemeVariant = ThemeVariant.Dark;
        Pump(500);
        Snapshot("overlay");
        Check(fields.IsEffectivelyEnabled && gallery.FindControl<TextBlock>("Heading")!.Foreground is global::Avalonia.Media.ISolidColorBrush { Color.R: > 150 },
            "dark labels and inspector outside local modal");
    }
    if (Equals(button.Content, "Code behind"))
    {
        var local = gallery.FindControl<Grid>("Stage")!.Children.OfType<P.OverlayHost>().Single();
        local.GetVisualDescendants().OfType<P.Button>().First().RaiseEvent(new global::Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        Pump(250);
        Check(local.Overlays.Single().IsOpen, "code example adds and opens");
        local.Overlays.Single().Close();
        Pump(300);
        Check(local.Overlays.Count == 0, "code example removes on Closed");
    }
    if (Equals(button.Content, "Window overlays"))
    {
        gallery.Overlays.Single().Open();
        Pump(300);
        Check(!fields.IsEffectivelyEnabled && gallery.GetVisualDescendants().OfType<P.Button>()
            .Any(b => b.Name == "PART_MaximizeButton" && b.IsEffectivelyEnabled), "window blocks client only");
        gallery.Overlays.Single().Close();
        Pump(300);
    }
    if (Equals(button.Content, "ComboBox"))
    {
        var captions = fields.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text).ToArray();
        Check(new[] { "ItemsSource", "ItemTemplate", "SelectedItem", "SelectedIndex" }.All(captions.Contains), "combo inspector coverage");
    }
    Check(fields.Children.Count > 1, $"gallery {button.Content} ({fields.Children.Count})");
}
gallery.Close();

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Presenters;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Combo = Presentique.Avalonia.Controls.ComboBox;
using Surface = Presentique.Avalonia.Controls.ReliefSurface;

AppBuilder.Configure<Presentique.Avalonia.Demo.App>().UseSkia().UseHarfBuzz()
    .UseHeadless(new() { UseHeadlessDrawing = false }).SetupWithoutStarting();
var box = new Combo { Width = 260, MaxDropDownHeight = 180,
    ItemsSource = Enumerable.Range(0, 500).Select(i => $"Slide {i}").ToArray() };
var source = new Combo { ItemsSource = box.ItemsSource, SelectedIndex = 0 };
box.Bind(Combo.SelectedItemProperty, new Binding(nameof(Combo.SelectedItem)) { Source = source, Mode = BindingMode.TwoWay });
var window = new Window { Width = 400, Height = 400,
    Content = new StackPanel { Children = { box, new Button { Content = "Next" } } } };
window.Show();

void Pump(int milliseconds)
{
    using var timeout = new CancellationTokenSource(milliseconds);
    Dispatcher.UIThread.MainLoop(timeout.Token);
}

void Key(PhysicalKey key, RawInputModifiers modifiers = RawInputModifiers.None)
{
    window.KeyPressQwerty(key, modifiers);
    window.KeyReleaseQwerty(key, modifiers);
    Pump(20);
}

static void Check(bool ok, string message)
{
    if (!ok) throw new InvalidOperationException(message);
    Console.WriteLine("PASS " + message);
}

Pump(250);
var title = box.GetVisualDescendants().OfType<TextBlock>().Single(x => x.Name == "TitleLabel");
Check(!title.IsVisible, "empty title collapsed");
box.Title = "Format";
Pump(20);
Check(title.IsVisible, "title appears");
box.Focus();
Key(PhysicalKey.ArrowDown, RawInputModifiers.Alt);
Pump(300);
Check(box.IsDropDownOpen, "keyboard opens popup");
var popup = box.GetVisualDescendants().OfType<Popup>().Single();
Check(popup.Child!.Bounds.Width >= box.Bounds.Width && popup.Child.Bounds.Height <= box.MaxDropDownHeight,
    "popup width and height constraints");
Check(box.GetRealizedContainers().Count() < box.ItemCount, "long list virtualized");
var first = (ComboBoxItem)box.ContainerFromIndex(0)!;
var second = (ComboBoxItem)box.ContainerFromIndex(1)!;
static LinearGradientBrush Brush(ComboBoxItem item) =>
    (LinearGradientBrush)item.GetVisualDescendants().OfType<Surface>().Single().Background!;
var a = Brush(first);
var b = Brush(second);
Color End(LinearGradientBrush brush) => brush.GradientStops[2].Color;
Color Start(LinearGradientBrush brush) => brush.GradientStops[0].Color;
Check(!ReferenceEquals(a, b) && Start(a).A == 255 && End(a) != Start(a) && End(b) == Start(b),
    "selected and normal fills are independent");
var accent = End(a);
bool intermediateA = false, intermediateB = false;
a.GradientStops[2].PropertyChanged += (_, _) => intermediateA |= End(a) != accent && End(a) != Start(a);
b.GradientStops[2].PropertyChanged += (_, _) => intermediateB |= End(b) != accent && End(b) != Start(b);
box.SelectedIndex = 1;
Pump(300);
Check(intermediateA && intermediateB, "selection and deselection interpolate");
Check(End(a) == Start(a) && End(b) != Start(b), "gradients settle");
window.Resources["SystemAccentColor"] = Colors.OrangeRed;
Pump(300);
Check(End(b) == Colors.OrangeRed && End(a) == Start(a), "live accent affects selected row");
var oldBase = Start(a);
window.RequestedThemeVariant = window.ActualThemeVariant == ThemeVariant.Dark ? ThemeVariant.Light : ThemeVariant.Dark;
Pump(350);
Check(Start(a) != oldBase && Start(a) == Start(b) && End(b) == Colors.OrangeRed, "live theme updates both rows");
Check(second.IsFocused, "selected container has focus");
Key(PhysicalKey.ArrowDown);
Key(PhysicalKey.Enter);
Check(box.SelectedIndex == 2 && !box.IsDropDownOpen, "keyboard commits selection and closes popup");
var anchor = box.GetVisualDescendants().OfType<Surface>().Single(x => x.Name == "Inner");
var click = anchor.TranslatePoint(new Point(anchor.Bounds.Width - 15, anchor.Bounds.Height / 2), window)!.Value;
window.MouseDown(click, MouseButton.Left);
window.MouseUp(click, MouseButton.Left);
Pump(220);
Check(box.IsDropDownOpen, "chevron opens popup");
Key(PhysicalKey.Escape);
Check(!box.IsDropDownOpen, "Escape dismisses popup");
var body = anchor.TranslatePoint(new Point(18, anchor.Bounds.Height / 2), window)!.Value;
window.MouseDown(body, MouseButton.Left);
window.MouseUp(body, MouseButton.Left);
Pump(240);
Check(box.IsDropDownOpen, "field opens popup");
var item = (ComboBoxItem)box.ContainerFromIndex(1)!;
var popupWindow = TopLevel.GetTopLevel(item)!;
var row = item.TranslatePoint(new Point(14, item.Bounds.Height / 2), popupWindow)!.Value;
popupWindow.MouseDown(row, MouseButton.Left);
Pump(250);
Check(item.GetVisualDescendants().OfType<Surface>().Single().Depth == -3, "pressed row is inset");
popupWindow.MouseUp(row, MouseButton.Left);
Pump(180);
Check(box.SelectedIndex == 1 && !box.IsDropDownOpen, "pointer selects row and dismisses popup");
Check(source.SelectedIndex == 1, "selection reaches the two-way binding source");
var presenter = box.GetVisualDescendants().OfType<ContentPresenter>().Single(x => x.Name == "SelectionPresenter");
bool faded = false;
presenter.PropertyChanged += (_, e) =>
{
    if (e.Property == Visual.OpacityProperty && presenter.Opacity is > 0 and < 1)
        faded = true;
};
for (int i = 3; i <= 8; i++)
{
    source.SelectedIndex = i;
    box.IsDropDownOpen = true;
    box.IsDropDownOpen = false;
}
Pump(300);
Check(faded && presenter.Opacity == 1 && Equals(presenter.Content, source.SelectedItem) && !box.IsDropDownOpen,
    "rapid bound selections and popup toggles settle on the last item");
// Constrain placement to the window and leave room only above the field.
popup.ShouldUseOverlayLayer = true;
box.IsDropDownOpen = true;
Pump(250);
Check(popup.Child!.RenderTransformOrigin.Point.Y == 0, "downward popup animates from its top edge");
box.IsDropDownOpen = false;
box.Margin = new Thickness(0, 320, 0, 0);
Pump(50);
box.IsDropDownOpen = true;
Pump(250);
Check(popup.Child!.PointToScreen(default).Y < anchor.PointToScreen(default).Y &&
      popup.Child.RenderTransformOrigin.Point.Y == 1, "flipped popup animates from its bottom edge");
box.IsDropDownOpen = false;
box.IsEnabled = false;
Pump(300);
Check(anchor.Depth == -1, "disabled inset depth");
window.Close();

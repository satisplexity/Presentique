using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using P = Presentique.Avalonia.Controls;
using Switch = Presentique.Controls.Switch;
using ScrollBar = Presentique.Controls.ScrollBar;

namespace Presentique.Avalonia.Demo.Views;

public partial class MainWindow : P.Window
{
    private record Page(string Group, string Name, string Description);
    private static readonly Page[] Pages =
    [
        new("Gallery", "Overview", "Explore the controls, edit their properties and follow events as they happen."),
        new("Foundations", "ReliefSurface", "Raise or recess a surface. Compare the light on nested edges."),
        new("Buttons", "Button", "Hover, hold and release. Clear Content to try a square icon button."),
        new("Buttons", "NavigationButton", "Select an item in the group and move its accent indicator."),
        new("Inputs", "TextBox", "Type, clear or paste text. Try multiple lines with AcceptsReturn."),
        new("Inputs", "AnimatedTextPresenter", "Edit the text and ink of the presenter inside a live TextBox."),
        new("Inputs", "HorizontalRoller", "Drag the wheel and release. Adjust sensitivity, inertia and snapping."),
        new("Selection", "ComboBox", "Open the list to compare hover, selection and the accent gradient."),
        new("Selection", "Switch", "Toggle by clicking or pressing Space. Adjust the rocker animation."),
        new("Navigation", "ScrollBar", "Drag the thumb or use the step buttons. ViewportSize changes the thumb length."),
        new("Overlays", "OverlayHost", "Two independent hosts. Open either panel and try the other client."),
        new("Overlays", "Overlay", "Edit a local overlay while it is open. The inspector stays outside its host."),
        new("Overlays", "Multiple overlays", "Stack a modal panel and a non-modal panel. Change ZIndex or press Escape inside the preview."),
        new("Overlays", "TwoWay binding", "The switch and IsOpen share one view model. Escape and outside clicks update both."),
        new("Overlays", "Code behind", "Each click creates and adds an overlay. Closed removes it from the collection."),
        new("Overlays", "Window overlays", "Open a panel across the window client. The caption buttons stay available."),
        new("Window", "Window", "Open a separate preview window to test its chrome, layout and animation.")
    ];

    private Page current = Pages[0];
    private P.Window? sample;
    private readonly Queue<string> events = new();
    private readonly List<Action> cleanup = [];

    public MainWindow()
    {
        InitializeComponent();
        ThemeChoice.ItemsSource = new[] { "System", "Light", "Dark" };
        ThemeChoice.SelectedIndex = 0;
        ThemeChoice.SelectionChanged += (_, _) => Application.Current!.RequestedThemeVariant =
            ThemeChoice.SelectedIndex switch { 1 => ThemeVariant.Light, 2 => ThemeVariant.Dark, _ => ThemeVariant.Default };
        AccentChoice.ItemsSource = new[] { "System", "Teal", "Coral", "Orchid", "RoyalBlue", "Gold" };
        AccentChoice.SelectedIndex = 0;
        AccentChoice.SelectionChanged += (_, _) =>
        {
            var resources = Application.Current!.Resources;
            if (AccentChoice.SelectedIndex == 0) resources.Remove("SystemAccentColor");
            else if (AccentChoice.SelectedItem is string color) resources["SystemAccentColor"] = Color.Parse(color);
        };
        Search.TextChanged += (_, _) => BuildMenu();
        BuildMenu();
        SelectPage(current);
        Closed += (_, _) => DisposePage();
    }

    private void BuildMenu()
    {
        Menu.Children.Clear();
        foreach (var group in Pages.Where(p => p.Name.Contains(Search.Text ?? "", StringComparison.OrdinalIgnoreCase))
                     .GroupBy(p => p.Group))
        {
            Menu.Children.Add(Label(group.Key, 13));
            foreach (var page in group)
            {
                var button = new P.NavigationButton { Content = page.Name, IsChecked = current == page,
                    SelectionGlowPosition = P.SelectionGlowPosition.Left, Classes = { "menu" } };
                button.Click += (_, _) => SelectPage(page);
                Menu.Children.Add(button);
            }
        }
        if (Menu.Children.Count == 0) Menu.Children.Add(Label("No matches"));
    }

    private static TextBlock Label(string text, double size = 14) => new()
    {
        Text = text, FontSize = size, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(3, 5)
    };

    private static P.Button ActionButton(string text, Action action)
    {
        var button = new P.Button { Content = text, Padding = new Thickness(14, 10) };
        button.Click += (_, _) => action();
        return button;
    }

    private static StackPanel Column(params Control[] items)
    {
        var column = new StackPanel { Spacing = 10, VerticalAlignment = VerticalAlignment.Center };
        foreach (var item in items) column.Children.Add(item);
        return column;
    }

    private static WrapPanel Actions(params Control[] controls)
    {
        var row = new WrapPanel();
        foreach (var control in controls)
        {
            control.Margin = new Thickness(5);
            row.Children.Add(control);
        }
        return row;
    }

    private void Record(string message)
    {
        events.Enqueue($"{DateTime.Now:HH:mm:ss}    {message}");
        while (events.Count > 7) events.Dequeue();
        Log.Text = string.Join(Environment.NewLine, events.Reverse());
    }

    private void ClearLog(object? sender, RoutedEventArgs e)
    {
        events.Clear();
        Log.Text = "Interact with the preview to see events.";
    }

    private void ClosePanel(object? sender, RoutedEventArgs e) => WindowPanel.Close();
    private void ResetPage(object? sender, RoutedEventArgs e) => SelectPage(current);

    private void DisposePage()
    {
        foreach (var release in cleanup) release();
        cleanup.Clear();
        sample?.Close();
        sample = null;
        Stage.Children.Clear();
        Examples.Children.Clear();
        Fields.Children.Clear();
    }

    private void SelectPage(Page page)
    {
        DisposePage();
        current = page;
        foreach (var button in Menu.Children.OfType<P.NavigationButton>())
            button.IsChecked = Equals(button.Content, page.Name);
        Heading.Text = page.Name;
        Summary.Text = page.Description;
        StateTitle.Text = page.Group == "Overlays" ? "Scenarios" : "Visual states";
        InspectorScroll.Offset = PageScroll.Offset = default;
        ClearLog(null, new());
        Control target;
        Control? preview = null;
        var examples = Examples.Children;
        switch (page.Name)
        {
            case "Overview":
                var roller = new P.HorizontalRoller { Title = "Slide duration", Value = 45, Step = 5 };
                target = roller;
                preview = Column(Label("Presentation settings", 20),
                    new P.TextBox { Title = "Title", Text = "Quarterly review" }, roller,
                    Actions(new Switch { IsChecked = true }, ActionButton("Preview overlay", () => ShowPanel(P.OverlayPlacement.Center))));
                StateTitle.Text = "Explore the gallery";
                examples.Add(Actions(Pages.Skip(1).Select(p => ActionButton(p.Name, () => SelectPage(p))).ToArray()));
                break;
            case "ReliefSurface":
                target = Surface(4, Surface(-3, Label("Nested surface", 18)));
                examples.Add(Actions(Surface(-5, Label("Inset")), Surface(0, Label("Flat")), Surface(5, Label("Raised"))));
                break;
            case "Button":
                target = new P.Button { Content = "Present", Icon = StreamGeometry.Parse("M2,1 L15,8 2,15 Z") };
                examples.Add(Actions(new P.Button { Content = "Ready" }, new P.Button { Content = "Disabled", IsEnabled = false },
                    new P.Button { Icon = StreamGeometry.Parse("M2,1 L15,8 2,15 Z"), Height = 48 }));
                break;
            case "NavigationButton":
                target = new P.NavigationButton { Content = "Slides", IsChecked = true };
                preview = Column(target, new P.NavigationButton { Content = "Notes" }, new P.NavigationButton { Content = "Outline" });
                examples.Add(Actions(Enum.GetValues<P.SelectionGlowPosition>().Select(side =>
                    Surface(0, new P.NavigationButton { Content = side.ToString(), SelectionGlowPosition = side, IsChecked = true })).ToArray()));
                break;
            case "TextBox":
            case "AnimatedTextPresenter":
                target = new P.TextBox { Title = "Slide title", Text = "Presentique", PlaceholderText = "Enter a title", Width = 280,
                    TextAnimation = P.TextAnimationType.FadeRise };
                examples.Add(new P.TextBox { Text = "Read only", IsReadOnly = true });
                examples.Add(new P.TextBox { Text = "Disabled", IsEnabled = false });
                examples.Add(new P.TextBox { AcceptsReturn = true, Height = 100, TextWrapping = TextWrapping.Wrap, PlaceholderText = "Multiple lines" });
                break;
            case "HorizontalRoller":
                target = new P.HorizontalRoller { Title = "Duration", Minimum = 0, Maximum = 120, Value = 30, Step = 5, Width = 280 };
                examples.Add(new HorizontalRollerDemo());
                break;
            case "ComboBox":
                target = new P.ComboBox { Title = "Export format", ItemsSource = new[] { "PDF", "PNG", "SVG" }, SelectedIndex = 1, Width = 260 };
                examples.Add(new P.ComboBox { PlaceholderText = "Choose a format", ItemsSource = new[] { "PDF", "PNG" } });
                examples.Add(new P.ComboBox { IsEnabled = false, ItemsSource = new[] { "PDF" }, SelectedIndex = 0 });
                break;
            case "Switch":
                target = new Switch();
                examples.Add(Actions(new Switch(), new Switch { IsChecked = true }, new Switch { IsEnabled = false }));
                break;
            case "ScrollBar":
                target = new ScrollBar { Orientation = Orientation.Horizontal, Maximum = 100, Value = 30, ViewportSize = 25 };
                preview = new Grid { Width = 280, Height = 210, Children = { target } };
                examples.Add(new ScrollBarDemo());
                break;
            case "Window":
                sample = new P.Window { Width = 520, Height = 360, Title = "Window preview", Content = Surface(3, Label("Client area")) };
                target = sample;
                sample.Opened += (_, _) => Record("Opened");
                sample.Closed += (_, _) => Record("Closed");
                preview = ActionButton("Open preview window", () =>
                {
                    if (sample == null)
                    {
                        SelectPage(page);
                        sample!.Show(this);
                        return;
                    }
                    if (sample.IsVisible) sample.Activate();
                    else sample.Show(this);
                });
                sample.Closed += (_, _) => { if (sample == target) sample = null; };
                examples.Add(ActionButton("New window", () => { SelectPage(page); sample!.Show(this); }));
                examples.Add(ActionButton("Maximize / restore", () =>
                {
                    if (sample is { IsVisible: true }) sample.WindowState = sample.WindowState == WindowState.Normal ? WindowState.Maximized : WindowState.Normal;
                }));
                break;
            default:
                (target, preview) = OverlayExample(page.Name);
                break;
        }

        var view = preview ?? target;
        if (page.Group != "Overlays")
        {
            view.HorizontalAlignment = HorizontalAlignment.Center;
            view.VerticalAlignment = VerticalAlignment.Center;
            if (preview != null) view.MaxWidth = 340;
        }
        Stage.Children.Add(view);
        void Inspect()
        {
            if (!Stage.Children.Contains(view)) return;
            if (page.Name == "AnimatedTextPresenter")
            {
                if (view.GetVisualDescendants().OfType<P.AnimatedTextPresenter>().FirstOrDefault() is not { } presenter)
                    return;
                target = presenter;
            }
            var inspector = new PropertyInspector(target, Fields, Record, target == WindowPanel);
            cleanup.Add(inspector.Dispose);
            Watch(target);
        }
        Dispatcher.UIThread.Post(Inspect, DispatcherPriority.Loaded);
    }

    private static P.ReliefSurface Surface(double depth, Control child)
    {
        var surface = new P.ReliefSurface { Depth = depth, CornerRadius = new CornerRadius(18), Padding = new Thickness(20), Child = child };
        surface.Bind(P.ReliefSurface.BackgroundProperty, surface.GetResourceObservable("SystemControlBackgroundChromeMediumLowBrush"));
        return surface;
    }

    private void Watch(Control control)
    {
        void Changed(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property.Name is "IsChecked" or "IsFocused" or "IsPressed" or "Value" or "SelectedIndex" or "Text" or "IsDropDownOpen" or "WindowState" or "IsPointerOver")
                Record($"{e.Property.Name} = {e.NewValue}");
        }
        void Click(object? sender, RoutedEventArgs e) => Record("Click");
        control.PropertyChanged += Changed;
        control.AddHandler(Button.ClickEvent, Click);
        cleanup.Add(() => { control.PropertyChanged -= Changed; control.RemoveHandler(Button.ClickEvent, Click); });
    }
}

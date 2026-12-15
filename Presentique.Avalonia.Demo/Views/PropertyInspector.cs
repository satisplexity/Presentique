using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Input;
using Avalonia;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Media;
using CommunityToolkit.Mvvm.Input;
using P = Presentique.Avalonia.Controls;
using Switch = Presentique.Controls.Switch;

namespace Presentique.Avalonia.Demo.Views;

// Explicit allowlist. The registry supplies the actual owner, type and effective value.
internal sealed class PropertyInspector : IDisposable
{
    private static readonly (string Group, string Names)[] Groups =
    [
        ("Control", "IsOpen IsModal Placement Backdrop CloseOnEscape CloseOnOutsideClick ZIndex IsChecked SelectionGlowPosition Icon IconPosition UseSquareShape ContentSpacing Value Minimum Maximum Step Sensitivity ValueStringFormat IsInertiaEnabled Orientation ViewportSize SmallChange LargeChange SelectedIndex SelectedItem ItemsSource ItemTemplate IsDropDownOpen MaxDropDownHeight IsTextSearchEnabled ReliefPlacement ClipContent CanResize CanMinimize CanMaximize Topmost ShowInTaskbar WindowStartupLocation"),
        ("Content", "Content Title Text PlaceholderText TextWrapping TextAlignment AcceptsReturn AcceptsTab MaxLength MinLines MaxLines IsReadOnly UseFloatingPlaceholder PasswordChar RevealPassword FontFamily FontSize FontWeight FontStyle LetterSpacing"),
        ("Animation", "Animation AnimationDuration IsAnimationEnabled TextAnimation TextAnimationDuration TextAnimationEasing AnimateCaret CaretAnimationDuration AnimateWatermark WatermarkAnimationDuration IsWindowAnimationEnabled WindowAnimationDelay WindowAnimationDuration"),
        ("Appearance", "Depth CornerSmoothing LightStrength LightAngle GlowColor GlowOpacity GlowPosition Background Foreground Ink BorderBrush BorderThickness CornerRadius Opacity CheckedBackground UncheckedBackground IndicatorBrush IndicatorActiveBrush PlaceholderForeground SelectionBrush SelectionForegroundBrush CaretBrush"),
        ("Layout", "Width Height MinWidth MinHeight MaxWidth MaxHeight Margin Padding HorizontalAlignment VerticalAlignment HorizontalContentAlignment VerticalContentAlignment ClipToBounds"),
        ("Interaction", "IsEnabled Focusable IsTabStop ClickMode Command CommandParameter IsThreeState IsDefault IsCancel IsUndoEnabled UndoLimit ClearSelectionOnLostFocus IsInactiveSelectionHighlightEnabled CaretIndex SelectionStart SelectionEnd")
    ];

    private readonly Control target;
    private readonly Action<string> log;
    private readonly Dictionary<string, Action> refresh = [];
    private readonly List<Action> reset = [];
    private bool updating;
    private readonly bool persistent;

    public PropertyInspector(Control target, StackPanel fields, Action<string> log, bool persistent)
    {
        this.persistent = persistent;
        this.target = target;
        this.log = log;
        foreach (var (group, names) in Groups)
        {
            bool first = true;
            foreach (var name in names.Split(' '))
            {
                if (target is P.Window && name is not ("Title" or "Width" or "Height" or "MinWidth" or "MinHeight" or "MaxWidth" or "MaxHeight" or "CanResize" or "CanMaximize" or "CanMinimize" or "Topmost" or "ShowInTaskbar" or "WindowStartupLocation" or "IsWindowAnimationEnabled" or "WindowAnimationDuration" or "WindowAnimationDelay" or "Depth" or "LightAngle" or "LightStrength" or "CornerRadius" or "CornerSmoothing" or "FontSize" or "FontFamily")) continue;
                if (name == "Content" && target is ContentControl { Content: not string } &&
                    target is not P.Overlay { Content: StackPanel }) continue;
                if (target is P.AnimatedTextPresenter && name is "Text" or "SelectionStart" or "SelectionEnd" or "CaretIndex") continue;
                if (persistent && name is "IsEnabled" or "CloseOnEscape") continue;
                if (name == "IsThreeState" && target is Switch) continue;
                var property = AvaloniaPropertyRegistry.Instance.FindRegistered(target, name);
                if (property == null || property.IsReadOnly || target.GetType().GetProperty(name)?.CanWrite != true) continue;
                var row = Row(property);
                if (row == null) continue;
                if (first)
                {
                    fields.Children.Add(new TextBlock { Text = group, FontSize = 17, FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 12, 0, 0) });
                    first = false;
                }
                fields.Children.Add(row);
            }
        }
        target.PropertyChanged += Changed;
    }

    private void Changed(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (updating) return;
        updating = true;
        try
        {
            refresh.GetValueOrDefault(e.Property.Name)?.Invoke();
            if (e.Property.Name == "ItemsSource") refresh.GetValueOrDefault("SelectedItem")?.Invoke();
        }
        finally { updating = false; }
    }

    public void Dispose()
    {
        target.PropertyChanged -= Changed;
        if (persistent)
            foreach (var restore in reset) restore();
    }

    private Control? Row(AvaloniaProperty property)
    {
        string name = property.Name;
        var type = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
        // Keep scenario buttons and bindings intact while editing the example's caption.
        var caption = name == "Content" && target is P.Overlay { Content: StackPanel panel }
            ? panel.Children.OfType<TextBlock>().FirstOrDefault() : null;
        object? Read() => caption == null ? target.GetValue(property) : caption.Text;
        var original = Read();
        var error = new TextBlock { IsVisible = false, TextWrapping = TextWrapping.Wrap, Foreground = Brushes.IndianRed };
        void Write(object? value)
        {
            if (updating) return;
            error.IsVisible = false;
            if (Equals(value, Read())) return;
            try
            {
                if (caption != null) caption.Text = value as string;
                else target.SetCurrentValue(property, value);
                error.IsVisible = false;
                log(name + " changed");
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FormatException)
            {
                error.Text = "Value outside the supported range.";
                error.IsVisible = true;
            }
        }

        Control editor;
        Action sync = () => { };
        Control Choice(string[] names, object?[] values)
        {
            var box = new P.ComboBox { ItemsSource = names, SelectedIndex = Array.IndexOf(values, Read()) };
            box.SelectionChanged += (_, _) => { if (box.SelectedIndex >= 0) Write(values[box.SelectedIndex]); };
            sync = () => box.SelectedIndex = Array.IndexOf(values, Read());
            return box;
        }

        if (type == typeof(bool))
        {
            var toggle = new Switch { IsChecked = (bool?)original, HorizontalAlignment = HorizontalAlignment.Left };
            toggle.IsCheckedChanged += (_, _) => Write(toggle.IsChecked);
            sync = () => toggle.IsChecked = (bool?)Read();
            editor = toggle;
            if (property.PropertyType == typeof(bool?))
            {
                var none = new P.Button { Content = "null", Padding = new Thickness(10, 4) };
                none.Click += (_, _) => Write(null);
                editor = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, Children = { toggle, none } };
            }
        }
        else if (type.IsEnum) editor = Choice(Enum.GetNames(type), Enum.GetValues(type).Cast<object?>().ToArray());
        else if (name == "PasswordChar")
            editor = Choice(["Off", "Bullet", "Star"], ['\0', '•', '*']);
        else if (name == "Icon")
            editor = Choice(["None", "Play", "Stop", "Add", "Original"], [null, StreamGeometry.Parse("M2,1 L15,8 2,15 Z"),
                StreamGeometry.Parse("M2,2 H14 V14 H2 Z"), StreamGeometry.Parse("M6,0 H10 V6 H16 V10 H10 V16 H6 V10 H0 V6 H6 Z"), original]);
        else if (type == typeof(FontFamily))
            editor = Choice(["Default", "Inter", "Segoe UI", "Consolas"], [original, new FontFamily("Inter"), new FontFamily("Segoe UI"), new FontFamily("Consolas")]);
        else if (type == typeof(Easing))
            editor = Choice(["Default", "Linear", "Cubic in", "Cubic out", "Back out"], [original, new LinearEasing(), new CubicEaseIn(), new CubicEaseOut(), new BackEaseOut()]);
        else if (type == typeof(ICommand))
            editor = Choice(["None", "Log command"], [null, new RelayCommand<object?>(arg => log($"Execute({arg})"))]);
        else if (name == "ItemsSource")
            editor = Choice(["Formats", "Layouts", "100 slides", "Empty"], [original, new[] { "Cover", "Image", "Notes" },
                Enumerable.Range(1, 100).Select(i => $"Slide {i}").ToArray(), Array.Empty<string>()]);
        else if (name == "SelectedItem" && target is P.ComboBox combo)
        {
            var box = new P.ComboBox { ItemsSource = combo.ItemsSource, SelectedItem = combo.SelectedItem };
            box.SelectionChanged += (_, _) => Write(box.SelectedItem);
            sync = () => { box.ItemsSource = combo.ItemsSource; box.SelectedItem = combo.SelectedItem; };
            editor = box;
        }
        else if (name == "ItemTemplate")
            editor = Choice(["Default", "Bullet", "Bold"], [null,
                new FuncDataTemplate<object>((v, _) => new TextBlock { Text = "•   " + v }),
                new FuncDataTemplate<object>((v, _) => new TextBlock { Text = v.ToString(), FontWeight = FontWeight.Bold })]);
        else if (type == typeof(Thickness) || type == typeof(CornerRadius))
        {
            var grid = new Grid { ColumnDefinitions = new("*,*,*,*"), ColumnSpacing = 3 };
            double[] Parts() => Read() switch
            {
                Thickness t => [t.Left, t.Top, t.Right, t.Bottom],
                CornerRadius r => [r.TopLeft, r.TopRight, r.BottomRight, r.BottomLeft],
                _ => [0, 0, 0, 0]
            };
            for (int i = 0; i < 4; i++)
            {
                int index = i;
                var part = new NumericUpDown { Minimum = name == "Margin" ? -100 : 0, Maximum = 500, ShowButtonSpinner = false,
                    Padding = new Thickness(3), Value = (decimal)Parts()[index] };
                ToolTip.SetTip(part, (type == typeof(Thickness) ? new[] { "Left", "Top", "Right", "Bottom" }
                    : new[] { "Top left", "Top right", "Bottom right", "Bottom left" })[i]);
                part.ValueChanged += (_, _) =>
                {
                    if (part.Value is not decimal number) return;
                    var n = Parts();
                    n[index] = (double)number;
                    Write(type == typeof(Thickness) ? new Thickness(n[0], n[1], n[2], n[3]) : new CornerRadius(n[0], n[1], n[2], n[3]));
                };
                sync += () => part.Value = (decimal)Parts()[index];
                Grid.SetColumn(part, i);
                grid.Children.Add(part);
            }
            editor = grid;
        }
        else if (type == typeof(double) || type == typeof(int) || type == typeof(TimeSpan))
        {
            var (min, max, step) = Limits(name);
            if (target is P.Window && name is "Width" or "Height" or "MaxWidth" or "MaxHeight") min = 180;
            decimal? Number()
            {
                double d = Read() is TimeSpan span ? span.TotalMilliseconds : Convert.ToDouble(Read());
                return double.IsFinite(d) && Math.Abs(d) <= 1000000 ? (decimal)d : null;
            }
            var input = new NumericUpDown { Minimum = min, Maximum = max, Increment = step, Value = Number(),
                FormatString = type == typeof(int) ? "0" : "0.###", ClipValueToMinMax = true };
            input.ValueChanged += (_, _) =>
            {
                if (input.Value is not decimal number || number < min || number > max) return;
                if (type == typeof(int) && number != decimal.Truncate(number))
                {
                    error.Text = "Use a whole number.";
                    error.IsVisible = true;
                    return;
                }
                if (type == typeof(int)) Write((int)number);
                else if (type == typeof(TimeSpan)) Write(TimeSpan.FromMilliseconds((double)number));
                else Write((double)number);
            };
            sync = () => input.Value = Number();
            editor = input;
            if (name is "Width" or "Height" or "MaxWidth" or "MaxHeight" or "ViewportSize")
            {
                bool unlimited = name.StartsWith("Max");
                var special = new P.Button { Content = unlimited ? "∞" : "Auto", Padding = new Thickness(10, 4), Margin = new Thickness(6, 0, 0, 0) };
                special.Click += (_, _) => Write(unlimited ? double.PositiveInfinity : double.NaN);
                DockPanel.SetDock(special, Dock.Right);
                editor = new DockPanel { Children = { special, input } };
            }
        }
        else if (type == typeof(Color) || type == typeof(IBrush))
        {
            Color? Current() => Read() is ISolidColorBrush brush ? brush.Color : Read() as Color?;
            var color = new P.TextBox { Text = Current()?.ToString(), PlaceholderText = "#AARRGGBB", Padding = new Thickness(6) };
            var opacity = new Slider { Minimum = 0, Maximum = 1, Value = (Read() as IBrush)?.Opacity ?? 1, IsVisible = type == typeof(IBrush) };
            var swatch = new Border { Width = 28, Height = 28, BorderBrush = Brushes.Gray, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Margin = new Thickness(6), Background = Read() as IBrush ?? new SolidColorBrush(Current() ?? Colors.Transparent) };
            void Apply()
            {
                if (updating) return;
                if (string.IsNullOrWhiteSpace(color.Text) && type == typeof(IBrush)) { Write(null); return; }
                if (!Color.TryParse(color.Text, out var value)) { error.Text = "Use #AARRGGBB or a color name."; error.IsVisible = true; return; }
                error.IsVisible = false;
                if (Read() is ISolidColorBrush b && b.Color == value && b.Opacity == opacity.Value) return;
                Write(type == typeof(Color) ? value : new SolidColorBrush(value, opacity.Value));
            }
            color.TextChanged += (_, _) => { if (color.IsKeyboardFocusWithin) Apply(); };
            opacity.PropertyChanged += (_, e) => { if (e.Property == RangeBase.ValueProperty) Apply(); };
            sync = () =>
            {
                if (!color.IsKeyboardFocusWithin) color.Text = Current()?.ToString();
                opacity.Value = (Read() as IBrush)?.Opacity ?? 1;
                swatch.Background = Read() as IBrush ?? new SolidColorBrush(Current() ?? Colors.Transparent);
            };
            ToolTip.SetTip(swatch, "Choose color");
            swatch.PointerPressed += (_, _) =>
            {
                var palette = new WrapPanel { Width = 172 };
                var flyout = new Flyout { Content = palette };
                foreach (var option in new[] { Colors.Transparent, Colors.Black, Colors.White, Colors.SlateGray,
                             Colors.Teal, Colors.Coral, Colors.RoyalBlue, Colors.Orchid, Colors.Gold, Colors.Tomato,
                             Colors.SeaGreen, Colors.SkyBlue })
                {
                    var cell = new P.Button
                    {
                        Background = new SolidColorBrush(option), Width = 36, Height = 36,
                        CornerRadius = new CornerRadius(8), Padding = default, Margin = new Thickness(3)
                    };
                    ToolTip.SetTip(cell, option.ToString());
                    cell.Click += (_, _) => { color.Text = option.ToString(); Apply(); flyout.Hide(); };
                    palette.Children.Add(cell);
                }
                flyout.ShowAt(swatch);
            };
            DockPanel.SetDock(swatch, Dock.Right);
            ToolTip.SetTip(opacity, "Brush opacity");
            editor = new StackPanel { Children = { new DockPanel { Children = { swatch, color } }, opacity } };
        }
        else if (name == "ValueStringFormat")
            editor = Choice(["Default", "Integer", "Seconds", "Percent"], [original, "{0:0}", "{0:0.0} s", "{0:0.##}%"]);
        else if (type == typeof(string) || name is "Content" or "CommandParameter")
        {
            var text = new P.TextBox { Text = original?.ToString(), Padding = new Thickness(6) };
            text.TextChanged += (_, _) => { if (text.IsKeyboardFocusWithin) Write(text.Text); };
            sync = () => { if (!text.IsKeyboardFocusWithin) text.Text = Read()?.ToString(); };
            editor = text;
        }
        else return null;

        refresh[name] = sync;
        void Restore()
        {
            Write(original);
            updating = true;
            try { sync(); error.IsVisible = false; }
            finally { updating = false; }
        }
        reset.Add(Restore);
        var resetOne = new P.Button { Content = "↺", Padding = new Thickness(9, 3), CornerRadius = new CornerRadius(8) };
        ToolTip.SetTip(resetOne, "Reset " + name);
        resetOne.Click += (_, _) => Restore();
        DockPanel.SetDock(resetOne, Dock.Right);
        var label = new TextBlock { Text = name + (type == typeof(TimeSpan) ? " (ms)" : ""), VerticalAlignment = VerticalAlignment.Center, FontSize = 13 };
        return new StackPanel { Spacing = 5, Children = { new DockPanel { Children = { resetOne, label } }, editor, error } };
    }

    private static (decimal Min, decimal Max, decimal Step) Limits(string name) => name switch
    {
        "Opacity" or "GlowOpacity" => (0, 1, .05m),
        "Depth" => (-30, 30, 1),
        "CornerSmoothing" or "LightStrength" => (0, 10, .1m),
        "LightAngle" => (-360, 360, 5),
        "FontSize" => (6, 120, 1),
        "Sensitivity" => (3, 100, 1),
        "Step" => (.01m, 10000, .1m),
        "SelectedIndex" => (-1, 99, 1),
        "LetterSpacing" => (-2, 20, .5m),
        "Minimum" or "Maximum" or "Value" or "ZIndex" => (-10000, 10000, 1),
        "MinLines" or "MaxLines" => (0, 100, 1),
        _ when name.EndsWith("Duration") || name.EndsWith("Delay") => (0, 5000, 25),
        _ => (0, 4096, 1)
    };
}

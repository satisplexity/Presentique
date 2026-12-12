using System;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Media;
using Presentique.Controls;

namespace Presentique.Avalonia.Demo.Views;

public partial class SwitchDemo : UserControl
{
    public SwitchDemo() => InitializeComponent();

    private void UpdateDuration(object? sender, RangeBaseValueChangedEventArgs e)
    {
        if (Preview is { } preview)
            preview.AnimationDuration = TimeSpan.FromMilliseconds(e.NewValue);
    }

    private void UpdateHalo(object? sender, RangeBaseValueChangedEventArgs e)
    {
        if (Preview is { } preview)
            preview.Resources["SwitchGlowIntensity"] = e.NewValue;
    }

    private void SelectAccent(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string color })
            Preview.IndicatorActiveBrush = Brush.Parse(color);
        else
            Preview.ClearValue(Switch.IndicatorActiveBrushProperty);
        State.IsChecked = true;
    }
}

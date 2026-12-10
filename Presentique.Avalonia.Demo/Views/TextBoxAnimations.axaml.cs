using System;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Presentique.Avalonia.Controls;

namespace Presentique.Avalonia.Demo.Views;

public partial class TextBoxAnimations : UserControl
{
    private readonly Easing[] easings = [new CubicEaseOut(), new CubicEaseInOut(), new LinearEasing()];

    public TextBoxAnimations()
    {
        InitializeComponent();
        Mode.ItemsSource = Enum.GetValues<TextAnimationType>();
        Mode.SelectedItem = TextAnimationType.FadeRise;
        EasingChoice.ItemsSource = Array.ConvertAll(easings, e => e.GetType().Name);
        EasingChoice.SelectedIndex = 0;
        Mode.SelectionChanged += (_, _) => ApplySettings();
        EasingChoice.SelectionChanged += (_, _) => ApplySettings();
        TextTime.ValueChanged += (_, _) => ApplySettings();
        CaretTime.ValueChanged += (_, _) => ApplySettings();
        HintTime.ValueChanged += (_, _) => ApplySettings();
        CaretEnabled.IsCheckedChanged += (_, _) => ApplySettings();
        HintEnabled.IsCheckedChanged += (_, _) => ApplySettings();
    }

    private void ApplySettings()
    {
        if (Mode.SelectedItem is not TextAnimationType mode || EasingChoice.SelectedIndex < 0) return;
        foreach (var editor in new[] { SingleLine, MultipleLines })
        {
            editor.TextAnimation = mode;
            editor.TextAnimationEasing = easings[EasingChoice.SelectedIndex];
            editor.TextAnimationDuration = Milliseconds(TextTime);
            editor.AnimateCaret = CaretEnabled.IsChecked == true;
            editor.CaretAnimationDuration = Milliseconds(CaretTime);
            editor.AnimateWatermark = HintEnabled.IsChecked == true;
            editor.WatermarkAnimationDuration = Milliseconds(HintTime);
        }
    }

    private static TimeSpan Milliseconds(NumericUpDown input) =>
        TimeSpan.FromMilliseconds((double)(input.Value ?? 0));
}

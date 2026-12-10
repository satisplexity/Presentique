using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;

namespace Presentique.Avalonia.Controls;

[PseudoClasses(":has-title")]
public class TextBox : global::Avalonia.Controls.TextBox
{
    public static readonly StyledProperty<string?> TitleProperty =
        AvaloniaProperty.Register<TextBox, string?>(nameof(Title));

    public string? Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == TitleProperty)
            PseudoClasses.Set(":has-title", !string.IsNullOrWhiteSpace(Title));
    }
}

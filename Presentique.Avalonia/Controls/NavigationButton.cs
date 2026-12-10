using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Data;

namespace Presentique.Avalonia.Controls;

[PseudoClasses(":checked")]
public class NavigationButton : Button
{
    public static readonly StyledProperty<bool> IsCheckedProperty =
        AvaloniaProperty.Register<NavigationButton, bool>(nameof(IsChecked),
            defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<SelectionGlowPosition> SelectionGlowPositionProperty =
        AvaloniaProperty.Register<NavigationButton, SelectionGlowPosition>(nameof(SelectionGlowPosition),
            SelectionGlowPosition.Bottom);

    public bool IsChecked
    {
        get => GetValue(IsCheckedProperty);
        set => SetValue(IsCheckedProperty, value);
    }

    public SelectionGlowPosition SelectionGlowPosition
    {
        get => GetValue(SelectionGlowPositionProperty);
        set => SetValue(SelectionGlowPositionProperty, value);
    }

    protected override void OnClick()
    {
        SetCurrentValue(IsCheckedProperty, !IsChecked);
        base.OnClick();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsCheckedProperty)
            PseudoClasses.Set(":checked", IsChecked);

        if ((change.Property == IsCheckedProperty || change.Property == ParentProperty)
            && IsChecked && Parent is Panel panel && panel is Grid or StackPanel)
        {
            // Updating a two-way binding can also change the panel's children.
            foreach (var sibling in panel.Children.OfType<NavigationButton>().ToArray())
            {
                if (!IsChecked || Parent != panel)
                    break;
                if (sibling != this && sibling.Parent == panel && sibling.IsChecked)
                    sibling.SetCurrentValue(IsCheckedProperty, false);
            }
        }
    }
}

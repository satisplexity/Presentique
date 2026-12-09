using System;
using Avalonia.Controls;
using Avalonia.Media;
using Presentique.Avalonia.Controls;
using UserControl = Avalonia.Controls.UserControl;

namespace Presentique.Avalonia.Demo.Views;

public partial class ButtonDemo : UserControl
{
    public ButtonDemo()
    {
        InitializeComponent();
        var icon = (StreamGeometry)Resources["Diamond"]!;
        Preview.Icon = icon;
        IconToggle.IsCheckedChanged += (_, _) => Preview.Icon = IconToggle.IsChecked == true ? icon : null;
        PositionPicker.ItemsSource = Enum.GetValues<IconPosition>();
        PositionPicker.SelectedItem = IconPosition.Left;
        PositionPicker.SelectionChanged += (_, _) =>
        {
            if (PositionPicker.SelectedItem is IconPosition position)
                Preview.IconPosition = position;
        };
    }
}

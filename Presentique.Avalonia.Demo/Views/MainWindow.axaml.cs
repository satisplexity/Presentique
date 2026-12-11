using Avalonia.Interactivity;
using Avalonia.Styling;
using Avalonia.Media;
using Presentique.Avalonia.Controls;

namespace Presentique.Avalonia.Demo.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    private void ToggleTheme(object? sender, RoutedEventArgs e)
    {
        RequestedThemeVariant = ActualThemeVariant == ThemeVariant.Dark ? ThemeVariant.Light : ThemeVariant.Dark;
    }

    private bool useCoral;

    private void ChangeAccent(object? sender, RoutedEventArgs e)
    {
        useCoral = !useCoral;
        Resources["SystemAccentColor"] = (Color)(useCoral ? Colors.Coral : Colors.Teal);
    }
}

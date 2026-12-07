using Avalonia;
using Presentique.Avalonia.Controls;

namespace Presentique.Avalonia.Demo.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        UpdatePreviewCorners();
        RadiusSlider.ValueChanged += (_, _) => UpdatePreviewCorners();
    }

    private void UpdatePreviewCorners()
    {
        double radius = RadiusSlider.Value;
        PreviewSurface.CornerRadius = new CornerRadius(radius, radius / 2, radius / 4, radius * 0.75);
    }
}

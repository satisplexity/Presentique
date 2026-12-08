using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;

namespace Presentique.Avalonia.Demo.Views;

public partial class PlacementDemo : UserControl
{
    public PlacementDemo()
    {
        InitializeComponent();
        UpdateContent();
        UpdateRadius();
        ContentType.SelectionChanged += (_, _) => UpdateContent();
        RadiusSlider.ValueChanged += (_, _) => UpdateRadius();
    }

    private void UpdateContent()
    {
        string key = ContentType.SelectedIndex switch
        {
            1 => "GradientSample",
            2 => "SolidSample",
            3 => "InteractiveSample",
            _ => "ImageSample"
        };
        var template = (IDataTemplate)Resources[key]!;
        BackContent.ContentTemplate = template;
        FrontContent.ContentTemplate = template;
    }

    private void UpdateRadius()
    {
        BackSample.CornerRadius = FrontSample.CornerRadius = new CornerRadius(RadiusSlider.Value);
    }
}

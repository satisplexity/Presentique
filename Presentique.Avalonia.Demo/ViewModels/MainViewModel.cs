using CommunityToolkit.Mvvm.ComponentModel;

using Avalonia.Media;
using System.Linq;

namespace Presentique.Avalonia.Demo.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    public string[] Formats { get; } = ["PDF", "PNG", "SVG"];
    public int[] SlideNumbers { get; } = Enumerable.Range(1, 500).ToArray();
    public SlideLayout[] Layouts { get; } =
    [
        new("Full slide", Geometry.Parse("M0,0 H16 V12 H0 Z")),
        new("Two columns", Geometry.Parse("M0,0 H7 V12 H0 Z M9,0 H16 V12 H9 Z"))
    ];

    [ObservableProperty]
    public partial string Greeting { get; set; } = "Welcome to Avalonia!";
}

public sealed record SlideLayout(string Name, Geometry Icon);

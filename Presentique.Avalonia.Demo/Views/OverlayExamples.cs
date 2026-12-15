using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Layout;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using P = Presentique.Avalonia.Controls;
using Switch = Presentique.Controls.Switch;

namespace Presentique.Avalonia.Demo.Views;

public partial class MainWindow
{
    private sealed class PanelState : ObservableObject
    {
        private bool visible;
        public bool Visible { get => visible; set => SetProperty(ref visible, value); }
    }

    private void ShowPanel(P.OverlayPlacement placement)
    {
        PanelTitle.Text = placement + " panel";
        WindowPanel.Placement = placement;
        WindowPanel.Open();
    }

    private (Control Target, Control View) OverlayExample(string name)
    {
        var examples = Examples.Children;
        if (name == "Window overlays")
        {
            var buttons = new[] { P.OverlayPlacement.Center, P.OverlayPlacement.Right, P.OverlayPlacement.Bottom,
                P.OverlayPlacement.Top, P.OverlayPlacement.Stretch };
            var group = Actions(buttons.Select(p => ActionButton(p.ToString(), () => ShowPanel(p))).ToArray());
            group.VerticalAlignment = VerticalAlignment.Center;
            group.HorizontalAlignment = HorizontalAlignment.Center;
            examples.Add(Label("Use Done, Escape or an outside click to return to the gallery."));
            Track(WindowPanel, "Window");
            return (WindowPanel, group);
        }

        P.Overlay Create(string title)
        {
            var item = new P.Overlay
            {
                IsModal = true, CloseOnOutsideClick = true, Margin = new Thickness(12),
                Animation = P.OverlayAnimation.FadeScale, Backdrop = new SolidColorBrush(Colors.Black, .35)
            };
            item.Content = Column(Label(title, 18), ActionButton("Close", item.Close));
            Track(item, title);
            return item;
        }

        var host = new P.OverlayHost();
        var panel = Create("Local panel");
        var launch = ActionButton("Open panel", panel.Open);
        var test = ActionButton("Test client input", () => Record("Client click"));
        launch.HorizontalAlignment = HorizontalAlignment.Left;
        launch.VerticalAlignment = VerticalAlignment.Top;
        test.HorizontalAlignment = HorizontalAlignment.Right;
        test.VerticalAlignment = VerticalAlignment.Bottom;
        host.Content = new Grid { Margin = new Thickness(18), Children = { launch, test } };
        host.Overlays.Add(panel);
        examples.Add(Actions(ActionButton("Open", panel.Open), ActionButton("Close", panel.Close)));
        switch (name)
        {
            case "OverlayHost":
                var other = Create("Independent panel");
                var second = new P.OverlayHost { Height = 178, Content = ActionButton("Open second host", other.Open) };
                second.Overlays.Add(other);
                examples.Add(second);
                return (host, host);
            case "TwoWay binding":
                var model = new PanelState();
                var toggle = new Switch();
                toggle.Bind(ToggleButton.IsCheckedProperty, new Binding(nameof(PanelState.Visible)) { Source = model, Mode = BindingMode.TwoWay });
                panel.Bind(P.Overlay.IsOpenProperty, new Binding(nameof(PanelState.Visible)) { Source = model });
                model.PropertyChanged += (_, _) => Record($"View model • Visible = {model.Visible}");
                examples.Add(Actions(toggle, Label("View model • Visible")));
                break;
            case "Multiple overlays":
                var secondPanel = Create("Layer 2");
                secondPanel.IsModal = false;
                secondPanel.Placement = P.OverlayPlacement.BottomRight;
                secondPanel.ZIndex = 1;
                panel.Placement = P.OverlayPlacement.TopLeft;
                host.Overlays.Add(secondPanel);
                ((StackPanel)panel.Content!).Children.Insert(1, ActionButton("Open next", secondPanel.Open));
                examples.Add(Actions(ActionButton("Open both", () => { panel.Open(); secondPanel.Open(); }),
                    ActionButton("Close top", () => host.Overlays.Where(x => x.IsOpen).OrderBy(x => x.ZIndex).LastOrDefault()?.Close()),
                    ActionButton("Toggle layer 2 modality", () => secondPanel.IsModal = !secondPanel.IsModal)));
                examples.Add(Label("The inspector controls layer 1. Layer 2 starts non-modal at ZIndex 1."));
                break;
            case "Code behind":
                host.Overlays.Clear();
                examples.Clear();
                void Add()
                {
                    if (host.Overlays.Count != 0) return;
                    var dynamicPanel = new P.Overlay { IsModal = true, CloseOnOutsideClick = true };
                    dynamicPanel.Content = ActionButton("Close and remove", dynamicPanel.Close);
                    dynamicPanel.Closed += (_, _) =>
                    {
                        host.Overlays.Remove(dynamicPanel);
                        Record("Closed • Overlays.Remove");
                    };
                    host.Overlays.Add(dynamicPanel);
                    Record("Overlays.Add • Open");
                    dynamicPanel.Open();
                }
                host.Content = Column(ActionButton("Add and open", Add));
                examples.Add(Actions(ActionButton("Add and open", Add),
                    ActionButton("Close and remove", () => host.Overlays.FirstOrDefault()?.Close())));
                examples.Add(Label("Overlays.Add(panel)  →  panel.Open()  →  panel.Close()  →  Closed  →  Overlays.Remove(panel)"));
                return (host, host);
            default:
                examples.Add(Actions(ActionButton("Modal", () => { panel.IsModal = true; panel.Open(); }),
                    ActionButton("Non-modal", () => { panel.IsModal = false; panel.Open(); })));
                break;
        }
        return (panel, host);
    }

    private void Track(P.Overlay item, string title)
    {
        void Opening(object? s, EventArgs e) => Record(title + " • Opening");
        void Opened(object? s, EventArgs e) => Record(title + " • Opened");
        void Closing(object? s, EventArgs e) => Record(title + " • Closing");
        void ClosedPanel(object? s, EventArgs e) => Record(title + " • Closed");
        item.Opening += Opening;
        item.Opened += Opened;
        item.Closing += Closing;
        item.Closed += ClosedPanel;
        cleanup.Add(() =>
        {
            item.Opening -= Opening;
            item.Opened -= Opened;
            item.Closing -= Closing;
            item.Closed -= ClosedPanel;
        });
    }
}

# Avalonia overlays and gallery

Reference `Presentique.Avalonia` and declare `xmlns:p="using:Presentique.Avalonia.Controls"`.
The examples use the same theme setup as [App.axaml](../Presentique.Avalonia.Demo/App.axaml).
Load FluentTheme and merge `avares://Presentique.Avalonia/Themes/Generic.axaml` into the application resources.

## Standalone host and two-way binding

```xml
<p:OverlayHost>
    <p:OverlayHost.Overlays>
        <p:Overlay IsOpen="{Binding IsSettingsOpen}" Placement="Right"
                   IsModal="True" Width="340" CloseOnOutsideClick="True"
                   Animation="FadeSlide" Backdrop="#60000000">
            <StackPanel Spacing="12">
                <p:TextBox Title="Workspace" Text="{Binding Workspace}"/>
                <p:Button Content="Done" Command="{Binding CloseSettings}"/>
            </StackPanel>
        </p:Overlay>
    </p:OverlayHost.Overlays>
    <p:Button Content="Settings" Command="{Binding OpenSettings}"/>
</p:OverlayHost>
```

Supply a notifying, writable boolean property on the inherited data context. The two commands set
`IsSettingsOpen` to true and false. The default binding mode is TwoWay. Escape, outside dismissal
and `Close()` use `SetCurrentValue`, so subsequent view model updates still work. The demo also
shows a command-free [switch and view model](../Presentique.Avalonia.Demo/Views/OverlayExamples.cs).

Each host has a client and one ordered `AvaloniaList<Overlay>` called `Overlays`. Use a separate
instance of each overlay per host. The client determines the desired size. Give a standalone host
room to arrange its panels, for example in a star-sized grid cell. The default template clips at
the host bounds. The inspector and neighboring hosts can stay interactive outside these bounds.

## Window and multiple overlays

```xml
<p:Window xmlns="https://github.com/avaloniaui"
          xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
          xmlns:p="using:Presentique.Avalonia.Controls">
    <p:Window.Overlays>
        <p:Overlay x:Name="Settings" Placement="Right" Width="320" IsModal="True"
                   Animation="FadeSlide" CloseOnOutsideClick="True">
            <p:TextBox Title="Workspace"/>
        </p:Overlay>
        <p:Overlay x:Name="Hint" ZIndex="2" Placement="BottomLeft" Margin="16"
                   IsModal="False" CloseOnOutsideClick="True">
            <TextBlock Text="Press Escape to dismiss this hint."/>
        </p:Overlay>
    </p:Window.Overlays>
    <p:Button Content="Show both" Click="ShowBoth"/>
</p:Window>
```

```csharp
private void ShowBoth(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
{
    Settings.Open();
    Hint.Open();
}
```

The window and its template part `PART_OverlayHost` use the same collection. The frame, title
bar and resize handles remain outside the modal region. Higher `ZIndex` wins. For equal values
the later collection entry wins. Reorder entries or set `ZIndex` to change this while open.

## Create and remove a panel in C#

```csharp
using P = Presentique.Avalonia.Controls;

static void ShowEditor(P.Window window)
{
    var done = new P.Button { Content = "Done" };
    var panel = new P.Overlay
    {
        Content = done,
        Placement = P.OverlayPlacement.Bottom,
        IsModal = true,
        Animation = P.OverlayAnimation.Slide
    };
    done.Click += (_, _) => panel.Close();
    panel.Closed += (_, _) => window.Overlays.Remove(panel);
    window.Overlays.Add(panel);
    panel.Open();
}
```

Use the same code with a standalone host's collection. Keep reusable panels in the collection
while closed. Removing a panel immediately detaches it. A transition in progress settles at
its requested state on detachment. An open panel retains its `IsOpen` value for reuse.

## API

| Property | Default | Effect |
| --- | --- | --- |
| `IsOpen` | false | Requested state, TwoWay by default |
| `IsModal` | false | Blocks the client and lower layers, even with a transparent backdrop |
| `Placement` | Center | Position in the host |
| `Backdrop` | Transparent | Separate full-host brush, independent of modality |
| `CloseOnOutsideClick` | false | Dismiss on an outside pointer press in this host |
| `CloseOnEscape` | true | Allow dismissal on an unhandled Escape |
| `Animation` | Fade | Surface transition |
| `AnimationDuration` | 200 ms | Nonnegative duration, themed by SurfaceTransitionDuration |
| `Depth` | 3 | Signed depth of the ReliefSurface |

`Overlay` and `OverlayHost` are ContentControls. Use `Content`, `ContentTemplate`, inherited
data context and standard size, alignment and styling properties. Overlay forwards background,
padding, corner radius and border settings to its surface and presenter. The template uses the
existing raised-surface padding and radius. Custom host templates should retain the client
wrapper `PART_Client` and a separate empty decorator `PART_Layer`.

* `OverlayPlacement` supports Center, Left, Right, Top, Bottom, TopLeft, TopRight, BottomLeft,
  BottomRight and Stretch. Edges fill the parallel axis when its size is automatic. Stretch fills
  both automatic axes. Explicit dimensions, min/max constraints and margin still apply.
* `OverlayAnimation` supports None, Fade, Slide, Scale, FadeSlide and FadeScale. Slides originate
  at the selected edge or corner, from below for Center and Stretch. The backdrop fades separately.
* `Open()` and `Close()` change the requested state. Opening and Closing fire at transition start.
  Opened and Closed fire on completion. Reversing continues from current progress and suppresses
  the interrupted completion. None, zero duration and changes off-tree complete synchronously.
* During closing the active slot remains present and a modal panel keeps blocking input.
  Modal focus moves into the content or to a fallback container. Closing attempts to restore
  the previous valid focus. Tab navigation can still reach controls outside a local host.
* Escape follows the focused element's event route. The top active overlay of the innermost
  participating host handles it, even when dismissal is disabled. A handled key stays handled.
  An outside press on a modal shade is consumed. A non-modal overlay passes the original press
  through, including when that press dismisses it. A press outside the host is independent.

## Gallery and checks

Run `dotnet run --project Presentique.Avalonia.Demo`. Search for ReliefSurface, Button,
NavigationButton, TextBox, AnimatedTextPresenter, HorizontalRoller, ComboBox, Switch,
ScrollBar, OverlayHost, Overlay or Window. The sidebar also offers stack, binding, code and
window examples. The inspector edits the selected example, including inherited properties.
The reset arrow restores the example's initial value. Reset all rebuilds the example.
Thickness fields run left, top, right, bottom. Radii start at top left and continue clockwise.
Use a named color or #AARRGGBB for solid brushes and the slider for brush opacity.
The window example edits a separate window. The window overlay example covers the gallery
itself and keeps Escape available.

Run `dotnet run --project tests/Overlay.Smoke` for headless input, layout, animation, template,
window and gallery checks. Set `GALLERY_SCREENSHOTS=1` to save light and dark screenshots
beside the test executable.

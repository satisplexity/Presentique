using System.Collections.Specialized;
using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
namespace Presentique.Avalonia.Controls;

public class OverlayHost : ContentControl
{
    private readonly OverlayLayer layer = new();
    private Control? client;
    private OverlaySlot? modal;
    private Decorator? anchor;
    private readonly List<WeakReference<Control>> history = [];

    public AvaloniaList<Overlay> Overlays { get; private set; } = [];

    public OverlayHost()
    {
        Overlays.CollectionChanged += Synchronize;
        AddHandler(PointerPressedEvent, OutsidePress, RoutingStrategies.Tunnel);
    }

    internal void UseCollection(AvaloniaList<Overlay> source)
    {
        Overlays.CollectionChanged -= Synchronize;
        Overlays = source;
        Overlays.CollectionChanged += Synchronize;
        Synchronize(null, null);
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        if (anchor != null)
            anchor.Child = null;
        base.OnApplyTemplate(e);
        client = e.NameScope.Find<Control>("PART_Client");
        anchor = e.NameScope.Find<Decorator>("PART_Layer");
        if (anchor != null)
            anchor.Child = layer;
        UpdateInput();
    }

    private void Synchronize(object? sender, NotifyCollectionChangedEventArgs? e)
    {
        foreach (var slot in layer.Children.Cast<OverlaySlot>().ToArray())
        {
            if (Overlays.Contains(slot.Item))
                continue;
            slot.Item.Slot = null;
            layer.Children.Remove(slot);
            slot.Release();
        }
        for (int i = 0; i < Overlays.Count; ++i)
        {
            var item = Overlays[i];
            if (item.Slot == null)
            {
                var slot = new OverlaySlot(this, item);
                item.Slot = slot;
                layer.Children.Insert(i, slot);
                slot.Refresh();
            }
            else
            {
                int old = layer.Children.IndexOf(item.Slot);
                if (old < i)
                    throw new InvalidOperationException("An overlay belongs to exactly one slot.");
                if (old != i)
                    layer.Children.Move(old, i);
            }
        }
        UpdateInput();
    }

    private IEnumerable<OverlaySlot> Stack => layer.Children.Cast<OverlaySlot>()
        .Where(x => x.Item.Active).OrderBy(x => x.Item.ZIndex);

    internal void UpdateInput()
    {
        if (client == null)
            return;
        var stack = Stack.ToArray();
        var next = stack.LastOrDefault(x => x.Item.IsModal);
        bool changed = next != modal;
        var focused = TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() as Control;
        bool restore = changed && modal != null && (!modal.Item.IsModal || !stack.Contains(modal)) &&
                       (focused == null || modal.IsKeyboardFocusWithin);
        if (changed && next != null && !restore && focused != null && !next.IsKeyboardFocusWithin)
            history.Add(new(focused));
        modal = next;
        client.IsEnabled = client.IsHitTestVisible = next == null;
        bool blocked = next != null;
        foreach (var slot in stack)
        {
            if (slot == next)
                blocked = false;
            slot.IsEnabled = slot.IsHitTestVisible = !blocked;
        }

        if (restore)
        {
            while (history.Count > 0)
            {
                var last = history[^1];
                history.RemoveAt(history.Count - 1);
                if (last.TryGetTarget(out var target) && target.IsAttachedToVisualTree() &&
                    TopLevel.GetTopLevel(target) == TopLevel.GetTopLevel(this) &&
                    target.IsEffectivelyEnabled && target.IsEffectivelyVisible && target.Focus())
                {
                    if (next == null)
                        history.Clear();
                    return;
                }
            }
        }
        if (next == null)
            history.Clear();
        else if (changed || focused == null || !focused.IsEffectivelyEnabled)
            next.FocusContent();
    }

    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        if (modal != null && !modal.IsKeyboardFocusWithin)
            modal.FocusContent();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || e.Key != Key.Escape || Stack.LastOrDefault() is not { } top)
            return;
        e.Handled = true;
        if (top.Item.CloseOnEscape)
            top.Item.Close();
    }

    private void OutsidePress(object? sender, PointerPressedEventArgs e)
    {
        if (Stack.LastOrDefault() is not { } top || e.Source is not Visual source ||
            source == top.Item || top.Item.IsVisualAncestorOf(source))
            return;
        if (top.Item.IsModal)
            e.Handled = true;
        if (top.Item.CloseOnOutsideClick)
            top.Item.Close();
    }

    private sealed class OverlayLayer : Panel
    {
        protected override Size MeasureOverride(Size availableSize)
        {
            base.MeasureOverride(availableSize);
            return default;
        }
    }
}

// One full-client slot keeps backdrop and surface together in the host's stacking order.
internal sealed class OverlaySlot : Panel
{
    private readonly OverlayHost owner;
    private readonly Border shade = new();
    private readonly Border surface;
    private readonly MatrixTransform transform = new();
    internal Overlay Item
    {
        get;
    }

    internal OverlaySlot(OverlayHost host, Overlay item)
    {
        owner = host;
        Item = item;
        IsVisible = item.Active;
        surface = new Border { Child = item, RenderTransform = transform };
        Children.Add(shade);
        Children.Add(surface);
        Focusable = true;
        KeyboardNavigation.SetIsTabStop(this, false);
    }

    internal void Release() => surface.Child = null;

    internal void FocusContent()
    {
        if (!this.IsAttachedToVisualTree())
            return;
        Item.ApplyTemplate();
        bool TryChild() => Item.GetVisualDescendants().OfType<Control>()
            .Any(child => child.Focusable && KeyboardNavigation.GetIsTabStop(child) && child.Focus());

        // The presenter may only materialize the content during the next layout pass.
        if (!TryChild() && Focus())
            Dispatcher.UIThread.Post(() =>
            {
                if (IsFocused)
                    TryChild();
            }, DispatcherPriority.Loaded);
    }

    internal void Refresh()
    {
        ZIndex = Item.ZIndex;
        shade.Background = Item.Backdrop ?? Brushes.Transparent;
        shade.IsHitTestVisible = Item.IsModal;
        if (Item.Active)
            IsVisible = true;
        InvalidateArrange();
        RenderFrame();
        owner.UpdateInput();
        IsVisible = Item.Active;
    }

    private (int X, int Y) Direction => Item.Placement switch
    {
        OverlayPlacement.Left => (-1, 0),
        OverlayPlacement.Right => (1, 0),
        OverlayPlacement.Top => (0, -1),
        OverlayPlacement.Bottom => (0, 1),
        OverlayPlacement.TopLeft => (-1, -1),
        OverlayPlacement.TopRight => (1, -1),
        OverlayPlacement.BottomLeft => (-1, 1),
        OverlayPlacement.BottomRight => (1, 1),
        _ => (0, 0)
    };

    protected override Size ArrangeOverride(Size size)
    {
        shade.Arrange(new Rect(size));
        var (x, y) = Direction;
        bool stretch = Item.Placement == OverlayPlacement.Stretch;
        var desired = surface.DesiredSize;
        double w = (stretch || x == 0 && y != 0) && double.IsNaN(Item.Width)
            ? Math.Min(size.Width, Item.MaxWidth + Item.Margin.Left + Item.Margin.Right) : desired.Width;
        double h = (stretch || y == 0 && x != 0) && double.IsNaN(Item.Height)
            ? Math.Min(size.Height, Item.MaxHeight + Item.Margin.Top + Item.Margin.Bottom) : desired.Height;
        surface.Arrange(new Rect((size.Width - w) * (x + 1) / 2, (size.Height - h) * (y + 1) / 2,
            Math.Max(0, w), Math.Max(0, h)));
        RenderFrame();
        return size;
    }

    internal void RenderFrame()
    {
        var mode = Item.Animation;
        double p = Item.Progress;
        shade.Opacity = p;
        surface.Opacity = mode is OverlayAnimation.Fade or OverlayAnimation.FadeScale or OverlayAnimation.FadeSlide ? p : 1;
        double scale = mode is OverlayAnimation.Scale or OverlayAnimation.FadeScale ? .95 + .05 * p : 1;
        var (x, y) = Direction;
        double distance = mode is OverlayAnimation.Slide or OverlayAnimation.FadeSlide ? 32 * (1 - p) : 0;
        transform.Matrix = new Matrix(scale, 0, 0, scale, x * distance, (x == 0 && y == 0 ? 1 : y) * distance);
    }
}

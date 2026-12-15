using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Media;
using Avalonia.VisualTree;
namespace Presentique.Avalonia.Controls;

public enum OverlayPlacement
{
    Center, Left, Right, Top, Bottom, TopLeft, TopRight, BottomLeft, BottomRight, Stretch
}

public enum OverlayAnimation
{
    None, Fade, Slide, Scale, FadeSlide, FadeScale
}

public class Overlay : ContentControl
{
    public static readonly StyledProperty<bool> IsOpenProperty =
        AvaloniaProperty.Register<Overlay, bool>(nameof(IsOpen), false, defaultBindingMode: BindingMode.TwoWay);

    public bool IsOpen
    {
        get => GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    public static readonly StyledProperty<bool> IsModalProperty =
        AvaloniaProperty.Register<Overlay, bool>(nameof(IsModal), false);

    public bool IsModal
    {
        get => GetValue(IsModalProperty);
        set => SetValue(IsModalProperty, value);
    }

    public static readonly StyledProperty<OverlayPlacement> PlacementProperty =
        AvaloniaProperty.Register<Overlay, OverlayPlacement>(nameof(Placement), OverlayPlacement.Center);

    public OverlayPlacement Placement
    {
        get => GetValue(PlacementProperty);
        set => SetValue(PlacementProperty, value);
    }

    public static readonly StyledProperty<IBrush?> BackdropProperty =
        AvaloniaProperty.Register<Overlay, IBrush?>(nameof(Backdrop), Brushes.Transparent);

    public IBrush? Backdrop
    {
        get => GetValue(BackdropProperty);
        set => SetValue(BackdropProperty, value);
    }

    public static readonly StyledProperty<bool> CloseOnOutsideClickProperty =
        AvaloniaProperty.Register<Overlay, bool>(nameof(CloseOnOutsideClick), false);

    public bool CloseOnOutsideClick
    {
        get => GetValue(CloseOnOutsideClickProperty);
        set => SetValue(CloseOnOutsideClickProperty, value);
    }

    public static readonly StyledProperty<bool> CloseOnEscapeProperty =
        AvaloniaProperty.Register<Overlay, bool>(nameof(CloseOnEscape), true);

    public bool CloseOnEscape
    {
        get => GetValue(CloseOnEscapeProperty);
        set => SetValue(CloseOnEscapeProperty, value);
    }

    public static readonly StyledProperty<OverlayAnimation> AnimationProperty =
        AvaloniaProperty.Register<Overlay, OverlayAnimation>(nameof(Animation), OverlayAnimation.Fade);

    public OverlayAnimation Animation
    {
        get => GetValue(AnimationProperty);
        set => SetValue(AnimationProperty, value);
    }

    public static readonly StyledProperty<TimeSpan> AnimationDurationProperty =
        AvaloniaProperty.Register<Overlay, TimeSpan>(nameof(AnimationDuration), TimeSpan.FromMilliseconds(200), validate: d => d >= TimeSpan.Zero);

    public TimeSpan AnimationDuration
    {
        get => GetValue(AnimationDurationProperty);
        set => SetValue(AnimationDurationProperty, value);
    }

    public static readonly StyledProperty<double> DepthProperty =
        AvaloniaProperty.Register<Overlay, double>(nameof(Depth), 3);

    public double Depth
    {
        get => GetValue(DepthProperty);
        set => SetValue(DepthProperty, value);
    }

    public event EventHandler? Opening;
    public event EventHandler? Opened;
    public event EventHandler? Closing;
    public event EventHandler? Closed;

    public void Open() => SetCurrentValue(IsOpenProperty, true);
    public void Close() => SetCurrentValue(IsOpenProperty, false);

    internal OverlaySlot? Slot
    {
        get; set;
    }
    internal bool Active => IsOpen || transitioning;
    internal double Progress
    {
        get; private set;
    }
    private bool transitioning;
    private int generation;

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        var property = change.Property;
        if (property == IsOpenProperty)
            Transition();
        else if (property == IsModalProperty || property == ZIndexProperty ||
                 property == PlacementProperty || property == BackdropProperty || property == AnimationProperty)
            Slot?.Refresh();
    }

    private void Transition()
    {
        int token = ++generation;
        transitioning = true;
        bool opening = IsOpen;
        (opening ? Opening : Closing)?.Invoke(this, EventArgs.Empty);
        if (generation != token)
            return;
        Slot?.Refresh();
        if (generation != token)
            return;

        double start = Progress;
        double end = opening ? 1 : 0;
        double duration = AnimationDuration.TotalMilliseconds * Math.Abs(end - start);
        var root = TopLevel.GetTopLevel(this);
        if (root == null || Animation == OverlayAnimation.None || duration == 0)
        {
            Finish();
            return;
        }

        long started = Stopwatch.GetTimestamp();
        root.RequestAnimationFrame(Frame);
        void Frame(TimeSpan _)
        {
            if (generation != token)
                return;
            double t = Stopwatch.GetElapsedTime(started).TotalMilliseconds / duration;
            if (t >= 1)
            {
                Finish();
                return;
            }
            double eased = opening ? 1 - Math.Pow(1 - t, 3) : t * t * t;
            Progress = start + (end - start) * eased;
            Slot?.RenderFrame();
            if (generation == token)
                root.RequestAnimationFrame(Frame);
        }
    }

    private void Finish()
    {
        int token = ++generation;
        transitioning = false;
        Progress = IsOpen ? 1 : 0;
        Slot?.Refresh();
        if (token == generation)
            (IsOpen ? Opened : Closed)?.Invoke(this, EventArgs.Empty);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        if (transitioning)
            Finish();
    }
}

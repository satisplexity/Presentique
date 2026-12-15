using System.Diagnostics;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Media;
namespace Presentique.Avalonia.Controls;

public class HorizontalRoller : RangeBase
{
    public static readonly StyledProperty<string?> TitleProperty =
        AvaloniaProperty.Register<HorizontalRoller, string?>(nameof(Title));
    public static readonly StyledProperty<double> StepProperty =
        AvaloniaProperty.Register<HorizontalRoller, double>(nameof(Step), 1, validate: x => double.IsFinite(x) && x > 0);
    public static readonly StyledProperty<int> SensitivityProperty =
        AvaloniaProperty.Register<HorizontalRoller, int>(nameof(Sensitivity), 11, validate: x => x >= 3);
    public static readonly StyledProperty<string> ValueStringFormatProperty =
        AvaloniaProperty.Register<HorizontalRoller, string>(nameof(ValueStringFormat), "{0:0.##}");
    public static readonly StyledProperty<bool> IsInertiaEnabledProperty =
        AvaloniaProperty.Register<HorizontalRoller, bool>(nameof(IsInertiaEnabled), true);

    public string? Title
    {
        get => GetValue(TitleProperty); set => SetValue(TitleProperty, value);
    }
    public double Step
    {
        get => GetValue(StepProperty); set => SetValue(StepProperty, value);
    }
    public int Sensitivity
    {
        get => GetValue(SensitivityProperty); set => SetValue(SensitivityProperty, value);
    }
    public string ValueStringFormat
    {
        get => GetValue(ValueStringFormatProperty); set => SetValue(ValueStringFormatProperty, value);
    }
    public bool IsInertiaEnabled
    {
        get => GetValue(IsInertiaEnabledProperty); set => SetValue(IsInertiaEnabledProperty, value);
    }

    private Grid? wheel;
    private readonly BlurEffect rotationBlur = new();
    private bool dragBlurFramePending;
    private long lastDragMotion;
    private TextBlock? label;
    private IPointer? pointer;
    private double phase, velocity, lastX, origin, target;
    private ulong lastTime;
    private long animationStart;
    private int generation;
    private bool writing, visualOnly, moved, interrupted;
    private enum Motion
    {
        Idle, Dragging, Inertia, Snapping
    }
    private Motion motion;

    // Give a partial final step a complete angular interval so Maximum also has a centered groove.
    private double Last => Math.Ceiling((Maximum - Minimum) / Step);
    private double At(double index) => index >= Last ? Maximum : Math.Min(Maximum, Math.FusedMultiplyAdd(index, Step, Minimum));
    private double PhaseOf(double value)
    {
        if (Last <= 0 || !double.IsFinite(Last))
            return 0;
        double beforeEnd = At(Last - 1);
        return value > beforeEnd ? Last - (Maximum - value) / (Maximum - beforeEnd) : (value - Minimum) / Step;
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        Disconnect();
        base.OnApplyTemplate(e);
        wheel = e.NameScope.Find<Grid>("PART_Wheel");
        label = e.NameScope.Find<TextBlock>("PART_Value");
        if (wheel != null)
        {
            wheel.SizeChanged += Resize;
            wheel.PointerPressed += Press;
            wheel.PointerWheelChanged += Scroll;
        }
        Sync();
        Rebuild();
    }

    private void Disconnect()
    {
        Stop();
        if (wheel == null)
            return;
        wheel.SizeChanged -= Resize;
        wheel.PointerPressed -= Press;
        wheel.PointerWheelChanged -= Scroll;
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        Stop();
        Sync();
        base.OnDetachedFromVisualTree(e);
    }

    private void Resize(object? sender, SizeChangedEventArgs e) => Rebuild();

    private void Rebuild()
    {
        if (wheel == null)
            return;
        // Beyond pixel resolution neighboring grooves are indistinguishable.
        int count = Math.Min(Sensitivity, (int)Math.Ceiling(wheel.Bounds.Width) + 1);
        while (wheel.Children.Count > count + 1)
            wheel.Children.RemoveAt(wheel.Children.Count - 1);
        while (wheel.Children.Count < count + 1)
        {
            var groove = new ReliefSurface { RenderTransform = new MatrixTransform(), IsHitTestVisible = false };
            groove.Theme = this.FindResource("HorizontalRoller.Groove") as global::Avalonia.Styling.ControlTheme;
            wheel.Children.Add(groove);
        }
        Project();
    }

    private void Project()
    {
        if (wheel == null || wheel.Children.Count < 2)
            return;
        int density = wheel.Children.Count - 1;
        double fraction = phase - Math.Floor(phase);
        for (int i = 0; i <= density; i++)
        {
            double theta = (i - Math.Ceiling(density / 2d) + fraction) * Math.PI / density;
            double facing = Math.Abs(theta) < Math.PI / 2 ? Math.Cos(theta) : 0;
            var groove = wheel.Children[i];
            ((MatrixTransform)groove.RenderTransform!).Matrix = Matrix.CreateScale(facing, 1)
                * Matrix.CreateTranslation(wheel.Bounds.Width * 0.5 * Math.Sin(theta), 0);
        }
    }

    private void Sync()
    {
        phase = PhaseOf(Value);
        Project();
        UpdateLabel();
        PseudoClasses.Set(":has-title", !string.IsNullOrWhiteSpace(Title));
    }

    private void UpdateLabel()
    {
        if (label == null)
            return;
        try
        {
            label.Text = string.Format(CultureInfo.CurrentCulture, ValueStringFormat ?? "{0}", Value);
        }
        catch (FormatException) { label.Text = Value.ToString(CultureInfo.CurrentCulture); }
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.Property == ValueProperty && writing)
            UpdateLabel();
        else if (e.Property == ValueProperty || e.Property == MinimumProperty || e.Property == MaximumProperty ||
                 e.Property == StepProperty || (e.Property == IsEffectivelyEnabledProperty && !IsEffectivelyEnabled))
        {
            Stop();
            Sync();
        }
        else if (e.Property == SensitivityProperty)
            Rebuild();
        else if (e.Property == TitleProperty)
            PseudoClasses.Set(":has-title", !string.IsNullOrWhiteSpace(Title));
        else if (e.Property == ValueStringFormatProperty)
            UpdateLabel();
        else if (e.Property == IsInertiaEnabledProperty && !IsInertiaEnabled && motion == Motion.Inertia)
            Snap();
    }

    private void Rotate(double next)
    {
        phase = Math.Clamp(next, 0, Last);
        writing = true;
        try
        {
            SetCurrentValue(ValueProperty, At(Math.Round(phase, MidpointRounding.AwayFromZero)));
        }
        finally { writing = false; }
        Project();
    }

    private void SetMotion(Motion next)
    {
        generation++;
        motion = next;
        if (next is Motion.Idle or Motion.Dragging)
            UpdateBlur(0);
        PseudoClasses.Set(":dragging", next == Motion.Dragging);
        PseudoClasses.Set(":inertia", next == Motion.Inertia);
        PseudoClasses.Set(":snapping", next == Motion.Snapping);
    }

    private void UpdateBlur(double stepsPerSecond)
    {
        if (wheel == null || wheel.Children.Count < 2)
            return;
        // Project angular speed at the center of the cylinder into DIPs per second.
        double speed = Math.Abs(stepsPerSecond) * Math.PI / (wheel.Children.Count - 1) * (wheel.Bounds.Width / 2);
        double radius = Math.Min(6, speed * 0.004);
        if (radius < 0.1)
        {
            if (wheel.Effect == rotationBlur)
                wheel.Effect = null;
            return;
        }
        rotationBlur.Radius = radius;
        if (wheel.Effect != rotationBlur)
            wheel.Effect = rotationBlur;
    }

    private void QueueDragBlurFrame()
    {
        if (dragBlurFramePending || TopLevel.GetTopLevel(this) is not { } top)
            return;
        dragBlurFramePending = true;
        top.RequestAnimationFrame(_ =>
        {
            dragBlurFramePending = false;
            if (motion != Motion.Dragging || wheel?.Effect != rotationBlur)
                return;
            double elapsed = Stopwatch.GetElapsedTime(lastDragMotion).TotalSeconds;
            UpdateBlur(velocity * Math.Exp(-elapsed * 32));
            if (wheel.Effect == rotationBlur)
                QueueDragBlurFrame();
        });
    }

    private void Stop()
    {
        SetMotion(Motion.Idle);
        var held = pointer;
        pointer = null;
        held?.Capture(null);
    }

    private void Press(object? sender, PointerPressedEventArgs e)
    {
        if (pointer != null || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            return;
        Focus();
        interrupted = motion is Motion.Snapping or Motion.Inertia;
        moved = false;
        SetMotion(Motion.Dragging);
        pointer = e.Pointer;
        pointer.Capture(this);
        lastX = e.GetPosition(this).X;
        lastTime = e.Timestamp;
        velocity = 0;
        e.PreventGestureRecognition();
        e.Handled = true;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (pointer != e.Pointer || wheel == null)
            return;
        double x = e.GetPosition(this).X;
        double delta = (x - lastX) * Sensitivity * 2 / (Math.PI * Math.Max(1, wheel.Bounds.Width));
        double dt = Math.Max(0.001, (e.Timestamp - lastTime) / 1000d);
        velocity += (Math.Clamp(delta / dt, -40, 40) - velocity) * (1 - Math.Exp(-dt * 32));
        double previous = phase;
        if (delta != 0)
        {
            moved = true;
            Rotate(phase + delta);
        }
        lastDragMotion = Stopwatch.GetTimestamp();
        UpdateBlur(phase == previous ? 0 : velocity);
        if (wheel.Effect == rotationBlur)
            QueueDragBlurFrame();
        lastX = x;
        lastTime = e.Timestamp;
        e.Handled = true;
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (pointer != e.Pointer)
            return;
        pointer = null;
        e.Pointer.Capture(null);
        velocity *= Math.Exp(-(double)(e.Timestamp - lastTime) / 75);
        if (!moved && !interrupted)
            Stop();
        else if (IsInertiaEnabled && Math.Abs(velocity) > 2)
            Animate(Motion.Inertia);
        else
            Snap();
        e.Handled = true;
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        if (pointer != e.Pointer)
            return;
        pointer = null;
        Stop();
        Sync();
    }

    private void Snap()
    {
        visualOnly = false;
        target = Math.Round(phase, MidpointRounding.AwayFromZero);
        if (target == phase)
            Stop();
        else
            Animate(Motion.Snapping);
    }

    private void Animate(Motion next)
    {
        SetMotion(next);
        origin = phase;
        animationStart = Stopwatch.GetTimestamp();
        QueueFrame(generation);
    }

    private void QueueFrame(int token)
    {
        TopLevel.GetTopLevel(this)?.RequestAnimationFrame(_ =>
        {
            if (token != generation)
                return;
            double t = Stopwatch.GetElapsedTime(animationStart).TotalSeconds;
            if (motion == Motion.Inertia)
            {
                double decay = Math.Exp(-5 * t);
                UpdateBlur(velocity * decay);
                Rotate(origin + velocity * (1 - decay) / 5);
                if (phase == 0 || phase == Last || t >= 1.2 || Math.Abs(velocity * decay) < 0.6)
                {
                    Snap();
                    return;
                }
            }
            else
            {
                double remaining = Math.Max(0, 1 - t / 0.18);
                UpdateBlur((target - origin) * 3 / 0.18 * remaining * remaining);
                double next = target + (origin - target) * remaining * remaining * remaining;
                if (visualOnly)
                {
                    phase = next;
                    Project();
                }
                else
                    Rotate(next);
                if (remaining == 0)
                {
                    Stop();
                    return;
                }
            }
            QueueFrame(token);
        });
    }

    private bool SelectStep(double index)
    {
        if (pointer != null)
            return false;
        index = Math.Clamp(index, 0, Last);
        if (index == phase && At(index) == Value)
            return false;
        Stop();
        target = index;
        writing = true;
        try
        {
            SetCurrentValue(ValueProperty, At(index));
        }
        finally { writing = false; }
        visualOnly = true;
        Animate(Motion.Snapping);
        return true;
    }

    private void Scroll(object? sender, PointerWheelEventArgs e)
    {
        double delta = e.Delta.Y != 0 ? e.Delta.Y : e.Delta.X;
        if (delta != 0)
            e.Handled = SelectStep(Math.Round(PhaseOf(Value)) + Math.Sign(delta));
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        double current = Math.Round(PhaseOf(Value));
        e.Handled = e.Key switch
        {
            Key.Left => SelectStep(current - 1),
            Key.Right => SelectStep(current + 1),
            Key.Home => SelectStep(0),
            Key.End => SelectStep(Last),
            _ => e.Handled
        };
    }
}

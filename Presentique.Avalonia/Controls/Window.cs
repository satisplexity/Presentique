using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Chrome;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Presentique.Avalonia.Animations;
using Presentique.Avalonia.Platform.Windows;
using AvaloniaControls = Avalonia.Controls;
namespace Presentique.Avalonia.Controls;

public class Window : AvaloniaControls.Window
{
    public global::Avalonia.Collections.AvaloniaList<Overlay> Overlays { get; } = [];
    private OverlayHost? overlayHost;
    private readonly WindowAnimator animator;
    private WindowsWindowChrome? chrome;

    static Window()
    {
        WindowDecorationsProperty.OverrideDefaultValue<Window>(
            OperatingSystem.IsWindows()
            ? WindowDecorations.None
            : WindowDecorations.None);

        if (OperatingSystem.IsWindows())
        {
            TransparencyLevelHintProperty.OverrideDefaultValue<Window>([WindowTransparencyLevel.Transparent]);
        }
    }

    public Window()
    {
        animator = new WindowAnimator(this);
        AddHandler(Button.ClickEvent, OnCaptionButtonClick);
    }

    public static readonly StyledProperty<bool> IsWindowAnimationEnabledProperty =
        AvaloniaProperty.Register<Window, bool>(nameof(IsWindowAnimationEnabled), true);

    public static readonly StyledProperty<TimeSpan> WindowAnimationDelayProperty =
        AvaloniaProperty.Register<Window, TimeSpan>(nameof(WindowAnimationDelay),
            TimeSpan.FromMilliseconds(100), validate: value => value >= TimeSpan.Zero);

    public static readonly StyledProperty<TimeSpan> WindowAnimationDurationProperty =
        AvaloniaProperty.Register<Window, TimeSpan>(nameof(WindowAnimationDuration),
            TimeSpan.FromMilliseconds(400), validate: value => value >= TimeSpan.Zero);

    public bool IsWindowAnimationEnabled
    {
        get => GetValue(IsWindowAnimationEnabledProperty);
        set => SetValue(IsWindowAnimationEnabledProperty, value);
    }

    public TimeSpan WindowAnimationDelay
    {
        get => GetValue(WindowAnimationDelayProperty);
        set => SetValue(WindowAnimationDelayProperty, value);
    }

    public TimeSpan WindowAnimationDuration
    {
        get => GetValue(WindowAnimationDurationProperty);
        set => SetValue(WindowAnimationDurationProperty, value);
    }

    internal Control? AnimationSurface
    {
        get; private set;
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        animator.Cancel();
        overlayHost?.UseCollection([]);
        base.OnApplyTemplate(e);
        overlayHost = e.NameScope.Find<OverlayHost>("PART_OverlayHost");
        overlayHost?.UseCollection(Overlays);
        AnimationSurface = e.NameScope.Find<Control>("PART_AnimationSurface");
    }

    protected override void OnOpened(EventArgs e)
    {
        if (chrome == null && WindowsWindowInterop.Handle(this) is var handle && handle != 0)
            chrome = new WindowsWindowChrome(this, handle);
        animator.Attach();
        base.OnOpened(e);
    }

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        animator.Cancel();
        base.OnClosing(e);
    }

    protected override void OnClosed(EventArgs e)
    {
        chrome?.Dispose();
        chrome = null;
        animator.Detach();
        overlayHost?.UseCollection([]);
        overlayHost = null;
        base.OnClosed(e);
    }

    private void OnCaptionButtonClick(object? sender, RoutedEventArgs e)
    {
        if (e.Source is Button button && button.TemplatedParent == this)
        {
            e.Handled = animator.Request(WindowDecorationProperties.GetElementRole(button));
        }
    }

    protected override Type StyleKeyOverride => typeof(Window);

    public static readonly StyledProperty<double> CornerSmoothingProperty =
        AvaloniaProperty.Register<Window, double>(nameof(CornerSmoothing), 2);

    public double CornerSmoothing
    {
        get => GetValue(CornerSmoothingProperty);
        set => SetValue(CornerSmoothingProperty, value);
    }

    public static readonly StyledProperty<double> DepthProperty =
        AvaloniaProperty.Register<Window, double>(nameof(Depth), 1);

    public double Depth
    {
        get => GetValue(DepthProperty);
        set => SetValue(DepthProperty, value);
    }

    public static readonly StyledProperty<double> LightStrengthProperty =
        AvaloniaProperty.Register<Window, double>(nameof(LightStrength), 1);

    public double LightStrength
    {
        get => GetValue(LightStrengthProperty);
        set => SetValue(LightStrengthProperty, value);
    }

    public static readonly StyledProperty<double> LightAngleProperty =
        AvaloniaProperty.Register<Window, double>(nameof(LightAngle), 45);

    public double LightAngle
    {
        get => GetValue(LightAngleProperty);
        set => SetValue(LightAngleProperty, value);
    }
}

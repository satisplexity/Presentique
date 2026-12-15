using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Media;
using Presentique.Avalonia.Animations;
namespace Presentique.Avalonia.Controls;

[PseudoClasses(":has-title")]
public class TextBox : global::Avalonia.Controls.TextBox
{
    public static readonly StyledProperty<TextAnimationType> TextAnimationProperty =
        AvaloniaProperty.Register<TextBox, TextAnimationType>(nameof(TextAnimation), TextAnimationType.FadeRise);

    public TextAnimationType TextAnimation
    {
        get => GetValue(TextAnimationProperty);
        set => SetValue(TextAnimationProperty, value);
    }

    public static readonly StyledProperty<TimeSpan> TextAnimationDurationProperty =
        AvaloniaProperty.Register<TextBox, TimeSpan>(nameof(TextAnimationDuration), TimeSpan.FromMilliseconds(120), validate: value => value >= TimeSpan.Zero);

    public TimeSpan TextAnimationDuration
    {
        get => GetValue(TextAnimationDurationProperty);
        set => SetValue(TextAnimationDurationProperty, value);
    }

    public static readonly StyledProperty<Easing> TextAnimationEasingProperty =
        AvaloniaProperty.Register<TextBox, Easing>(nameof(TextAnimationEasing), new CubicEaseOut(), validate: value => value is not null);

    public Easing TextAnimationEasing
    {
        get => GetValue(TextAnimationEasingProperty);
        set => SetValue(TextAnimationEasingProperty, value);
    }

    public static readonly StyledProperty<bool> AnimateCaretProperty =
        AvaloniaProperty.Register<TextBox, bool>(nameof(AnimateCaret), true);

    public bool AnimateCaret
    {
        get => GetValue(AnimateCaretProperty);
        set => SetValue(AnimateCaretProperty, value);
    }

    public static readonly StyledProperty<TimeSpan> CaretAnimationDurationProperty =
        AvaloniaProperty.Register<TextBox, TimeSpan>(nameof(CaretAnimationDuration), TimeSpan.FromMilliseconds(80), validate: value => value >= TimeSpan.Zero);

    public TimeSpan CaretAnimationDuration
    {
        get => GetValue(CaretAnimationDurationProperty);
        set => SetValue(CaretAnimationDurationProperty, value);
    }

    public static readonly StyledProperty<bool> AnimateWatermarkProperty =
        AvaloniaProperty.Register<TextBox, bool>(nameof(AnimateWatermark), true);

    public bool AnimateWatermark
    {
        get => GetValue(AnimateWatermarkProperty);
        set => SetValue(AnimateWatermarkProperty, value);
    }

    public static readonly StyledProperty<TimeSpan> WatermarkAnimationDurationProperty =
        AvaloniaProperty.Register<TextBox, TimeSpan>(nameof(WatermarkAnimationDuration), TimeSpan.FromMilliseconds(150), validate: value => value >= TimeSpan.Zero);

    public TimeSpan WatermarkAnimationDuration
    {
        get => GetValue(WatermarkAnimationDurationProperty);
        set => SetValue(WatermarkAnimationDurationProperty, value);
    }

    private AnimatedTextPresenter? presenter;
    private Button? clearButton;
    private TextBlock? watermark;
    private Canvas? watermarkLayer;

    public TextBox()
    {
        PastingFromClipboard += (_, _) => presenter?.PrepareEdit();
        CuttingToClipboard += (_, _) => presenter?.PrepareEdit();
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        if (clearButton != null)
        {
            clearButton.Click -= ClearClicked;
        }

        base.OnApplyTemplate(e);
        clearButton = e.NameScope.Find<Button>("PART_ClearButton");
        if (clearButton != null)
        {
            clearButton.Click += ClearClicked;
        }

        presenter = e.NameScope.Find<AnimatedTextPresenter>("PART_TextPresenter");
        watermark = e.NameScope.Find<TextBlock>("Placeholder");
        watermarkLayer = e.NameScope.Find<Canvas>("WatermarkLayer");
        UpdateWatermarkTransition();
    }

    private void ClearClicked(object? sender, global::Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (!IsEffectivelyEnabled || IsReadOnly || string.IsNullOrEmpty(Text))
            return;
        presenter?.PrepareEdit();
        Clear();
        CaretIndex = 0;
        Focus();
        e.Handled = true;
    }

    private void ClipFadingWatermark(object? sender, EventArgs e)
    {
        LayoutUpdated -= ClipFadingWatermark;
        if (watermarkLayer == null || presenter == null || string.IsNullOrEmpty(Text))
        {
            return;
        }
        // Exclude the occupied cells from the fading hint, including during slow demo transitions.
        var visible = new Rect(watermarkLayer.Bounds.Size);
        if (Text.Length > GlyphScene.MaxTextLength || PasswordChar != default ||
            presenter.TranslatePoint(default, watermarkLayer) is not { } origin)
        {
            watermarkLayer.Clip = new RectangleGeometry(default);
            return;
        }
        var mask = new GeometryGroup { FillRule = FillRule.EvenOdd };
        mask.Children.Add(new RectangleGeometry(visible));
        foreach (var cell in presenter.TextLayout.HitTestTextRange(0, Text.Length))
        {
            var overlap = visible.Intersect(cell.Translate(new Vector(origin.X, origin.Y)));
            if (overlap.Width > 0 && overlap.Height > 0)
            {
                mask.Children.Add(new RectangleGeometry(overlap));
            }
        }
        watermarkLayer.Clip = mask;
    }

    private void UpdateWatermarkTransition()
    {
        if (watermark != null)
            watermark.Transitions = AnimateWatermark && WatermarkAnimationDuration > TimeSpan.Zero
                ? new Transitions { new DoubleTransition { Property = OpacityProperty,
                    Duration = WatermarkAnimationDuration, Easing = new CubicEaseInOut() } }
                : null;
    }

    protected override void OnTextInput(TextInputEventArgs e)
    {
        presenter?.EndPointerNavigation();
        presenter?.PrepareEdit();
        base.OnTextInput(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        presenter?.EndPointerNavigation();
        if (e.Key is Key.Back or Key.Delete or Key.Enter or Key.Tab ||
            (e.KeyModifiers != KeyModifiers.None && e.Key is Key.Z or Key.Y))
            presenter?.PrepareEdit(e.Key == Key.Back);
        base.OnKeyDown(e);
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        presenter?.BeginPointerNavigation();
        base.OnPointerPressed(e);
    }

    public static readonly StyledProperty<string?> TitleProperty =
        AvaloniaProperty.Register<TextBox, string?>(nameof(Title));

    public string? Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == TextProperty && watermarkLayer != null)
        {
            LayoutUpdated -= ClipFadingWatermark;
            if (string.IsNullOrEmpty(Text))
                watermarkLayer.Clip = null;
            else if (AnimateWatermark && watermark != null && (watermark.Opacity > 0 || string.IsNullOrEmpty(change.OldValue as string)))
                LayoutUpdated += ClipFadingWatermark;
        }
        if (change.Property == AnimateWatermarkProperty || change.Property == WatermarkAnimationDurationProperty)
            UpdateWatermarkTransition();
        if (change.Property == TextAnimationProperty || change.Property == TextAnimationDurationProperty)
            presenter?.ResetText();
        if (change.Property == AnimateCaretProperty || change.Property == CaretAnimationDurationProperty)
            presenter?.StopCaret();
        if (change.Property == IsFocusedProperty || change.Property == IsEffectivelyEnabledProperty || change.Property == IsReadOnlyProperty)
            presenter?.ResetAnimations();
        if (change.Property == TitleProperty)
            PseudoClasses.Set(":has-title", !string.IsNullOrWhiteSpace(Title));
    }
}

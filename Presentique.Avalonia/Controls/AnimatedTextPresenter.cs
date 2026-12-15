using System.Diagnostics;
using Avalonia;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Media;
using Avalonia.VisualTree;
using Presentique.Avalonia.Animations;
namespace Presentique.Avalonia.Controls;

public sealed class AnimatedTextPresenter : TextPresenter
{
    public static readonly StyledProperty<IBrush?> InkProperty =
        AvaloniaProperty.Register<AnimatedTextPresenter, IBrush?>(nameof(Ink));
    public IBrush? Ink
    {
        get => GetValue(InkProperty);
        set => SetValue(InkProperty, value);
    }

    private readonly SolidColorBrush nativeInk = new();
    private readonly EffectLayer layer;
    private static readonly CubicEaseOut EaseOut = new();
    private static double Now => Stopwatch.GetTimestamp() * (1000d / Stopwatch.Frequency);
    private TextBox? Editor => TemplatedParent as TextBox;
    private bool Safe => Editor is { IsFocused: true, IsEffectivelyEnabled: true, IsReadOnly: false }
        && PasswordChar == default && string.IsNullOrEmpty(PreeditText) && FlowDirection == FlowDirection.LeftToRight;
    private bool framePending;
    private Action<TimeSpan>? frameCallback;
    private GlyphScene? prepared, previous;
    private int anchor;
    private double preparedAt;
    private string? expectedText;
    private Dictionary<int, ClusterMotion> effects = new();
    private readonly List<Batch> batches = new();
    private readonly BlurEffect blur = new();
    private Rect lastCaret;
    private Point caretFrom;
    private Motion caretMotion;
    private IDisposable? caretOverride;

    private readonly record struct ClusterMotion(Motion Entry, Motion Move, Vector Offset);
    private sealed record Batch(GlyphRun Glyphs, Rect Bounds, ClusterMotion Motion, Motion Exit = default);

    public AnimatedTextPresenter()
    {
        layer = new EffectLayer(this) { IsHitTestVisible = false, Focusable = false, Opacity = 0 };
        VisualChildren.Add(layer);
        CaretBoundsChanged += (_, _) => UpdateCaret();
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        Size size = base.ArrangeOverride(finalSize);
        layer.Arrange(new Rect(size));
        return size;
    }

    internal void PrepareEdit(bool backspace = false)
    {
        prepared = null;
        if (!Safe || Editor is not { TextAnimation: not TextAnimationType.None } editor ||
            editor.TextAnimationDuration == TimeSpan.Zero || Ink is not ISolidColorBrush ||
            (Text?.Length ?? 0) > GlyphScene.MaxTextLength)
        {
            return;
        }

        prepared = GlyphScene.Capture(TextLayout, Text ?? "");
        if (previous != null)
        {
            ApplyPending(prepared, Now);
        }

        anchor = Math.Min(editor.SelectionStart, editor.SelectionEnd);
        if (backspace && editor.SelectionStart == editor.SelectionEnd)
        {
            anchor = Math.Max(0, anchor - 1);
        }

        preparedAt = Now;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        bool composing = !string.IsNullOrEmpty(PreeditText);
        base.OnPropertyChanged(change);
        if (layer is null)
        {
            return;
        }

        if (change.Property == InkProperty)
        {
            if (change.OldValue is SolidColorBrush old)
            {
                old.PropertyChanged -= InkChanged;
            }

            if (this.IsAttachedToVisualTree() && Ink is SolidColorBrush brush)
            {
                brush.PropertyChanged += InkChanged;
            }

            if (Ink is not ISolidColorBrush)
            {
                ResetText();
            }

            SetCurrentValue(TextBlock.ForegroundProperty, Ink is ISolidColorBrush ? nativeInk : Ink);
            SyncInk();
            if (batches.Count > 0)
            {
                layer.InvalidateVisual();
            }
        }
        else if (change.Property == TextProperty)
        {
            GlyphScene? before = prepared;
            prepared = null;

            if (Safe
                && !composing
                && before != null
                && before.Text == (change.OldValue as string ?? "")
                &&
                Now - preparedAt < 1000 && (Text?.Length ?? 0) <= GlyphScene.MaxTextLength)
            {
                previous = before;
                expectedText = Text ?? "";

                Schedule();
            }
            else
            {
                ResetText();
            }
        }
        else if (change.Property == PreeditTextProperty || change.Property == PasswordCharProperty ||
                 change.Property == FlowDirectionProperty || change.Property == TextBlock.FontSizeProperty ||
                 change.Property == TextBlock.FontFamilyProperty || change.Property == TextWrappingProperty ||
                 change.Property == TextAlignmentProperty || change.Property == TextBlock.FontStyleProperty ||
                 change.Property == TextBlock.FontWeightProperty || change.Property == LetterSpacingProperty ||
                 change.Property == LineHeightProperty || change.Property == TextBlock.FontFeaturesProperty)
        {
            ResetAnimations();
        }
        else if ((change.Property == SelectionStartProperty || change.Property == SelectionEndProperty) && batches.Count > 0)
        {
            Schedule();
        }
    }

    private void InkChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        SyncInk();
        layer.InvalidateVisual();
    }

    private void SyncInk()
    {
        if (Ink is not ISolidColorBrush brush)
        {
            return;
        }

        nativeInk.Color = brush.Color;
        nativeInk.Opacity = batches.Count == 0 ? brush.Opacity : 0;
        InvalidateVisual();
    }

    private void UpdateCaret()
    {
        Rect current = CursorRectangle;
        double now = Now;
        Point start = caretMotion.Active(now) ? CaretPosition(now) : lastCaret.Position;
        bool canMove = Safe && Editor is { AnimateCaret: true } && SelectionStart == SelectionEnd &&
            lastCaret.Height > 0 && current.Position != lastCaret.Position && !pointerNavigation;
        lastCaret = current;
        if (!canMove)
        {
            StopCaret();
            return;
        }
        caretFrom = start;
        caretMotion = new(now, Editor!.CaretAnimationDuration.TotalMilliseconds);
        if (!caretMotion.Active(now))
        {
            StopCaret();
            return;
        }
        caretOverride ??= SetValue(CaretBrushProperty, Brushes.Transparent, global::Avalonia.Data.BindingPriority.Animation);
        layer.Opacity = 1;
        Schedule();
    }

    private bool pointerNavigation;
    internal void BeginPointerNavigation()
    {
        pointerNavigation = true;
        StopCaret();
    }

    internal void EndPointerNavigation() => pointerNavigation = false;

    private Point CaretPosition(double now) =>
        caretFrom + (lastCaret.Position - caretFrom) * EaseOut.Ease(caretMotion.Progress(now));

    internal void StopCaret()
    {
        if (caretOverride == null)
        {
            return;
        }

        caretMotion = default;
        caretOverride?.Dispose();
        caretOverride = null;
        if (batches.Count == 0)
        {
            layer.Opacity = 0;
        }

        layer.InvalidateVisual();
    }

    private void Schedule()
    {
        if (framePending || frameCallback == null || TopLevel.GetTopLevel(this) is not { } root)
            return;
        framePending = true;
        root.RequestAnimationFrame(frameCallback);
    }

    private void Frame(TimeSpan _)
    {
        framePending = false;
        if (!Safe || SelectionStart != SelectionEnd || !this.IsAttachedToVisualTree())
        {
            ResetAnimations();
            return;
        }
        double now = Now;
        if (previous != null)
        {
            var text = Text ?? "";
            ApplyPending(GlyphScene.Capture(TextLayout, text), now);
        }
        if (!caretMotion.Active(now) && caretOverride != null)
            StopCaret();
        if (batches.Count > 0 && !batches.Exists(b => b.Motion.Entry.Active(now) ||
            b.Motion.Move.Active(now) || b.Exit.Active(now)))
            ClearText();
        layer.InvalidateVisual();
        if (batches.Count > 0 || caretOverride != null)
            Schedule();
    }

    private void ApplyPending(GlyphScene? after, double now)
    {
        if (previous is { } before && after != null && after.Text == expectedText && TextLayout.Height <= Bounds.Height + 1)
            Build(before, after, now);
        else
            ClearText();
        previous = null;
        expectedText = null;
    }

    private void Build(GlyphScene before, GlyphScene after, double now)
    {
        var edit = TextEdit.Between(before.Text, after.Text, anchor);
        var next = new Dictionary<int, ClusterMotion>();
        foreach (var c in after.Clusters)
        {
            int? index = edit.PreviousIndex(c.Start, c.End);
            ClusterMotion effect = default;
            if (index is int old && before.ByStart.TryGetValue(old, out var prior) &&
                prior.End - prior.Start == c.End - c.Start)
            {
                effects.TryGetValue(old, out effect);
                if (prior.Baseline.Y != c.Baseline.Y)
                    effect = effect with
                    {
                        Move = default
                    };
                else if (prior.Baseline.X != c.Baseline.X)
                {
                    var offset = prior.Baseline - c.Baseline + effect.Offset * (1 - EaseOut.Ease(effect.Move.Progress(now)));
                    effect = effect with
                    {
                        Move = new(now, 100),
                        Offset = offset
                    };
                }
            }
            else if (c.Start >= edit.Start && c.End <= edit.Start + edit.Added)
                effect = new(new(preparedAt, Editor!.TextAnimationDuration.TotalMilliseconds), default, default);
            if (effect.Entry.Active(now) || effect.Move.Active(now))
                next[c.Start] = effect;
        }

        // Bound both the per-frame draw count and the cost of large pastes.
        if (next.Count > 64)
        {
            ClearText();
            return;
        }
        DisposeBatches();
        effects = next;
        for (int i = 0; i < after.Clusters.Count;)
        {
            var first = after.Clusters[i++];
            var last = first;
            effects.TryGetValue(first.Start, out var effect);
            while (i < after.Clusters.Count && after.Clusters[i].Run == first.Run &&
                   effects.GetValueOrDefault(after.Clusters[i].Start) == effect &&
                   !(effect.Entry.Active(now) && Editor!.TextAnimation == TextAnimationType.Scale))
                last = after.Clusters[i++];
            batches.Add(new(GlyphScene.Slice(first, last, after.Text), first.Cell.Union(last.Cell), effect));
        }
        // Only retain vacated cells: a ghost must never cover surviving text.
        if (edit.Removed is > 0 and <= 64)
        {
            foreach (var c in before.Clusters)
            {
                if (c.Start < edit.Start || c.End > edit.Start + edit.Removed ||
                    after.Clusters.Exists(other => CoversInk(other.Cell, c.Cell)))
                    continue;
                batches.Add(new(GlyphScene.Slice(c, c, before.Text), c.Cell, default, new(now, 80)));
            }
        }
        layer.Opacity = batches.Count != 0 || caretOverride != null ? 1 : 0;
        SyncInk();
    }

    private static bool CoversInk(Rect survivor, Rect removed)
    {
        var overlap = survivor.Intersect(removed);
        return overlap.Width > .01 && overlap.Height > .01;
    }

    private void Draw(DrawingContext dc)
    {
        if (!Safe || SelectionStart != SelectionEnd || Editor is not { } editor)
            return;
        double now = Now;
        foreach (var b in batches)
        {
            var effect = b.Motion;
            double remaining = 1 - editor.TextAnimationEasing.Ease(effect.Entry.Progress(now));
            var offset = effect.Offset * (1 - EaseOut.Ease(effect.Move.Progress(now)));
            var mode = editor.TextAnimation;
            double opacity = mode is TextAnimationType.Fade or TextAnimationType.Blur or TextAnimationType.FadeRise
                ? Math.Clamp(1 - remaining, 0, 1) : 1;
            if (b.Exit.Duration > 0)
                opacity *= 1 - EaseOut.Ease(b.Exit.Progress(now));
            if (mode == TextAnimationType.Rise)
                offset += new Vector(0, 3 * remaining);
            if (mode == TextAnimationType.FadeRise)
                offset += new Vector(0, 2 * remaining);
            if (mode == TextAnimationType.Slide)
                offset += new Vector(-3 * remaining, 0);
            var transform = Matrix.CreateTranslation(offset);
            if (mode == TextAnimationType.Scale && remaining != 0)
            {
                var center = b.Bounds.Center;
                transform = Matrix.CreateTranslation(-center.X, -center.Y) * Matrix.CreateScale(1 - .2 * remaining, 1 - .2 * remaining) *
                    Matrix.CreateTranslation(center.X, center.Y) * transform;
            }
            using var move = dc.PushTransform(transform);
            using var alpha = dc.PushOpacity(opacity);
            if (mode == TextAnimationType.Blur && remaining > 0)
            {
                blur.Radius = 4 * Math.Clamp(remaining, 0, 1);
                using var soften = dc.PushEffect(blur, b.Bounds.Inflate(4));
                dc.DrawGlyphRun(Ink, b.Glyphs);
            }
            else
                dc.DrawGlyphRun(Ink, b.Glyphs);
        }
        if (caretOverride != null)
        {
            var position = CaretPosition(now);
            var x = Math.Clamp(position.X, 0, Math.Max(0, Bounds.Width - 1)) + .5;
            dc.DrawLine(new Pen(editor.CaretBrush ?? Ink, 1), new Point(x, position.Y),
                new Point(x, position.Y + lastCaret.Height));
        }
    }

    private void DisposeBatches()
    {
        foreach (var b in batches)
            b.Glyphs.Dispose();
        batches.Clear();
    }

    private void ClearText()
    {
        if (batches.Count == 0 && effects.Count == 0)
            return;
        DisposeBatches();
        effects.Clear();
        if (caretOverride == null)
            layer.Opacity = 0;
        SyncInk();
        layer.InvalidateVisual();
    }

    internal void ResetText()
    {
        prepared = previous = null;
        expectedText = null;
        ClearText();
    }

    internal void ResetAnimations()
    {
        ResetText();
        StopCaret();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        // A callback queued on a closing window may outlive this attachment.
        var target = new WeakReference<AnimatedTextPresenter>(this);
        Action<TimeSpan>? callback = null;
        callback = time =>
        {
            if (target.TryGetTarget(out var presenter) && presenter.frameCallback == callback)
                presenter.Frame(time);
        };
        frameCallback = callback;
        if (Ink is SolidColorBrush brush)
        {
            brush.PropertyChanged -= InkChanged;
            brush.PropertyChanged += InkChanged;
            SyncInk();
        }
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        ResetAnimations();
        frameCallback = null;
        framePending = false;
        if (Ink is SolidColorBrush brush)
            brush.PropertyChanged -= InkChanged;
        lastCaret = default;
        base.OnDetachedFromVisualTree(e);
    }

    private sealed class EffectLayer(AnimatedTextPresenter presenter) : Control
    {
        public override void Render(DrawingContext context) => presenter.Draw(context);
    }
}

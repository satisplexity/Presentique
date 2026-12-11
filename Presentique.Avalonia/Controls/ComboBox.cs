using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace Presentique.Avalonia.Controls;

public class ComboBox : global::Avalonia.Controls.ComboBox
{
    public static readonly StyledProperty<string?> TitleProperty = TextBox.TitleProperty.AddOwner<ComboBox>();

    public string? Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    private ContentPresenter? selection;
    private Button? toggle;
    private Popup? popup;
    private DispatcherOperation? pendingReveal;
    private IDisposable? hiddenUntilPositioned;
    private CancellationTokenSource? selectionMotion;
    private CancellationTokenSource? popupMotion;
    private static readonly Animation RevealSelection = Reveal(3, 1, 150);
    private static readonly Animation RevealBelow = Reveal(-4, .96, 200);
    private static readonly Animation RevealAbove = Reveal(4, .96, 200);

    private static Animation Reveal(double offset, double scale, int milliseconds)
    {
        KeyFrame Frame(double cue, double y, double scaleY) => new()
        {
            Cue = new Cue(cue),
            Setters = { new Setter(OpacityProperty, cue), new Setter(TranslateTransform.YProperty, y),
                new Setter(ScaleTransform.ScaleYProperty, scaleY) }
        };
        return new Animation
        {
            Duration = TimeSpan.FromMilliseconds(milliseconds),
            Easing = new CubicEaseOut(),
            Children = { Frame(0, offset, scale), Frame(1, 0, 1) }
        };
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        if (popup != null)
        {
            popup.Opened -= PopupOpened;
            popup.Closed -= PopupClosed;
        }
        StopPopupReveal();
        Stop(ref selectionMotion);
        if (toggle != null)
        {
            toggle.Click -= ToggleClicked;
            toggle.PropertyChanged -= TogglePropertyChanged;
        }
        base.OnApplyTemplate(e);
        selection = e.NameScope.Find<ContentPresenter>("SelectionPresenter");
        toggle = e.NameScope.Find<Button>("DropDownButton");
        PseudoClasses.Set(":toggle-pressed", false);
        if (toggle != null)
        {
            toggle.Click += ToggleClicked;
            toggle.PropertyChanged += TogglePropertyChanged;
        }
        popup = e.NameScope.Find<Popup>("PART_Popup");
        if (popup != null)
        {
            popup.Opened += PopupOpened;
            popup.Closed += PopupClosed;
        }
    }

    private void ToggleClicked(object? sender, RoutedEventArgs e)
    {
        Focus();
        SetCurrentValue(IsDropDownOpenProperty, !IsDropDownOpen);
        e.Handled = true;
    }

    private void TogglePropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == Button.IsPressedProperty)
            PseudoClasses.Set(":toggle-pressed", toggle?.IsPressed == true);
    }

    private void PopupOpened(object? sender, EventArgs e)
    {
        if (popup?.Child is not ReliefSurface { Name: "PopupSurface" } panel || popup.PlacementTarget is not Control anchor)
            return;

        // Overlay hosts can still be at the origin during Opened. Read the actual
        // position after the first arrange, before revealing the panel.
        hiddenUntilPositioned = panel.SetValue(OpacityProperty, 0d, BindingPriority.Animation);
        pendingReveal = Dispatcher.UIThread.InvokeAsync(() =>
        {
            pendingReveal = null;
            hiddenUntilPositioned?.Dispose();
            hiddenUntilPositioned = null;
            bool above = panel.PointToScreen(default).Y < anchor.PointToScreen(default).Y;
            panel.RenderTransformOrigin = new RelativePoint(.5, above ? 1 : 0, RelativeUnit.Relative);
            Play(ref popupMotion, panel, above ? RevealAbove : RevealBelow);
        }, DispatcherPriority.Loaded);
    }

    private void PopupClosed(object? sender, EventArgs e) => StopPopupReveal();

    private void StopPopupReveal()
    {
        pendingReveal?.Abort();
        pendingReveal = null;
        hiddenUntilPositioned?.Dispose();
        hiddenUntilPositioned = null;
        Stop(ref popupMotion);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == SelectedItemProperty && selection != null)
        {
            Stop(ref selectionMotion);
            if (SelectedIndex >= 0 && !IsEditable && this.IsAttachedToVisualTree())
                Play(ref selectionMotion, selection, RevealSelection);
        }
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        Stop(ref selectionMotion);
        StopPopupReveal();
        base.OnDetachedFromVisualTree(e);
    }

    private static void Play(ref CancellationTokenSource? source, Control target, Animation animation)
    {
        Stop(ref source);
        source = new CancellationTokenSource();
        _ = animation.RunAsync(target, source.Token);
    }

    private static void Stop(ref CancellationTokenSource? source)
    {
        source?.Cancel();
        source?.Dispose();
        source = null;
    }
}

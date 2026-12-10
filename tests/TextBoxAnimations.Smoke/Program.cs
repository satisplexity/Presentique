using Avalonia;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using SkiaSharp;
using Presentique.Avalonia.Animations;
using Presentique.Avalonia.Controls;
using Presentique.Avalonia.Demo.Views;
using Editor = Presentique.Avalonia.Controls.TextBox;

static void Check(bool success, string message)
{
    if (!success) throw new InvalidOperationException(message);
    Console.WriteLine("PASS " + message);
}

foreach (var (oldText, newText, anchor, expected) in new[]
{
    ("aa", "aaa", 0, new TextEdit(0, 0, 1)),
    ("aa", "aaa", 1, new TextEdit(1, 0, 1)),
    ("aa", "aaa", 2, new TextEdit(2, 0, 1)),
    ("abc", "ac", 2, new TextEdit(1, 1, 0)),
    ("abcd", "a👩‍💻d", 1, new TextEdit(1, 2, "👩‍💻".Length)),
    ("ab", "a\nb", 1, new TextEdit(1, 0, 1))
})
    Check(TextEdit.Between(oldText, newText, anchor) == expected, $"edit {expected}");

var replacement = new TextEdit(2, 3, 1);
Check(replacement.PreviousIndex(0, 2) == 0 && replacement.PreviousIndex(2, 3) == null &&
      replacement.PreviousIndex(3, 4) == 5, "retained cluster offsets after replacement");
var first = new Motion(0, 120);
var second = new Motion(50, 120);
Check(!first.Active(120) && second.Active(120) && second.Progress(170) == 1, "independent entry clocks");

AppBuilder.Configure<Presentique.Avalonia.Demo.App>().UseSkia().UseHarfBuzz()
    .UseHeadless(new() { UseHeadlessDrawing = false }).SetupWithoutStarting();
var source = new Editor { Text = "seed" };
var box = new Editor { AcceptsReturn = true, TextAnimationDuration = TimeSpan.FromMilliseconds(600),
    PlaceholderText = "Hint", WatermarkAnimationDuration = TimeSpan.FromMilliseconds(350) };
box.Bind(Editor.TextProperty, new Binding(nameof(Editor.Text)) { Source = source, Mode = BindingMode.TwoWay });
var win = new global::Avalonia.Controls.Window { Width = 480, Height = 520,
    Content = new StackPanel { Children = { box, new TextBoxAnimations() } } };
win.Show();
void Pump(int milliseconds)
{
    var clock = System.Diagnostics.Stopwatch.StartNew();
    do { Dispatcher.UIThread.RunJobs(); using var frame = win.CaptureRenderedFrame(); Thread.Sleep(4); }
    while (clock.ElapsedMilliseconds < milliseconds);
}
Pump(60);
var presenter = box.GetVisualDescendants().OfType<AnimatedTextPresenter>().Single();
SKBitmap Capture()
{
    using var image = win.CaptureRenderedFrame()!;
    using var stream = new MemoryStream();
    image.Save(stream, global::Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
    return SKBitmap.Decode(stream.ToArray());
}
bool NativeInk() => ((ISolidColorBrush)presenter.Foreground!).Opacity > 0;
box.Focus();
Check(NativeInk(), "initial text uses native ink");
box.CaretIndex = box.Text!.Length;
Pump(450);
using var original = Capture();
var origin = presenter.TranslatePoint(default, win)!.Value;
box.AnimateCaret = false;
var counter = new CountingEasing();
box.TextAnimationEasing = counter;
win.KeyTextInput("M"); Pump(70);
using var animated = Capture();
int changed = 0;
var unchangedWidth = (int)presenter.TextLayout.HitTestTextPosition(4).X - 2;
for (int x = (int)origin.X; x < (int)origin.X + unchangedWidth; x++)
    for (int y = (int)origin.Y; y < (int)origin.Y + (int)presenter.Bounds.Height; y++)
        if (original.GetPixel(x, y) != animated.GetPixel(x, y)) changed++;
Check(changed <= 2 && unchangedWidth > 10, $"unchanged prefix retains its pixels ({changed} changed)");
Check(counter.Samples > 0, "effect layer renders shaped text");
Pump(700);
int idleSamples = counter.Samples;
Pump(150);
Check(counter.Samples == idleSamples, "idle field stops sampling text animations");
box.AnimateCaret = true;
foreach (var mode in Enum.GetValues<TextAnimationType>())
{
    box.TextAnimation = mode;
    win.KeyTextInput("a");
    Check(box.Text == source.Text && box.CaretIndex == box.Text!.Length, "synchronous editing and binding");
    Pump(35);
    Check(NativeInk() == (mode == TextAnimationType.None), $"presentation mode {mode}");
}
for (int i = 0; i < 8; i++) win.KeyTextInput("b");
win.KeyPressQwerty(PhysicalKey.Backspace, RawInputModifiers.None);
win.KeyReleaseQwerty(PhysicalKey.Backspace, RawInputModifiers.None);
Check(box.Text!.EndsWith("bbbbbbb"), "rapid typing and backspace");
Pump(750);
Check(NativeInk(), "idle restores native rendering");
box.SelectAll();
Check(box.SelectedText == source.Text, "native selection");
win.KeyTextInput("e\u0301👩‍💻");
Check(source.Text == "e\u0301👩‍💻", "grapheme replacement");
box.Undo();
Check(box.Text == source.Text && box.Text != "e\u0301👩‍💻", "native undo");
box.Redo();
Check(box.Text == "e\u0301👩‍💻", "native redo");
box.PasswordChar = '●';
win.KeyTextInput("secret"); Pump(30);
Check(NativeInk(), "password bypasses glyph snapshots");
box.PasswordChar = default;
source.Text = "programmatic"; Pump(30);
Check(box.Text == source.Text && NativeInk(), "programmatic binding updates immediately");
box.IsReadOnly = true; win.KeyTextInput("x");
Check(box.Text == "programmatic", "read-only input");
box.IsReadOnly = false;
box.Text = ""; Pump(450);
var hint = box.GetVisualDescendants().OfType<TextBlock>().Single(x => x.Name == "Placeholder");
Check(hint.Opacity == 1, "empty watermark");
win.KeyTextInput("x"); Pump(40);
Check(hint.Opacity > 0 && hint.Opacity < 1, $"watermark transition ({hint.Opacity})");
Pump(450);
Check(hint.Opacity == 0, "watermark completes");
box.SelectAll(); box.Copy();
Pump(25);
box.CaretIndex = box.Text!.Length;
box.SelectionStart = box.SelectionEnd = box.CaretIndex;
box.Paste(); Pump(50);
Check(box.Text == "xx" && !NativeInk(), "clipboard paste uses native editing and animates");
presenter.PreeditText = "仮";
Pump(30);
Check(box.Text == "xx" && NativeInk(), "preedit suspends glyph effects");
presenter.PreeditText = null;
box.FlowDirection = FlowDirection.RightToLeft;
win.KeyTextInput("שלום"); Pump(30);
Check(NativeInk() && box.Text!.Contains("שלום"), "RTL fallback");
box.FlowDirection = FlowDirection.LeftToRight;
box.Text = "first\nsecond"; box.CaretIndex = box.Text.Length;
win.KeyTextInput("!"); Pump(50);
Check(box.Text.EndsWith("second!") && !NativeInk(), "multiline edit");
box.TextAnimation = TextAnimationType.None;
box.CaretAnimationDuration = TimeSpan.FromMilliseconds(300);
Pump(350);
var oldY = presenter.CursorRectangle.Y;
box.CaretIndex = 0; Pump(30);
Check(presenter.CursorRectangle.Y < oldY && presenter.CaretBrush == Brushes.Transparent,
    "native caret moves to the new line while the visual caret transitions");
box.CaretIndex = 2; Pump(30);
Check(presenter.CaretBrush == Brushes.Transparent, "in-flight caret transition retargets");
Pump(330);
Check(presenter.CaretBrush == box.CaretBrush, "native blinking caret restored");
box.TextAnimation = TextAnimationType.Fade;
box.Text = "abcd"; box.CaretIndex = 4; Pump(350);
var ink = (SolidColorBrush)presenter.Foreground!;
bool sawDeletion = false;
void ObserveDeletion(object? sender, AvaloniaPropertyChangedEventArgs e)
{
    if (e.Property == Brush.OpacityProperty && ink.Opacity == 0) sawDeletion = true;
}
ink.PropertyChanged += ObserveDeletion;
win.KeyPressQwerty(PhysicalKey.Backspace, RawInputModifiers.None);
win.KeyReleaseQwerty(PhysicalKey.Backspace, RawInputModifiers.None);
Pump(140);
ink.PropertyChanged -= ObserveDeletion;
Check(box.Text == "abc" && sawDeletion, "tail deletion leaves a temporary glyph only");
Check(NativeInk(), "deleted glyph expires");
box.TextAnimationDuration = TimeSpan.Zero;
box.CaretIndex = 1;
win.KeyTextInput("!"); Pump(25);
Check(box.Text == "a!bc" && NativeInk(), "zero duration disables entry effects");
box.Text = "";
box.TextAnimationDuration = TimeSpan.FromMilliseconds(120);
win.KeyTextInput(new string('x', 1000)); Pump(40);
Check(NativeInk() && box.Text.Length == 1000, "bounded large insertion");
box.AcceptsReturn = false;
box.Classes.Add("clearButton");
box.Text = "clear me";
Pump(200);
var clear = box.GetVisualDescendants().OfType<Presentique.Avalonia.Controls.Button>().Single(x => x.Name == "PART_ClearButton");
var slot = (Panel)clear.GetVisualParent()!;
Check(clear.Icon != null && clear.Content == null && slot.Opacity == 1 && slot.IsHitTestVisible, "clear icon visible");
var size = box.Bounds.Size;
var click = clear.TranslatePoint(clear.Bounds.Center - clear.Bounds.Position, win)!.Value;
win.MouseMove(click); Pump(200);
win.MouseDown(click, MouseButton.Left);
Check(clear.IsPressed && box.IsFocused, "clear button press retains editor focus");
win.MouseUp(click, MouseButton.Left); Pump(200);
Check(string.IsNullOrEmpty(source.Text) && box.CaretIndex == 0 && box.IsFocused && size == box.Bounds.Size &&
    slot.Opacity == 0 && !slot.IsHitTestVisible, $"clear result text={source.Text} index={box.CaretIndex} focus={box.IsFocused} size={size}/{box.Bounds.Size} opacity={slot.Opacity} hit={slot.IsHitTestVisible}");
box.Text = "locked"; box.IsReadOnly = true; Pump(160);
Check(!slot.IsHitTestVisible && slot.Opacity == 0, "read-only clear button hidden");
box.IsReadOnly = false; box.IsEnabled = false; Pump(160);
Check(!slot.IsHitTestVisible && slot.Opacity == 0, "disabled clear button hidden");
win.Close();

sealed class CountingEasing : Easing
{
    public int Samples { get; private set; }
    public override double Ease(double progress) { Samples++; return progress; }
}

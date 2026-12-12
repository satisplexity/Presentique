using Avalonia.Controls.Primitives;

namespace Presentique.Controls;

internal sealed class ScrollBarTrack : Track
{
    // A standalone bar can change its viewport without resizing its layout slot.
    static ScrollBarTrack() => AffectsArrange<ScrollBarTrack>(ViewportSizeProperty);
}

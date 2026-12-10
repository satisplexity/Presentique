namespace Presentique.Avalonia.Animations;

// Offsets are document offsets. Only whole shaped clusters inside these ranges animate.
internal readonly record struct TextEdit(int Start, int Removed, int Added)
{
    internal static TextEdit Between(string before, string after, int anchor)
    {
        int prefix = 0;
        int common = Math.Min(before.Length, after.Length);
        // Prefer the actual edit location in repeated text ("aaa" -> "aaaa").
        int limit = Math.Clamp(anchor, 0, common);
        while (prefix < limit && before[prefix] == after[prefix])
            prefix++;

        int suffix = 0;
        while (suffix < common - prefix && before[^(suffix + 1)] == after[^(suffix + 1)])
            suffix++;

        while (prefix < common - suffix && before[prefix] == after[prefix])
            prefix++;

        return new(prefix, before.Length - prefix - suffix, after.Length - prefix - suffix);
    }

    internal int? PreviousIndex(int start, int end)
    {
        if (end <= Start) return start;
        if (start >= Start + Added) return start + Removed - Added;
        return null;
    }
}

internal readonly record struct Motion(double Start, double Duration)
{
    internal double Progress(double time) => Duration <= 0 ? 1 : Math.Clamp((time - Start) / Duration, 0, 1);
    internal bool Active(double time) => Progress(time) < 1;
}

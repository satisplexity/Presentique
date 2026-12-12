using Avalonia.Media.TextFormatting;
using System.Globalization;
using Avalonia.Media;
using Avalonia;

namespace Presentique.Avalonia.Animations;

internal sealed class GlyphScene
{
    internal const int MaxTextLength = 512;
    internal const int MaxClusters = 192;

    internal sealed record Run(
        GlyphTypeface Face,
        double Size,
        GlyphInfo[] Glyphs);
    
    internal readonly record struct Cluster(
        int Start,
        int End,
        Run Run,
        int First,
        int Count,
        Point Baseline,
        Rect Cell);

    internal List<Cluster> Clusters { get; } = [];
    internal Dictionary<int, Cluster> ByStart { get; } = [];
    internal string Text { get; }
    private GlyphScene(string text)
    {
        Text = text;
    }

    internal static GlyphScene? Capture(TextLayout layout, string text)
    {
        if (text.Length > MaxTextLength || layout.TextLines.Count > 24)
        {
            return null;
        }

        var scene = new GlyphScene(text);
        
        if (text.Length == 0)
        {
            return scene;
        }

        int[] graphemes = StringInfo.ParseCombiningCharacters(text);
        
        if (graphemes.Length > MaxClusters)
        {
            return null;
        }

        double top = 0;
        
        foreach (TextLine line in layout.TextLines)
        {
            double x = line.Start;
            int index = line.FirstTextSourceIndex;
            
            foreach (TextRun item in line.TextRuns)
            {
                if (item is ShapedTextRun shaped)
                {
                    GlyphRun glyphs = shaped.GlyphRun;
                    
                    if (!glyphs.IsLeftToRight || glyphs.BiDiLevel != 0)
                    {
                        return null;
                    }

                    GlyphInfo[] info = glyphs.GlyphInfos.ToArray();
                    
                    var run = new Run(glyphs.GlyphTypeface, glyphs.FontRenderingEmSize, info);
                    
                    for (int first = 0; first < info.Length;)
                    {
                        int start = index + info[first].GlyphCluster - info[0].GlyphCluster;
                        int next = first;
                        
                        double advance = 0;
                        
                        do
                        {
                            advance += info[next++].GlyphAdvance;
                        }
                        while (next < info.Length && info[next].GlyphCluster == info[first].GlyphCluster);

                        int end = next == info.Length 
                            ? index + shaped.Length
                            : index + info[next].GlyphCluster - info[0].GlyphCluster;

                        if (end > text.Length
                            || end <= start 
                            || Array.BinarySearch(graphemes, start) < 0
                            || (end < text.Length && Array.BinarySearch(graphemes, end) < 0))
                        {
                            return null;
                        }

                        var cluster = 
                            new Cluster(
                                start, 
                                end,
                                run, 
                                first, 
                                next - first,
                                glyphs.BaselineOrigin + new Point(x, top + line.Baseline - shaped.Baseline),
                                new Rect(x, top, advance, line.Height));

                        scene.Clusters.Add(cluster);
                        scene.ByStart.Add(start, cluster);

                        x += advance;
                        first = next;
                    }
                }
                else if (item is not TextEndOfLine)
                {
                    return null;
                }

                index += item.Length;
            }

            top += line.Height;
        }

        return scene;
    }

    internal static GlyphRun Slice(Cluster first, Cluster last, string text)
    {
        Run run = first.Run;
        int count = last.First + last.Count - first.First;
        
        return
            new GlyphRun(
                run.Face, 
                run.Size, 
                text.AsMemory(first.Start, last.End - first.Start),
                new ArraySegment<GlyphInfo>(run.Glyphs, first.First, count), 
                first.Baseline);
    }
}

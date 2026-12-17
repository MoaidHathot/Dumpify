using Spectre.Console;
using Spectre.Console.Rendering;

namespace Dumpify;

/// <summary>
/// Renders a label outside the table. Spectre's built-in caption would truncate it
/// to the table width, even when there is room in the output for the whole label.
/// </summary>
internal sealed class LabeledTable(Table table, string label, RendererConfig config) : Renderable
{
    private readonly IRenderable _table = table;
    private readonly LabelPosition _position = config.LabelConfig.Position;
    private readonly LabelAlignment _alignment = config.LabelConfig.Alignment;
    private readonly IRenderable _label = new Text(label, new Style(foreground: config.ColorConfig.LabelValueColor.ToSpectreColor()))
    {
        Overflow = Overflow.Fold,
    };

    protected override Measurement Measure(RenderOptions options, int maxWidth)
    {
        var body = _table.Measure(options, maxWidth);
        var title = _label.Measure(options, maxWidth);
        return new Measurement(body.Min, Math.Max(body.Max, title.Max));
    }

    protected override IEnumerable<Segment> Render(RenderOptions options, int maxWidth)
    {
        // Spectre pads each table line (including its title) to the rendered width.
        // Use that width for alignment without re-rendering or resizing the table.
        var segments = _table.Render(options, maxWidth);
        var body = segments as IReadOnlyList<Segment> ?? segments.ToArray();
        var tableWidth = Segment.CellCount(body.TakeWhile(segment => !segment.IsLineBreak));
        var labelLines = RenderLabel(options, maxWidth, tableWidth);

        if (_position == LabelPosition.Top)
        {
            return labelLines.Concat(body);
        }

        if (body.Count > 0 && !body[body.Count - 1].IsLineBreak)
        {
            return body.Append(Segment.LineBreak).Concat(labelLines);
        }

        return body.Concat(labelLines);
    }

    private IEnumerable<Segment> RenderLabel(RenderOptions options, int maxWidth, int tableWidth)
    {
        foreach (var line in Segment.SplitLines(_label.Render(options, maxWidth)))
        {
            var space = Math.Max(0, tableWidth - line.CellCount());
            var indent = _alignment switch
            {
                LabelAlignment.Left => 0,
                LabelAlignment.Right => space,
                _ => space / 2,
            };

            if (indent > 0)
            {
                yield return Segment.Padding(indent);
            }

            foreach (var segment in line)
            {
                yield return segment;
            }

            yield return Segment.LineBreak;
        }
    }
}

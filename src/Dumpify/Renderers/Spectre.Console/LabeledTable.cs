using Spectre.Console;
using Spectre.Console.Rendering;

namespace Dumpify;

/// <summary>
/// Renders a label outside the table. Spectre's built-in caption would truncate it
/// to the table width, even when there is room in the output for the whole label.
/// </summary>
internal sealed class LabeledTable(Table table, string label, RendererConfig config) : Renderable
{
    private const int RuleInset = 2;
    private const int RuleSpaces = 2; // One space on either side of the label.

    private readonly IRenderable _table = table;
    private readonly LabelPosition _position = config.LabelConfig.Position;
    private readonly LabelAlignment _alignment = config.LabelConfig.Alignment;
    private readonly LabelWidth _width = config.LabelConfig.Width;
    private readonly char? _ruleCharacter = GetRuleCharacter(table, label, config.LabelConfig);
    private readonly Style _ruleStyle = table.BorderStyle ?? Style.Plain;
    private readonly IRenderable _label = new Text(label, new Style(foreground: config.ColorConfig.LabelValueColor.ToSpectreColor()))
    {
        Overflow = config.LabelConfig.Width.Value == LabelWidth.Table ? Overflow.Ellipsis : Overflow.Fold,
    };

    protected override Measurement Measure(RenderOptions options, int maxWidth)
    {
        var body = _table.Measure(options, maxWidth);
        if (_width == LabelWidth.Table)
        {
            return body;
        }

        var title = _label.Measure(options, maxWidth);
        var ruleWidth = GetRuleWidth(title.Max, body.Max, maxWidth);
        return new Measurement(body.Min, Math.Max(Math.Max(body.Max, title.Max), ruleWidth));
    }

    protected override IEnumerable<Segment> Render(RenderOptions options, int maxWidth)
    {
        // Spectre pads each table line (including its title) to the rendered width.
        // Use that width for alignment without re-rendering or resizing the table.
        var segments = _table.Render(options, maxWidth);
        var body = segments as IReadOnlyList<Segment> ?? segments.ToArray();
        var firstLine = body.SkipWhile(segment => segment.IsLineBreak).TakeWhile(segment => !segment.IsLineBreak);
        var tableWidth = Math.Min(maxWidth, Math.Max(1, Segment.CellCount(firstLine)));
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
        var available = _width == LabelWidth.Table ? tableWidth : maxWidth;
        var lines = Segment.SplitLines(_label.Render(options, available));
        foreach (var line in lines)
        {
            var length = line.CellCount();
            var ruleWidth = lines.Count == 1 ? GetRuleWidth(length, tableWidth, maxWidth) : 0;
            if (ruleWidth > 0 && _ruleCharacter is char character)
            {
                // Keep the original Text segments and their colors. Spectre's Rule parses
                // markup and truncates the title, even for a literal caller expression.
                var stroke = options.Unicode || character <= 127 ? character : '-';
                var fill = ruleWidth - length - RuleSpaces;
                var left = GetOffset(fill, RuleInset);
                line.Insert(0, new Segment(new string(stroke, left) + " ", _ruleStyle));
                line.Add(new Segment(" " + new string(stroke, fill - left), _ruleStyle));
            }
            else if (length < tableWidth && _alignment != LabelAlignment.Left)
            {
                var space = tableWidth - length;
                var indent = GetOffset(space, 0);
                line.Insert(0, Segment.Padding(indent));
                if (_width == LabelWidth.Table && _alignment == LabelAlignment.Center)
                {
                    // Spectre's original centered caption pads both sides of wrapped lines.
                    line.Add(Segment.Padding(space - indent));
                }
            }

            foreach (var segment in line)
            {
                yield return segment;
            }

            yield return Segment.LineBreak;
        }
    }

    private int GetOffset(int space, int inset) => _alignment switch
    {
        LabelAlignment.Left => inset,
        LabelAlignment.Right => space - inset,
        _ => space / 2,
    };

    private int GetRuleWidth(int length, int tableWidth, int maxWidth)
    {
        if (_ruleCharacter is null || length == 0)
        {
            return 0;
        }

        // Leave at least one stroke on each side, or an inset on the aligned side.
        var minimum = RuleSpaces + (_alignment == LabelAlignment.Center ? 2 : RuleInset + 1);
        if (tableWidth - length >= minimum)
        {
            return tableWidth;
        }

        // Never wrap or truncate a label just to fit its decoration.
        var margins = 2 * RuleInset + RuleSpaces;
        return _width == LabelWidth.Output && maxWidth - length >= margins ? length + margins : 0;
    }

    private static char? GetRuleCharacter(Table table, string label, LabelConfig config)
    {
        var drawRule = config.Style.Value == LabelStyle.Rule ||
            (config.Style.Value == LabelStyle.Auto && config.Position.Value == LabelPosition.Top);
        if (!drawRule || string.IsNullOrWhiteSpace(label))
        {
            return null;
        }

        if (config.RuleCharacter.Value is char custom && IsSingleCell(custom))
        {
            return custom;
        }

        var border = table.Border.GetPart(TableBorderPart.HeaderBottom);
        return border.Length == 1 && IsSingleCell(border[0]) ? border[0] : '─';
    }

    private static bool IsSingleCell(char value) =>
        !char.IsControl(value) && !char.IsWhiteSpace(value) && !char.IsSurrogate(value) &&
        new Segment(value.ToString()).CellCount() == 1;
}

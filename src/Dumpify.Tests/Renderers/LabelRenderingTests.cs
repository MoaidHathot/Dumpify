namespace Dumpify.Tests.Renderers;

[CollectionDefinition(nameof(LabelRenderingTests), DisableParallelization = true)]
public sealed class LabelRenderingCollection
{
}

[Collection(nameof(LabelRenderingTests))]
public sealed class LabelRenderingTests
{
    private sealed record Person(string Name, int Age);

    [Theory]
    [InlineData(LabelPosition.Bottom, LabelAlignment.Left, "Tag")]
    [InlineData(LabelPosition.Bottom, LabelAlignment.Center, "   Tag")]
    [InlineData(LabelPosition.Bottom, LabelAlignment.Right, "      Tag")]
    [InlineData(LabelPosition.Top, LabelAlignment.Left, "Tag")]
    [InlineData(LabelPosition.Top, LabelAlignment.Center, "   Tag")]
    [InlineData(LabelPosition.Top, LabelAlignment.Right, "      Tag")]
    public void PlainLabelAlignsToTheValueBox(LabelPosition position, LabelAlignment alignment, string expected)
    {
        var options = new LabelConfig { Position = position, Alignment = alignment, Style = LabelStyle.Plain };
        var lines = 42.DumpText("Tag", labelConfig: options).Split(Environment.NewLine);

        Assert.Equal(4, lines.Length);
        Assert.Equal(expected, position == LabelPosition.Top ? lines[0] : lines[^1]);
        Assert.Contains("│ 42    │", lines);
    }

    [Fact]
    public void TopLabelIsCenteredAboveTheTypeName()
    {
        var frodo = new Person("Frodo", 50);
        var text = frodo.DumpText("Hobbit", labelConfig: new LabelConfig { Position = LabelPosition.Top });
        var lines = text.Split(Environment.NewLine);

        Assert.Equal("───── Hobbit ─────", lines[0]);
        Assert.Equal("Person", lines[1].Trim());
        Assert.StartsWith("╭", lines[2]);
    }

    [Theory]
    [InlineData(LabelAlignment.Left, "── Party ────────────")]
    [InlineData(LabelAlignment.Center, "─────── Party ───────")]
    [InlineData(LabelAlignment.Right, "──────────── Party ──")]
    public void RuleAlignsToTheHorizontalCollection(LabelAlignment alignment, string expected)
    {
        var fellowship = new[] { new Person("Frodo", 50), new Person("Sam", 38) };
        var text = fellowship.DumpText("Party",
            tableConfig: new TableConfig { TableLayout = TableLayout.Horizontal },
            labelConfig: new LabelConfig { Position = LabelPosition.Top, Alignment = alignment });

        Assert.StartsWith(expected + Environment.NewLine, text);
        Assert.Single(text.Split(Environment.NewLine), line => line.Contains("Party"));
    }

    [Theory]
    [InlineData(TableBorderStyle.Rounded, '─')]
    [InlineData(TableBorderStyle.Square, '─')]
    [InlineData(TableBorderStyle.None, '─')]
    [InlineData(TableBorderStyle.Minimal, '─')]
    [InlineData(TableBorderStyle.Heavy, '━')]
    [InlineData(TableBorderStyle.Double, '═')]
    [InlineData(TableBorderStyle.Ascii, '-')]
    [InlineData(TableBorderStyle.Markdown, '-')]
    public void OptionalBottomRuleMatchesTheBorder(TableBorderStyle border, char stroke)
    {
        var text = new Person("Frodo", 50).DumpText("Hobbit",
            tableConfig: new TableConfig { BorderStyle = border },
            labelConfig: new LabelConfig { Style = LabelStyle.Rule });

        var rule = text.Split(Environment.NewLine)[^1];
        Assert.StartsWith(new string(stroke, 2), rule);
        Assert.Contains(" Hobbit ", rule);
        Assert.EndsWith(new string(stroke, 2), rule);
    }

    [Fact]
    public void CustomRuleUsesDisplayCellsAndKeepsTheLabelLiteral()
    {
        var text = 42.DumpText("[界]",
            tableConfig: new TableConfig { ExpandTables = true },
            outputConfig: new OutputConfig { WidthOverride = 16 },
            labelConfig: new LabelConfig { Position = LabelPosition.Top, RuleCharacter = '=' });

        Assert.StartsWith("===== [界] =====" + Environment.NewLine, text);
    }

    [Theory]
    [InlineData('界')]
    [InlineData('\n')]
    [InlineData('\0')]
    public void InvalidRuleCharactersFallBackToTheBorder(char character)
    {
        var text = 42.DumpText("Tag", tableConfig: new TableConfig { BorderStyle = TableBorderStyle.Ascii },
            labelConfig: new LabelConfig { Position = LabelPosition.Top, RuleCharacter = character });

        Assert.StartsWith("-- Tag --" + Environment.NewLine, text);
    }

    [Theory]
    [InlineData(16, "── The Answer ──")]
    [InlineData(15, "The Answer")]
    public void RulesOnlyExtendWhenTheWholeLabelFits(int width, string expected)
    {
        var text = 42.DumpText("The Answer", labelConfig: new LabelConfig { Position = LabelPosition.Top },
            outputConfig: new OutputConfig { WidthOverride = width });

        Assert.StartsWith(expected + Environment.NewLine + "╭───────╮", text);
    }

    [Fact]
    public void WrappedHeadingFallsBackToPlainLinesWithoutClipping()
    {
        var text = 42.DumpText("An answer to a long question",
            labelConfig: new LabelConfig { Position = LabelPosition.Top },
            outputConfig: new OutputConfig { WidthOverride = 18 });

        var lines = text.Split(Environment.NewLine);
        Assert.Equal("An answer to a", lines[0].TrimEnd());
        Assert.Equal("long question", lines[1]);
        Assert.StartsWith("╭", lines[2]);
    }

    [Fact]
    public void TableWidthReproducesLegacyWrappingAndEllipsis()
    {
        var frodo = new Person("Frodo", 50);
        const string expression = "fellowship.Single(member => member.Name == \"Frodo\")";
        var text = frodo.DumpText(expression, labelConfig: new LabelConfig { Width = LabelWidth.Table });
        var lines = text.Split(Environment.NewLine);

        Assert.Equal("fellowship.Single…", lines[^3]);
        Assert.Equal("=> member.Name ==", lines[^2].TrimEnd());
        Assert.Equal("     \"Frodo\")", lines[^1]);
    }

    [Theory]
    [InlineData(LabelAlignment.Left, "The", "Answer")]
    [InlineData(LabelAlignment.Center, "  The", " Answer")]
    [InlineData(LabelAlignment.Right, "     The", "   Answer")]
    public void TableWidthLimitsEvenAnExplicitHeadingRule(LabelAlignment alignment, string first, string second)
    {
        var text = 42.DumpText("The Answer", labelConfig: new LabelConfig
        {
            Position = LabelPosition.Top,
            Alignment = alignment,
            Style = LabelStyle.Rule,
            Width = LabelWidth.Table,
        });

        var lines = text.Split(Environment.NewLine);
        Assert.Equal(first, lines[0].TrimEnd());
        Assert.Equal(second, lines[1].TrimEnd());
        Assert.StartsWith("╭", lines[2]);
    }

    [Fact]
    public void LongLabelsAreLiteralAndDoNotWidenTheTable()
    {
        const string label = "fellowship[0].Name [green]Frodo[/]";
        var text = 42.DumpText(label);

        Assert.StartsWith("╭───────╮", text);
        Assert.EndsWith(Environment.NewLine + label, text);
    }

    [Fact]
    public void LongWordsWrapAtTheOutputWidthWithoutLosingCharacters()
    {
        var output = 42.DumpText("0123456789abcdefghij", outputConfig: new OutputConfig { WidthOverride = 10 });

        Assert.EndsWith("0123456789" + Environment.NewLine + "abcdefghij", output);
    }

    [Fact]
    public void MultilineLabelsUseDisplayCellsAndTheExpandedTableWidth()
    {
        var text = 42.DumpText("界\nTest",
            tableConfig: new TableConfig { ExpandTables = true },
            outputConfig: new OutputConfig { WidthOverride = 20 },
            labelConfig: new LabelConfig { Position = LabelPosition.Top, Alignment = LabelAlignment.Right });
        var lines = text.Split(Environment.NewLine);

        Assert.Equal(new string(' ', 18) + "界", lines[0]);
        Assert.Equal(new string(' ', 16) + "Test", lines[1]);
    }

    [Fact]
    public void LabelAppearsOnceForTheWholeDumpIncludingSpecialValues()
    {
        const string label = "Root";
        object?[] values =
        [
            null, Guid.Empty, DayOfWeek.Monday, DateTime.UnixEpoch, typeof(int),
            new System.Text.StringBuilder("Transformed"), new Person("Frodo", 50),
        ];
        foreach (var value in values.Append(values))
        {
            var output = value.DumpText(label);
            Assert.EndsWith(label, output);
            Assert.Single(output.Split(Environment.NewLine), line => line.Contains(label));
        }
    }

    [Fact]
    public void AutomaticLabelsAndExplicitOverridesUseTheMergedSettings()
    {
        var defaults = DumpConfig.Default;
        var auto = defaults.UseAutoLabels;
        var position = defaults.LabelConfig.Position;
        var alignment = defaults.LabelConfig.Alignment;
        try
        {
            defaults.UseAutoLabels = true;
            defaults.LabelConfig.Position = LabelPosition.Top;
            defaults.LabelConfig.Alignment = LabelAlignment.Right;
            var fellowship = new[] { new Person("Frodo", 50) };

            var automaticallyLabeled = fellowship.Single(member => member.Name == "Frodo").DumpText();
            Assert.StartsWith("── fellowship.Single(member => member.Name == \"Frodo\") ──" + Environment.NewLine, automaticallyLabeled);

            Assert.StartsWith("   Tag" + Environment.NewLine,
                42.DumpText("Tag", labelConfig: new LabelConfig { Alignment = LabelAlignment.Center, Style = LabelStyle.Plain }));
            Assert.EndsWith(Environment.NewLine + "      Tag",
                42.DumpText("Tag", labelConfig: new LabelConfig { Position = LabelPosition.Bottom }));
            Assert.Equal("42", 42.DumpText(autoLabel: null));
        }
        finally
        {
            defaults.UseAutoLabels = auto;
            defaults.LabelConfig.Position = position;
            defaults.LabelConfig.Alignment = alignment;
        }
    }
}

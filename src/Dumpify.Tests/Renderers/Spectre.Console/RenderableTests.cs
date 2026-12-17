using Spectre.Console;
using Spectre.Console.Rendering;

namespace Dumpify.Tests.Renderers.Spectre.Console;

public class RenderableTests
{
    [Fact]
    public void TextIsLiteralAndMarkupIsRendered()
    {
        const string content = "[bold]ready[/]";

        Assert.Equal(content, new Text(content).DumpText());
        Assert.Equal("ready", new Markup(content).DumpText());
    }

    [Fact]
    public void RenderablesStayInOneCellInHorizontalCollections()
    {
        var items = new[] { new Text("first"), new Text("second") };

        var output = items.DumpText(tableConfig: new TableConfig { TableLayout = TableLayout.Horizontal });

        Assert.Contains("first", output);
        Assert.Contains("second", output);
        Assert.DoesNotContain("Justification", output);
    }

    [Fact]
    public void HandlerCanReturnUnquotedTextAlongsideQuotedStrings()
    {
        DumpConfig.Default.AddCustomTypeHandler(typeof(Price), (value, _, _, _) => new Text($"${((Price)value).Amount:F2}"));
        try
        {
            var price = new Price(12.50m);
            IRenderable status = new Markup("[green]available[/]");
            var output = new { Name = "Book", Price = price, Status = status }.DumpText();

            Assert.Equal("$12.50", price.DumpText());
            Assert.Contains("\"Book\"", output);
            Assert.Contains("$12.50", output);
            Assert.DoesNotContain("\"$12.50\"", output);
            Assert.Contains("available", output);
        }
        finally
        {
            DumpConfig.Default.RemoveCustomTypeHandler(typeof(Price));
        }
    }

    private sealed record Price(decimal Amount);
}

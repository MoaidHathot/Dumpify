namespace Dumpify.Tests.Renderers;

// These tests install rules on DumpConfig.Default for the duration of each dump.
[CollectionDefinition(nameof(LayoutPrecedenceTests), DisableParallelization = true)]
public sealed class LayoutPrecedenceCollection
{
}

[Collection(nameof(LayoutPrecedenceTests))]
public sealed class LayoutPrecedenceTests : IDisposable
{
    private sealed record Address(string Street, string City);
    private sealed record Order(int Id, decimal Total);
    private sealed record Customer(string Name, Address Home, Order LastOrder);

    private static readonly Address Home = new("A", "B");
    private static readonly Customer Frodo = new("Frodo", Home, new Order(42, 9.99m));
    private static TableConfig Global => DumpConfig.Default.TableConfig;
    private readonly TrackableProperty<TableLayout> _originalLayout = Global.TableLayout;
    private readonly TableLayoutRule[] _originalRules = Global.LayoutRules.ToArray();

    public void Dispose()
    {
        Global.TableLayout = _originalLayout;
        Global.ClearLayoutRules();
        foreach (var rule in _originalRules)
        {
            Global.AddLayoutRule(rule);
        }
    }

    [Fact]
    public void ChangingOnlyTheBorderDoesNotAddRowIndicesToAList()
    {
        var values = new List<string> { "first", "second" };

        var output = values.DumpText(tableConfig: new TableConfig { BorderStyle = TableBorderStyle.Square });

        Assert.Contains("┌", output);
        Assert.DoesNotContain("#", output);
    }

    [Fact]
    public void OnlyAnExplicitCallLayoutOverridesTheGlobalRuleForTheRoot()
    {
        Global.TableLayout = TableLayout.Vertical;
        Global.SetLayoutForType<Address>(TableLayout.Horizontal);

        Assert.Contains("Street │ City", Home.DumpText());
        Assert.Contains("Street │ City", Home.DumpText(tableConfig: new TableConfig { BorderStyle = TableBorderStyle.Square }));
        Assert.Contains("Street │ \"A\"", Home.DumpText(tableConfig: new TableConfig { TableLayout = TableLayout.Vertical }));
    }

    [Fact]
    public void NestedTypesKeepTheirGlobalRulesAndOthersUseTheCallLayout()
    {
        Global.SetLayoutForType<Customer>(TableLayout.Vertical)
            .SetLayoutForType<Address>(TableLayout.Vertical);

        var output = Frodo.DumpText(tableConfig: new TableConfig { TableLayout = TableLayout.Horizontal });

        Assert.Matches(@"Name +│ Home", output);
        Assert.Contains("Street │ \"A\"", output);
        Assert.Contains("Id │ Total", output);
    }

    [Fact]
    public void CallRuleBeatsTheCallLayoutAndGlobalRuleForTheRoot()
    {
        Global.SetLayoutForType<Customer>(TableLayout.Horizontal);
        var call = new TableConfig { TableLayout = TableLayout.Horizontal }
            .SetLayoutForType<Customer>(TableLayout.Vertical);

        var output = Frodo.DumpText(tableConfig: call);

        Assert.Matches("Name +│ \"Frodo\"", output);
        Assert.Contains("Id │ Total", output);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CallLayoutAppliesToDirectItemsOfRootCollections(bool useArray)
    {
        IEnumerable<Address> addresses = useArray ? new[] { Home } : new List<Address> { Home };
        Global.SetLayoutForType<Address>(TableLayout.Horizontal);

        var output = addresses.DumpText(tableConfig: new TableConfig { TableLayout = TableLayout.Vertical });

        Assert.Contains("Street │ \"A\"", output);
        Assert.Equal(useArray, output.Contains('#'));
    }

    [Fact]
    public void ItemsOfNestedCollectionsKeepTheirGlobalRules()
    {
        Global.SetLayoutForType<Address>(TableLayout.Horizontal);
        var nested = new List<List<Address>> { new() { Home } };

        var output = nested.DumpText(tableConfig: new TableConfig { TableLayout = TableLayout.Vertical });

        Assert.Contains("Street │ City", output);
    }

    [Fact]
    public void IgnoringInheritedRulesKeepsTheGlobalDefaultAndCallRulesThroughoutTheDump()
    {
        Global.TableLayout = TableLayout.Horizontal;
        Global.SetLayoutForType<Customer>(TableLayout.Vertical)
            .SetLayoutForType<Address>(new TableLayoutResult { Layout = TableLayout.Vertical, ShowMemberTypes = true });
        var call = new TableConfig { IgnoreInheritedLayoutRules = true }
            .SetLayoutForType<Order>(TableLayout.Vertical);

        var output = Frodo.DumpText(tableConfig: call);

        Assert.Matches(@"Name +│ Home", output);
        Assert.Contains("Street │ City", output);
        Assert.DoesNotContain("string", output);
        Assert.Matches(@"Id +│ 42", output);
        Assert.Contains("string │ Street", Frodo.DumpText());
    }

    [Fact]
    public void ExplicitRowOptionsBeatInheritedOptionsOnlyForTheRootCollection()
    {
        Global.SetLayoutWhen(ctx => ctx.IsCollectionElement && ctx.ContainerType == typeof(List<Address>),
            new TableLayoutResult
            {
                Layout = TableLayout.Horizontal,
                ShowRowIndices = false,
                ShowTableHeaders = false,
                ShowRowSeparators = true,
            });
        var addresses = new List<Address> { Home, Home };
        var call = new TableConfig { ShowRowIndices = true, ShowTableHeaders = true, ShowRowSeparators = false };

        var root = addresses.DumpText(tableConfig: call);
        var nested = new { Addresses = addresses }.DumpText(tableConfig: call);

        Assert.Contains("# │ Street │ City", root);
        Assert.Single(root, c => c == '├');
        Assert.DoesNotContain("Street", nested);
        Assert.DoesNotContain("│ 0 │", nested);
        Assert.Contains("\"A\"", nested);
        Assert.Equal(2, nested.Count(c => c == '├'));
    }

    [Fact]
    public void LocalRuleSuppliesItsOptionsAndInheritsUnspecifiedOnes()
    {
        Global.SetLayoutForType<Address>(new TableLayoutResult
        {
            Layout = TableLayout.Vertical,
            ShowRowIndices = false,
            ShowMemberTypes = true,
            ShowTableHeaders = false,
        });
        var call = new TableConfig { ShowRowIndices = false }
            .SetLayoutForType<Address>(new TableLayoutResult { Layout = TableLayout.Horizontal, ShowRowIndices = true });

        var output = new[] { Home }.DumpText(tableConfig: call);

        Assert.Contains("│ 0 │ Address │ \"A\"", output);
        Assert.DoesNotContain("Street", output);
    }

    [Fact]
    public void OverridingTheLayoutPreservesUnspecifiedRuleSettings()
    {
        Global.SetLayoutForType<Address>(new TableLayoutResult
        {
            Layout = TableLayout.Horizontal,
            ShowMemberTypes = true,
            ShowTableHeaders = false,
        });

        var call = new TableConfig { TableLayout = TableLayout.Vertical };
        var output = Home.DumpText(tableConfig: call);
        Assert.Contains("string │ Street", output);
        Assert.DoesNotContain("Value", output);

        call.ShowTableHeaders = true;
        call.ShowMemberTypes = false;
        var overridden = Home.DumpText(tableConfig: call);
        Assert.Contains("Value", overridden);
        Assert.DoesNotContain("string", overridden);
    }
}

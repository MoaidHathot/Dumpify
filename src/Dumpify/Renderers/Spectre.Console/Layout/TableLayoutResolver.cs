using Dumpify.Descriptors;

namespace Dumpify;

internal readonly record struct ResolvedTableLayout(
    ITableLayoutStrategy Strategy,
    bool ShowRowIndices,
    bool ShowMemberTypes,
    bool ShowRowSeparators,
    bool ShowTableHeaders);

internal static class TableLayoutResolver
{
    public static ResolvedTableLayout Resolve(object source, IDescriptor descriptor, RenderContext<SpectreRendererState> context)
    {
        var config = context.Config.TableConfig;
        var collection = descriptor as MultiValueDescriptor;
        var type = collection is null ? descriptor.Type : collection.ElementsType;

        TableLayoutResult? local = null;
        TableLayoutResult? inherited = null;
        if (type is not null)
        {
            var ruleContext = new TableLayoutContext(type, context.CurrentDepth, collection is not null, collection?.Type);
            local = FirstMatch(config.LocalLayoutRules, ruleContext);
            inherited = FirstMatch(config.InheritedLayoutRules, ruleContext);
        }

        // A collection table resolves the layout of its elements. Only a root collection's
        // elements, not the elements of a nested collection, get the call's root overrides.
        var isRoot = context.IsRoot(source) || (collection is null && ReferenceEquals(source, context.RootCollectionItem));
        var root = isRoot ? config.RootOverrides : default;

        // Resolve each option independently: changing the layout alone should not discard
        // a rule's header, separator, index or type preferences.
        var layout = local?.Layout ?? root.Layout ?? inherited?.Layout ?? config.TableLayout.Value;
        ITableLayoutStrategy strategy = layout == TableLayout.Horizontal
            ? new HorizontalTableLayoutStrategy()
            : new VerticalTableLayoutStrategy();

        var defaultIndices = source is Array { Rank: 1 } || strategy.DefaultShowRowIndices;
        var showIndices = local?.ShowRowIndices ?? root.ShowRowIndices ?? inherited?.ShowRowIndices
            ?? (config.ShowRowIndices.IsSet ? config.ShowRowIndices.Value : defaultIndices);
        var showTypes = local?.ShowMemberTypes ?? root.ShowMemberTypes ?? inherited?.ShowMemberTypes ?? config.ShowMemberTypes.Value;

        // Vertical collections display member types inside each item's own table.
        return new ResolvedTableLayout(
            strategy,
            showIndices && collection is not null,
            showTypes && (collection is null || layout == TableLayout.Horizontal),
            local?.ShowRowSeparators ?? root.ShowRowSeparators ?? inherited?.ShowRowSeparators ?? config.ShowRowSeparators.Value,
            local?.ShowTableHeaders ?? root.ShowTableHeaders ?? inherited?.ShowTableHeaders ?? config.ShowTableHeaders.Value);
    }

    private static TableLayoutResult? FirstMatch(IEnumerable<TableLayoutRule> rules, TableLayoutContext context)
    {
        foreach (var rule in rules)
        {
            var result = rule.Resolver(context);
            if (result is not null)
            {
                return result;
            }
        }

        return null;
    }
}

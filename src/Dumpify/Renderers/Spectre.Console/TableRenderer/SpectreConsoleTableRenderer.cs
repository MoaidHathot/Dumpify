using Dumpify.Descriptors;
using Spectre.Console;
using Spectre.Console.Rendering;
using System.Collections;
using System.Collections.Concurrent;

namespace Dumpify;

internal class SpectreConsoleTableRenderer : SpectreConsoleRendererBase
{
    public SpectreConsoleTableRenderer()
        : base(new ConcurrentDictionary<RuntimeTypeHandle, IList<ICustomTypeRenderer<IRenderable>>>())
    {
        AddCustomTypeDescriptor(new DictionaryTypeRenderer(this));
        AddCustomTypeDescriptor(new ArrayTypeRenderer(this));
        AddCustomTypeDescriptor(new TupleTypeRenderer(this));
        AddCustomTypeDescriptor(new EnumTypeRenderer(this));
        AddCustomTypeDescriptor(new DataTableTypeRenderer(this));
        AddCustomTypeDescriptor(new DataSetTypeRenderer(this));
        AddCustomTypeDescriptor(new SystemReflectionTypeRenderer(this));
        AddCustomTypeDescriptor(new TimeTypesRenderer(this));
        AddCustomTypeDescriptor(new GuidTypeRenderer(this));
        AddCustomTypeDescriptor(new LazyTypeRenderer(this));
        AddCustomTypeDescriptor(new TaskTypeRenderer(this));
    }

    protected override IRenderable RenderSingleValue(object value, RenderContext<SpectreRendererState> context, Color? color)
        => value as IRenderable ?? base.RenderSingleValue(value, context, color);

    protected override IRenderable RenderMultiValueDescriptor(object obj, MultiValueDescriptor descriptor, RenderContext<SpectreRendererState> context)
        => RenderIEnumerable((IEnumerable)obj, descriptor, context);

    private IRenderable RenderIEnumerable(IEnumerable obj, MultiValueDescriptor descriptor, RenderContext<SpectreRendererState> context)
    {
        var layout = TableLayoutResolver.Resolve(obj, descriptor, context);
        var builder = new ObjectTableBuilder(context, descriptor, obj, layout);

        // Use the centralized truncation utility
        var truncated = CollectionTruncator.Truncate(
            obj.Cast<object?>(),
            context.Config.TruncationConfig);

        // Delegate to the strategy
        layout.Strategy.ConfigureCollectionTable(
            builder,
            truncated,
            descriptor,
            context,
            (item, itemDescriptor, ctx) => RenderDescriptor(item, itemDescriptor, ctx.ForCollectionItem(obj, item)),
            marker => RenderTruncationMarker(marker, context));

        return builder.Build();
    }

    protected override IRenderable RenderObjectDescriptor(object obj, ObjectDescriptor descriptor, RenderContext<SpectreRendererState> context)
    {
        // Check if there are no members to render
        if (!descriptor.Properties.Any())
        {
            var emptyBuilder = new ObjectTableBuilder(context, descriptor, obj);
            emptyBuilder.AddColumnName(" ");
            emptyBuilder.HideHeaders();
            emptyBuilder.AddRow(descriptor, obj, RenderNoMembers(context));
            return emptyBuilder.Build();
        }

        var layout = TableLayoutResolver.Resolve(obj, descriptor, context);
        var builder = new ObjectTableBuilder(context, descriptor, obj, layout);

        // Delegate to the strategy
        layout.Strategy.ConfigureObjectTable(
            builder,
            obj,
            descriptor,
            context,
            (source, property, ctx) => GetValueAndRender(source, property.ValueProvider!, property, ctx));

        return builder.Build();
    }
}

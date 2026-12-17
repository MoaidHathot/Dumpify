using System.Collections.Immutable;

namespace Dumpify;

//Todo: RootObjectTransform is a temp workaround and should be removed once we merge the ObjectTableBuilder logic
public record class RenderContext(
    in RendererConfig Config,
    IObjectIdTracker ObjectTracker,
    int CurrentDepth,
    object? RootObject,
    object? RootObjectTransform,
    ImmutableHashSet<object> Ancestors
);

public record class RenderContext<TState>(
    in RendererConfig Config,
    IObjectIdTracker ObjectTracker,
    int CurrentDepth,
    object? RootObject,
    object? RootObjectTransform,
    TState State,
    ImmutableHashSet<object> Ancestors
) : RenderContext(Config, ObjectTracker, CurrentDepth, RootObject, RootObjectTransform, Ancestors)
{
    // Vertical collections render individual items without incrementing CurrentDepth.
    // Track the direct item so nested collections don't also get root precedence.
    internal object? RootCollectionItem { get; init; }

    internal bool IsRoot(object value) => CurrentDepth == 0 &&
        (ReferenceEquals(RootObject, value) || ReferenceEquals(RootObjectTransform, value));

    internal RenderContext<TState> ForCollectionItem(object collection, object? item)
        => Config.TableConfig.HasRootOverrides && IsRoot(collection)
            ? this with { RootCollectionItem = item }
            : this;
}

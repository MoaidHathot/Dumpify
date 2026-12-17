using System.Collections.Concurrent;

namespace Dumpify;

public class TableConfig : ConfigBase<TableConfig>
{
    private readonly ConcurrentQueue<TableLayoutRule> _localRules = new();
    private TableLayoutRule[] _inheritedRules = Array.Empty<TableLayoutRule>();

    internal IEnumerable<TableLayoutRule> LocalLayoutRules => _localRules;
    internal IEnumerable<TableLayoutRule> InheritedLayoutRules => _inheritedRules;
    internal TableLayoutOverrides RootOverrides { get; private init; }
    internal bool HasRootOverrides => _inheritedRules.Length != 0 && RootOverrides != default;

    /// <summary>
    /// Whether to show row indices for arrays and collections.
    /// By default, one-dimensional arrays and horizontal collections show indices.
    /// Vertical lists do not.
    /// </summary>
    public TrackableProperty<bool> ShowRowIndices { get; set; } = new(true);

    /// <summary>
    /// Obsolete: Use ShowRowIndices instead.
    /// </summary>
    [Obsolete("Use ShowRowIndices instead. This property will be removed in a future version.")]
    public TrackableProperty<bool> ShowArrayIndices
    {
        get => ShowRowIndices;
        set => ShowRowIndices = value;
    }

    public TrackableProperty<bool> ShowTableHeaders { get; set; } = new(true);
    public TrackableProperty<bool> NoColumnWrapping { get; set; } = new(false);
    public TrackableProperty<bool> ExpandTables { get; set; } = new(false);
    public TrackableProperty<bool> ShowMemberTypes { get; set; } = new(false);
    public TrackableProperty<bool> ShowRowSeparators { get; set; } = new(false);

    /// <summary>
    /// The border style for tables. Default is Rounded.
    /// Use Ascii or Square for better terminal compatibility.
    /// </summary>
    public TrackableProperty<TableBorderStyle> BorderStyle { get; set; } = new(TableBorderStyle.Rounded);

    /// <summary>
    /// Defaults to Vertical. An explicit per-dump layout overrides inherited rules for
    /// the root object or the direct items of a root collection. It is the fallback
    /// for nested objects. Rules on the same configuration take precedence.
    /// </summary>
    public TrackableProperty<TableLayout> TableLayout { get; set; } = new(Dumpify.TableLayout.Vertical);

    /// <summary>
    /// Skip inherited layout rules and their options throughout this dump. Rules on this
    /// configuration and inherited defaults still apply. Defaults to false.
    /// </summary>
    public TrackableProperty<bool> IgnoreInheritedLayoutRules { get; set; } = new(false);

    /// <summary>
    /// Layout rules in registration order, local rules before inherited rules.
    /// The first matching rule in each group supplies that group's overrides.
    /// Use the extension methods (SetLayoutForType, SetLayoutWhen, etc.) to add rules.
    /// </summary>
    public IEnumerable<TableLayoutRule> LayoutRules => _inheritedRules.Length == 0
        ? _localRules
        : _localRules.Concat(_inheritedRules);

    /// <summary>
    /// Adds a layout rule. Internal use only - use extension methods.
    /// </summary>
    internal void AddLayoutRule(TableLayoutRule rule) => _localRules.Enqueue(rule);

    /// <summary>
    /// Clears all layout rules. Internal use only - use extension methods.
    /// </summary>
    internal void ClearLayoutRules()
    {
        while (_localRules.TryDequeue(out _))
        {
        }

        _inheritedRules = Array.Empty<TableLayoutRule>();
    }

    /// <inheritdoc />
    protected override TableConfig MergeOverride(TableConfig overrideConfig)
    {
        var merged = new TableConfig
        {
            ShowRowIndices = MergeTracked(ShowRowIndices, overrideConfig.ShowRowIndices),
            ShowTableHeaders = MergeTracked(ShowTableHeaders, overrideConfig.ShowTableHeaders),
            NoColumnWrapping = MergeTracked(NoColumnWrapping, overrideConfig.NoColumnWrapping),
            ExpandTables = MergeTracked(ExpandTables, overrideConfig.ExpandTables),
            ShowMemberTypes = MergeTracked(ShowMemberTypes, overrideConfig.ShowMemberTypes),
            ShowRowSeparators = MergeTracked(ShowRowSeparators, overrideConfig.ShowRowSeparators),
            BorderStyle = MergeTracked(BorderStyle, overrideConfig.BorderStyle),
            TableLayout = MergeTracked(TableLayout, overrideConfig.TableLayout),
            IgnoreInheritedLayoutRules = overrideConfig.IgnoreInheritedLayoutRules,

            // Only values set on this call can outrank an inherited rule at the root.
            RootOverrides = new TableLayoutOverrides(
                Explicit(overrideConfig.TableLayout),
                Explicit(overrideConfig.ShowRowIndices),
                Explicit(overrideConfig.ShowMemberTypes),
                Explicit(overrideConfig.ShowRowSeparators),
                Explicit(overrideConfig.ShowTableHeaders)),
        };

        foreach (var rule in overrideConfig.LocalLayoutRules)
        {
            merged.AddLayoutRule(rule);
        }

        if (!overrideConfig.IgnoreInheritedLayoutRules)
        {
            merged._inheritedRules = overrideConfig.InheritedLayoutRules.Concat(LayoutRules).ToArray();
        }

        return merged;
    }

    private static T? Explicit<T>(TrackableProperty<T> property) where T : struct
        => property.IsSet ? property.Value : null;
}

internal readonly record struct TableLayoutOverrides(
    TableLayout? Layout,
    bool? ShowRowIndices,
    bool? ShowMemberTypes,
    bool? ShowRowSeparators,
    bool? ShowTableHeaders);

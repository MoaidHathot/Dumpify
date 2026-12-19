using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;

namespace Dumpify;

public static partial class DumpExtensions
{
    // Compiled callers pass all optional arguments. Keep their original signatures, but
    // require the arguments here so calls that omit options bind to the new overloads.
    [EditorBrowsable(EditorBrowsableState.Never)]
    [return: NotNullIfNotNull(nameof(obj))]
    public static T? Dump<T>(this T? obj, string? label, int? maxDepth, IRenderer? renderer,
        bool? useDescriptors, ColorConfig? colors, IDumpOutput? output, MembersConfig? members,
        TypeNamingConfig? typeNames, TableConfig? tableConfig, OutputConfig? outputConfig,
        TypeRenderingConfig? typeRenderingConfig, TruncationConfig? truncationConfig, string? autoLabel)
        => obj.Dump(label, maxDepth, renderer, useDescriptors, colors, output, members, typeNames,
            tableConfig, outputConfig, typeRenderingConfig, truncationConfig, autoLabel, labelConfig: null);

    [EditorBrowsable(EditorBrowsableState.Never)]
    [return: NotNullIfNotNull(nameof(obj))]
    public static T? DumpConsole<T>(this T? obj, string? label, int? maxDepth, IRenderer? renderer,
        bool? useDescriptors, ColorConfig? colors, MembersConfig? members, TypeNamingConfig? typeNames,
        TableConfig? tableConfig, OutputConfig? outputConfig, TypeRenderingConfig? typeRenderingConfig,
        TruncationConfig? truncationConfig, string? autoLabel)
        => obj.DumpConsole(label, maxDepth, renderer, useDescriptors, colors, members, typeNames,
            tableConfig, outputConfig, typeRenderingConfig, truncationConfig, autoLabel, labelConfig: null);

    [EditorBrowsable(EditorBrowsableState.Never)]
    [return: NotNullIfNotNull(nameof(obj))]
    public static T? DumpDebug<T>(this T? obj, string? label, int? maxDepth, IRenderer? renderer,
        bool? useDescriptors, ColorConfig? colors, MembersConfig? members, TypeNamingConfig? typeNames,
        TableConfig? tableConfig, OutputConfig? outputConfig, TypeRenderingConfig? typeRenderingConfig,
        TruncationConfig? truncationConfig, string? autoLabel)
        => obj.DumpDebug(label, maxDepth, renderer, useDescriptors, colors, members, typeNames,
            tableConfig, outputConfig, typeRenderingConfig, truncationConfig, autoLabel, labelConfig: null);

    [EditorBrowsable(EditorBrowsableState.Never)]
    [return: NotNullIfNotNull(nameof(obj))]
    public static T? DumpTrace<T>(this T? obj, string? label, int? maxDepth, IRenderer? renderer,
        bool? useDescriptors, ColorConfig? colors, MembersConfig? members, TypeNamingConfig? typeNames,
        TableConfig? tableConfig, OutputConfig? outputConfig, TypeRenderingConfig? typeRenderingConfig,
        TruncationConfig? truncationConfig, string? autoLabel)
        => obj.DumpTrace(label, maxDepth, renderer, useDescriptors, colors, members, typeNames,
            tableConfig, outputConfig, typeRenderingConfig, truncationConfig, autoLabel, labelConfig: null);

    [EditorBrowsable(EditorBrowsableState.Never)]
    public static string DumpText<T>(this T? obj, string? label, int? maxDepth, IRenderer? renderer,
        bool? useDescriptors, ColorConfig? colors, MembersConfig? members, TypeNamingConfig? typeNames,
        TableConfig? tableConfig, OutputConfig? outputConfig, TypeRenderingConfig? typeRenderingConfig,
        TruncationConfig? truncationConfig, string? autoLabel)
        => obj.DumpText(label, maxDepth, renderer, useDescriptors, colors, members, typeNames,
            tableConfig, outputConfig, typeRenderingConfig, truncationConfig, autoLabel, labelConfig: null);
}

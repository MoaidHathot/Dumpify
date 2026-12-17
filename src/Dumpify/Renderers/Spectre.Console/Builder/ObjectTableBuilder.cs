using Dumpify.Descriptors;
using Dumpify.Extensions;
using Spectre.Console;
using Spectre.Console.Rendering;

namespace Dumpify;

internal class ObjectTableBuilder
{
    private readonly RenderContext<SpectreRendererState> _context;
    private readonly IDescriptor _descriptor;
    private readonly object _sourceObject;

    private readonly List<ITableBuilderBehavior> _behaviors = new();

    private readonly List<IEnumerable<IRenderable>> _rows = new();
    private readonly List<IRenderable> _columnNames = new(2);
    private readonly HashSet<int> _markerRows = new();

    private (string? title, Style? style)? _title = default;

    private bool? _showHeaders = null;
    private readonly bool _showRowSeparators;

    public ObjectTableBuilder(RenderContext<SpectreRendererState> context, IDescriptor descriptor, object sourceObject,
        ResolvedTableLayout? layout = null)
    {
        _context = context;
        _descriptor = descriptor;
        _sourceObject = sourceObject;
        _showHeaders = layout?.ShowTableHeaders;
        _showRowSeparators = layout?.ShowRowSeparators ?? context.Config.TableConfig.ShowRowSeparators.Value;

        if (layout?.ShowRowIndices == true)
        {
            AddBehavior(new RowIndicesTableBuilderBehavior());
        }

        if (layout?.ShowMemberTypes == true)
        {
            AddBehavior(new RowTypeTableBuilderBehavior());
        }
    }

    public ObjectTableBuilder AddBehavior(ITableBuilderBehavior behavior)
    {
        _behaviors.Add(behavior);

        return this;
    }

    //todo: this should be an extension method
    public ObjectTableBuilder AddDefaultColumnNames()
        => SetColumnNames(["Name", "Value"]);

    public ObjectTableBuilder AddColumnName(string columnName, Style? style)
    {
        _columnNames.Add(ToColumnNameMarkup(columnName, style));
        return this;
    }

    public ObjectTableBuilder AddColumnName(string columnName)
        => AddColumnName(columnName, GetColumnNameStyle());

    public ObjectTableBuilder SetColumnNames(IEnumerable<string> columnNames)
    {
        _columnNames.Clear();

        foreach (var columnName in columnNames)
        {
            AddColumnName(columnName);
        }

        return this;
    }

    private Style GetColumnNameStyle()
        => new Style(foreground: _context.Config.ColorConfig.ColumnNameColor.ToSpectreColor());

    public ObjectTableBuilder SetColumnNames(params string[] columnNames)
        => SetColumnNames((IEnumerable<string>)columnNames);

    public ObjectTableBuilder SetTitle(string? title, Style? style)
    {
        _title = title switch
        {
            null => (null, null),
            not null => (Markup.Escape(title), style),
        };

        return this;
    }

    public ObjectTableBuilder HideTitle()
        => SetTitle(null, null);

    public ObjectTableBuilder SetTitle(string? title)
        => SetTitle(title, new Style(foreground: _context.State.Colors.TypeNameColor));

    public ObjectTableBuilder AddRow(IDescriptor? descriptor, object? obj, IEnumerable<IRenderable> renderables)
    {
        foreach (var behavior in _behaviors)
        {
            var additional = behavior.GetAdditionalCells(obj, descriptor, _context);
            renderables = additional.Concat(renderables);
        }

        _rows.Add(renderables);

        return this;
    }

    /// <summary>
    /// Adds a marker row (e.g., truncation indicator) that should not display a row index.
    /// </summary>
    public ObjectTableBuilder AddMarkerRow(IEnumerable<IRenderable> renderables)
    {
        _markerRows.Add(_rows.Count);

        foreach (var behavior in _behaviors)
        {
            var additional = behavior.GetAdditionalCells(null, null, _context);
            renderables = additional.Concat(renderables);
        }

        _rows.Add(renderables);

        return this;
    }

    public ObjectTableBuilder AddRow(IDescriptor? descriptor, object? obj, params IRenderable[] renderables)
        => AddRow(descriptor, obj, (IEnumerable<IRenderable>)renderables);

    //todo: In the future, after the refactoring, this should be an extension method
    public ObjectTableBuilder AddRow(IDescriptor? descriptor, object? obj, string keyValue, IRenderable renderedValue)
        => AddRow(descriptor, obj, new[] { ToPropertyNameMarkup(keyValue), renderedValue });

    //todo: In the future, after the refactoring, this should be an extension method
    public ObjectTableBuilder AddRowWithObjectName(IDescriptor? descriptor, object? obj, IRenderable renderedValue)
        => AddRow(descriptor, obj, new[] { ToPropertyNameMarkup(descriptor?.Name ?? ""), renderedValue });

    public ObjectTableBuilder HideHeaders()
        => SetHeadersVisibility(false);

    public ObjectTableBuilder ShowHeaders()
        => SetHeadersVisibility(true);

    public ObjectTableBuilder SetHeadersVisibility(bool? showHeaders)
    {
        _showHeaders = showHeaders;

        return this;
    }

    private IRenderable ToPropertyNameMarkup(string str)
        => new Markup(Markup.Escape(str), new Style(foreground: _context.State.Colors.PropertyNameColor));

    private IRenderable ToColumnNameMarkup(string str, Style? style)
        => new Markup(Markup.Escape(str), style);

    private IEnumerable<IRenderable> GetBehaviorColumns()
        => _behaviors.SelectMany(b => b.GetAdditionalColumns(_context));

    private IEnumerable<IRenderable> GetBehaviorRows(Table table, int rowIndex)
    {
        var behaviorContext = new BehaviorContext
        {
            TotalAvailableRows = _rows.Count,
            AddedRows = table.Rows.Count,
            IsMarkerRow = _markerRows.Contains(rowIndex),
        };

        return _behaviors.SelectMany(b => b.GetAdditionalRowElements(behaviorContext, _context));
    }

    private Table CreateTable()
    {
        var table = new Table();

        if (_context.Config.TypeNamingConfig.ShowTypeNames)
        {
            var type = _descriptor.Type == _sourceObject.GetType() ? _descriptor.Type : _sourceObject.GetType();
            var typeName = _context.Config.TypeNameProvider.GetTypeName(type);

            var title = _title switch
            {
                null => new TableTitle(Markup.Escape(typeName), new Style(foreground: _context.State.Colors.TypeNameColor)),
                not null => string.IsNullOrWhiteSpace(_title.Value.title) ? null : new TableTitle(_title.Value.title!, _title.Value.style),
            };

            if (title is not null)
            {

                table.Title = title;
            }
        }

        var hideHeaders = _showHeaders switch
        {
            true => false,
            false => true,
            null => !_context.Config.TableConfig.ShowTableHeaders,
        };

        if (hideHeaders)
        {
            table.HideHeaders();
        }

        if (_context.Config.Label is { } label && _context.IsRoot(_sourceObject))
        {
            table.Caption = new TableTitle(Markup.Escape(label), new Style(foreground: _context.State.Colors.LabelValueColor));
        }

        var columns = GetBehaviorColumns().Concat(_columnNames);

        foreach (var column in columns)
        {
            var tableColumn = new TableColumn(column);

            if (_context.Config.TableConfig.NoColumnWrapping)
            {
                tableColumn.NoWrap();
            }

            table.AddColumn(tableColumn);
        }

        for (var i = 0; i < _rows.Count; i++)
        {
            var row = _rows[i];
            var additional = GetBehaviorRows(table, i);
            var fullRow = additional.Concat(row);

            table.AddRow(fullRow);
        }

        table.Border(_context.Config.TableConfig.BorderStyle.Value.ToSpectreBorder());

        if (_showRowSeparators)
        {
            table.ShowRowSeparators();
        }

        return _context.Config.TableConfig.ExpandTables ? table.Expand() : table.Collapse();
    }

    public Table Build()
        => CreateTable();
}

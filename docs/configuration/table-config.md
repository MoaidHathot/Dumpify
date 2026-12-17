---
layout: default
title: TableConfig
parent: Configuration
nav_order: 3
---

# TableConfig

`TableConfig` controls how tables are displayed when rendering objects, including headers, separators, indices, and border styles.

---

## Table of Contents

- [Properties](#properties)
- [Layouts](#layouts)
- [Examples](#examples)

---

## Properties

| Property | Type | Default | Description |
|----------|------|---------|-------------|
| `TableLayout` | `TableLayout` | `Vertical` | Display members as rows or columns |
| `IgnoreInheritedLayoutRules` | `bool` | `false` | Skip inherited rules for this dump, including nested tables |
| `ShowRowIndices` | `bool` | Depends on layout | Show a `#` column for collection items |
| `ShowTableHeaders` | `bool` | `true` | Show column headers in tables |
| `NoColumnWrapping` | `bool` | `false` | Prevent text wrapping in columns |
| `ExpandTables` | `bool` | `false` | Expand tables to full width |
| `ShowMemberTypes` | `bool` | `false` | Show a type column for members in vertical tables or rows in horizontal tables |
| `ShowRowSeparators` | `bool` | `false` | Show separator lines between rows |
| `BorderStyle` | `TableBorderStyle` | `Rounded` | Border style for tables (see below) |

> **Note:** Collection truncation is now configured via [TruncationConfig](truncation-config.md).

### Border Styles

The `BorderStyle` property controls the characters used for table borders. This is useful for terminals that don't properly render Unicode box-drawing characters.

| Style | Description | Example Characters |
|-------|-------------|-------------------|
| `Rounded` | Rounded corners (default) | `╭─╮│╰─╯` |
| `Square` | Square corners | `┌─┐│└─┘` |
| `Ascii` | ASCII only (maximum compatibility) | `+-+\|+-+` |
| `None` | No borders | |
| `Heavy` | Heavy/bold lines | `┏━┓┃┗━┛` |
| `Double` | Double lines | `╔═╗║╚═╝` |
| `Minimal` | Minimal with horizontal lines | `─` |
| `Markdown` | Markdown-compatible format | `\|---\|` |

---

## Layouts

`Vertical` shows one member per row, with **Name** and **Value** columns. `Horizontal` shows one member per column. For a list of objects, horizontal layout puts all the objects in one table, one object per row. Simple values such as numbers still use a single value column.

By default, one-dimensional arrays and horizontal collections show row indices. Vertical lists do not. Set `ShowRowIndices` explicitly to change that behavior. Changing just the border style keeps the index default for the chosen layout.

### Per-dump layouts and inherited rules

```csharp
// At startup, keep addresses vertical by default.
DumpConfig.Default.TableConfig.SetLayoutForType<Address>(TableLayout.Vertical);

var home = new Address("1 Bagshot Row", "Hobbiton");
var customer = new { Name = "Frodo", Home = home, LastOrder = new { Id = 42, Total = 9.99m } };
var horizontal = new TableConfig { TableLayout = TableLayout.Horizontal };

home.Dump(tableConfig: horizontal);             // The address itself is horizontal.
new[] { home }.Dump(tableConfig: horizontal);   // The array has Street and City columns.
customer.Dump(tableConfig: horizontal);         // Home stays vertical; LastOrder is horizontal.

public record Address(string Street, string City);
```

Dumpify resolves the layout of each table in this order:

1. The first matching **per-dump rule**.
2. An explicitly set **per-dump `TableLayout`** for the root object or the direct items of a root collection.
3. The first matching **inherited rule**, unless `IgnoreInheritedLayoutRules` is `true`.
4. The per-dump `TableLayout`, if set, as a fallback for nested tables.
5. The global `TableLayout`, which defaults to `Vertical`.

Explicitly choosing `Vertical` counts even though it is the default. Passing an empty `TableConfig` leaves inherited rules in control.

### Choosing which rules apply

To override a rule for just one type, add a rule to the call. It wins even when the same call also sets `TableLayout`:

```csharp
var options = new TableConfig { TableLayout = TableLayout.Horizontal }
    .SetLayoutForType<Address>(TableLayout.Vertical);

home.Dump(tableConfig: options); // Vertical: the call's Address rule wins.
```

To skip **all inherited rules** for one dump, including their extra settings, use `IgnoreInheritedLayoutRules`. The call's own rules still run. Global defaults such as the border style and the default layout still apply unless overridden.

```csharp
customer.Dump(tableConfig: new TableConfig
{
    TableLayout = TableLayout.Horizontal,
    IgnoreInheritedLayoutRules = true
}); // Home and LastOrder are both horizontal.
```

### Registering rules

Rules run in registration order within each configuration. Put exceptions before more general rules.

| Method | Behavior |
|--------|---------|
| `SetLayoutForType<T>` | Matches exactly `T`. |
| `SetLayoutForTypeAndDerived<T>` | Matches `T`, derived classes, and implementations of an interface `T`. |
| `SetLayoutWhen` | Evaluates a predicate or resolver over `TableLayoutContext`. |
| `ClearLayoutRules()` | Removes the rules on that configuration. To skip global rules for just one call, use `IgnoreInheritedLayoutRules`. |

For a collection table, `ctx.Type` is the element type, `ctx.IsCollectionElement` is `true`, and `ctx.ContainerType` is the collection type. `ctx.CurrentDepth` starts at zero. A resolver can return `TableLayoutResult.None` to continue to the next rule.

```csharp
var options = new TableConfig().SetLayoutWhen(
    ctx => ctx.IsCollectionElement && ctx.Type == typeof(Address),
    new TableLayoutResult
    {
        Layout = TableLayout.Horizontal,
        ShowRowIndices = false,
        ShowRowSeparators = true
    });

var addresses = new[] { home, new Address("Bag End", "Hobbiton") };
addresses.Dump(tableConfig: options);
```

`TableLayoutResult` can override `ShowRowIndices`, `ShowMemberTypes`, `ShowRowSeparators`, and `ShowTableHeaders`. Each option follows the same precedence as the layout. For example, setting only `TableLayout` on a call keeps the row separators requested by an inherited rule. At most one rule per configuration contributes settings.

---

## Examples

### Change Border Style

Fix terminal rendering issues by changing the border style:

```csharp
// For terminals with Unicode issues (VS Code, some Windows Terminal fonts)
// Use ASCII for maximum compatibility
obj.Dump(tableConfig: new TableConfig { BorderStyle = TableBorderStyle.Ascii });

// Use Square instead of Rounded if only corners are broken
obj.Dump(tableConfig: new TableConfig { BorderStyle = TableBorderStyle.Square });
```

Set globally to fix all dumps:

```csharp
// Fix for entire application
DumpConfig.Default.TableConfig.BorderStyle = TableBorderStyle.Ascii;

// All dumps now use ASCII borders
myObject.Dump();
```

### Show Row Separators

Add horizontal lines between rows for better readability:

```csharp
obj.Dump(tableConfig: new TableConfig { ShowRowSeparators = true });
```

### Show Member Types

Display a column showing the type of each member:

```csharp
obj.Dump(tableConfig: new TableConfig { ShowMemberTypes = true });
```

### Combined: Row Separators and Member Types

```csharp
obj.Dump(tableConfig: new TableConfig 
{ 
    ShowRowSeparators = true, 
    ShowMemberTypes = true 
});
```

![Row separators and member types](https://raw.githubusercontent.com/MoaidHathot/Dumpify/main/assets/screenshots/row-separator.png)

### Hide Table Headers

```csharp
obj.Dump(tableConfig: new TableConfig { ShowTableHeaders = false });
```

### Hide Array Indices

```csharp
var arr = new[] { "a", "b", "c" };
arr.Dump(tableConfig: new TableConfig { ShowRowIndices = false });
```

### Expand Tables

Make tables expand to fill available width:

```csharp
obj.Dump(tableConfig: new TableConfig { ExpandTables = true });
```

### Prevent Column Wrapping

Keep text on single lines (may cause horizontal scrolling):

```csharp
obj.Dump(tableConfig: new TableConfig { NoColumnWrapping = true });
```

### Global Table Configuration

```csharp
// Set globally
DumpConfig.Default.TableConfig.ShowRowSeparators = true;
DumpConfig.Default.TableConfig.ShowMemberTypes = true;

// All dumps now use these settings
myObject.Dump();
```

### Complete Table Configuration

```csharp
var tableConfig = new TableConfig
{
    ShowRowIndices = true,
    ShowTableHeaders = true,
    ShowRowSeparators = true,
    ShowMemberTypes = true,
    ExpandTables = false,
    NoColumnWrapping = false,
    BorderStyle = TableBorderStyle.Rounded
};

obj.Dump(tableConfig: tableConfig);
```

---

## Use Cases

### Detailed Object Inspection

For detailed inspection, enable all display options:

```csharp
obj.Dump(tableConfig: new TableConfig 
{ 
    ShowRowSeparators = true,
    ShowMemberTypes = true,
    ShowTableHeaders = true,
    ShowRowIndices = true
});
```

### Compact Output

For minimal output, disable extra information:

```csharp
obj.Dump(tableConfig: new TableConfig 
{ 
    ShowTableHeaders = false,
    ShowRowIndices = false,
    ShowMemberTypes = false
});
```

---

## Troubleshooting Terminal Display Issues

If table borders appear as garbled characters or question marks, your terminal or font may not support the Unicode box-drawing characters used by the default `Rounded` border style.

### VS Code Terminal

VS Code's integrated terminal may not render rounded corners correctly with some fonts:

```csharp
// Option 1: Use ASCII borders (maximum compatibility)
DumpConfig.Default.TableConfig.BorderStyle = TableBorderStyle.Ascii;

// Option 2: Use Square borders (works with most fonts)
DumpConfig.Default.TableConfig.BorderStyle = TableBorderStyle.Square;
```

### Windows Terminal

If corners display incorrectly but other borders are fine:

```csharp
// Square borders use simpler Unicode characters
DumpConfig.Default.TableConfig.BorderStyle = TableBorderStyle.Square;
```

### CI/CD Logs

For build logs and CI environments where rendering may vary:

```csharp
DumpConfig.Default.TableConfig.BorderStyle = TableBorderStyle.Ascii;
```

---

## See Also

- [Configuration Overview](index.md)
- [Global Configuration](global-configuration.md)
- [TruncationConfig](truncation-config.md) - Configure collection truncation
- [Collections Feature](../features/collections.md)

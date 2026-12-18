---
layout: default
title: Labels
parent: Features
nav_order: 4
---

# Labels

Labels identify individual dumps. By default, the label appears once, centered below the output.

## Basic Usage

Add a label by passing a string as the first parameter:

```csharp
42.Dump("Tag");
```

```text
╭───────╮
│ 42    │
╰───────╯
   Tag
```

---

## Position and alignment

Use `LabelConfig` to position and style explicit and automatic labels. The same options work on all five dump methods.

| Property | Values | Default |
|---|---|---|
| `Position` | `LabelPosition.Bottom`, `LabelPosition.Top` | `Bottom` |
| `Alignment` | `LabelAlignment.Left`, `LabelAlignment.Center`, `LabelAlignment.Right` | `Center` |
| `Style` | `LabelStyle.Auto`, `LabelStyle.Plain`, `LabelStyle.Rule` | `Auto` |
| `RuleCharacter` | A single display-cell character, or `null` to follow the table border | `null` |
| `Width` | `LabelWidth.Output`, `LabelWidth.Table` | `Output` |

`Top` places the label above the entire dump. By default it stays centered and uses a horizontal rule to distinguish it from the type name, even without colors:

```csharp
var frodo = new Person("Frodo", 50);
frodo.Dump("Hobbit", labelConfig: new LabelConfig { Position = LabelPosition.Top });

public record Person(string Name, int Age);
```

```text
───── Hobbit ─────
      Person
╭──────┬─────────╮
│ Name │ Value   │
├──────┼─────────┤
│ Name │ "Frodo" │
│ Age  │ 50      │
╰──────┴─────────╯
```

Set defaults at startup and override just the properties you need for a single dump:

```csharp
DumpConfig.Default.LabelConfig.Position = LabelPosition.Top;
DumpConfig.Default.LabelConfig.Alignment = LabelAlignment.Left;
DumpConfig.Default.LabelConfig.Style = LabelStyle.Plain;

42.Dump("Tag"); // Top left
42.Dump("Tag", labelConfig: new LabelConfig { Alignment = LabelAlignment.Right }); // Top right
```

## Heading rules

- `Auto` uses a rule above the dump and plain text below it.
- `Plain` shows the text alone at either position.
- `Rule` requests a rule at either position. Left and right headings are inset by two strokes. The rule follows the border style (`─`, `━`, `═`, or `-`) unless you set `RuleCharacter`. A control, whitespace or double-width character falls back to the border.

```csharp
42.Dump("Tag", labelConfig: new LabelConfig
{
    Position = LabelPosition.Bottom,
    Style = LabelStyle.Rule,
    RuleCharacter = '=',
});
```

```text
╭───────╮
│ 42    │
╰───────╯
== Tag ==
```

The rule can extend past the table if the label and its decorations fit the output. If the label spans multiple lines or there isn't room for a rule, Dumpify shows the label as plain text. A rule never forces the text to wrap or lose characters.

## Label width

Alignment is relative to the rendered table. With `LabelWidth.Output`, a plain label wider than the table starts at its left edge and can use the full output width. It wraps without widening the table or adding an ellipsis. For example, `42.Dump("The Answer")` with the default settings prints:

```text
╭───────╮
│ 42    │
╰───────╯
The Answer
```

For the **0.8.0 caption behavior**, use `LabelWidth.Table`. Labels wrap within the table and words wider than the table end with `…`. Rules stay within the table too.

```csharp
// For one dump
42.Dump("The Answer", labelConfig: new LabelConfig { Width = LabelWidth.Table });

// Or for all dumps, including automatic labels
DumpConfig.Default.LabelConfig.Width = LabelWidth.Table;
```

```text
╭───────╮
│ 42    │
╰───────╯
  The
 Answer
```

Label text is literal, so square brackets in expressions are safe. Use [`ColorConfig.LabelValueColor`](../configuration/color-config.md) to change its color. `LabelConfig` does not enable automatic labels.

---

## Label Parameter

All dump methods accept an optional `label` parameter:

```csharp
// Dump
myObject.Dump(label: "My Label");
myObject.Dump("My Label");  // Shorthand

// DumpConsole
myObject.DumpConsole("Console Output");

// DumpDebug
myObject.DumpDebug("Debug Data");

// DumpTrace
myObject.DumpTrace("Trace Info");

// DumpText
string text = myObject.DumpText("Text Output");
```

---

## Auto Labels

Enable automatic labels based on the calling expression:

```csharp
DumpConfig.Default.UseAutoLabels = true;

// Now the variable name becomes the label
customerData.Dump();        // Label: "customerData"
GetUser().Dump();           // Label: "GetUser()"
users.Where(x => x.Active).Dump();  // Label: "users.Where(x => x.Active)"
```

### How It Works

Auto labels use the `[CallerArgumentExpression]` attribute (C# 10+) to capture the expression being dumped.

### Disabling for Specific Calls

Even with auto labels enabled, you can override with an explicit label:

```csharp
DumpConfig.Default.UseAutoLabels = true;

// Auto label: "complexExpression"
complexExpression.Dump();

// Explicit label overrides
complexExpression.Dump("My Custom Label");

// Suppress the captured expression for this call
complexExpression.Dump(autoLabel: null);
```

---

## Use Cases

### Debugging LINQ Pipelines

```csharp
var result = users
    .Dump("All Users")
    .Where(u => u.IsActive)
    .Dump("Active Users")
    .OrderBy(u => u.Name)
    .Dump("Sorted Users")
    .Take(10)
    .Dump("Top 10")
    .ToList();
```

### Comparing Before/After

```csharp
data.Dump("Before Processing");

ProcessData(data);

data.Dump("After Processing");
```

### Tracking Variables

```csharp
for (int i = 0; i < 3; i++)
{
    var item = GetItem(i);
    item.Dump($"Item {i}");
}
```

### Method Inputs/Outputs

```csharp
public Result ProcessOrder(Order order)
{
    order.Dump("Input Order");
    
    var result = DoProcessing(order);
    
    result.Dump("Processing Result");
    return result;
}
```

---

## Dynamic Labels

Labels can be computed at runtime:

```csharp
// Include timestamp
myObject.Dump($"Data at {DateTime.Now:HH:mm:ss}");

// Include context
myObject.Dump($"User {userId} Profile");

// Include count
users.Dump($"Users ({users.Count} total)");
```

---

## Labels with String Interpolation

```csharp
var customerId = 123;
var customer = GetCustomer(customerId);
customer.Dump($"Customer #{customerId}");
```

---

## No Label

To dump without any label:

```csharp
// With automatic labels disabled (the default)
myObject.Dump();

// Even when automatic labels are enabled
myObject.Dump(autoLabel: null);
```

---

## Multi-line Labels

While not common, labels can contain newlines:

```csharp
myObject.Dump("Customer Data\nRetrieved from Database");
```

---

## Labels in DumpText

Labels are included in the text output:

```csharp
string output = myObject.DumpText("API Response");
Console.WriteLine(output);

// Or write to file
File.WriteAllText("dump.txt", myObject.DumpText("Debug Output"));
```

---

## Best Practices

### Be Descriptive

```csharp
// Good: Describes what the data represents
orders.Dump("Pending Orders from Last 24 Hours");

// Less helpful
orders.Dump("Data");
```

### Include Context

```csharp
// Include relevant IDs or identifiers
order.Dump($"Order {order.Id}");
user.Dump($"User: {user.Email}");
```

### Use Auto Labels During Development

```csharp
// Enable at the start of your debug session
DumpConfig.Default.UseAutoLabels = true;

// Now you don't need to type labels manually
suspiciousVariable.Dump();  // Auto-labeled!
```

### Remove or Reduce Labels in Production

If using Dump for logging in production, consider whether labels add value or just noise.

---

## See Also

- [Extension Methods](../api-reference/dump-extensions.md) - Label parameter details
- [DumpConfig Reference](../api-reference/dump-config.md) - UseAutoLabels setting
- [Basic Usage Examples](../examples/basic-usage.md)
- [Features Overview](./index.md)

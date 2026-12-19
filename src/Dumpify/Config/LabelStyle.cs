namespace Dumpify;

/// <summary>How to distinguish a dump's label from its type name.</summary>
public enum LabelStyle
{
    /// <summary>A rule above the dump, plain text below it.</summary>
    Auto,

    /// <summary>Display just the label text.</summary>
    Plain,

    /// <summary>Place the label on a horizontal rule when it fits on one line.</summary>
    Rule,
}

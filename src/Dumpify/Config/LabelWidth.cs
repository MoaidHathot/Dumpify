namespace Dumpify;

/// <summary>Available space for the label, independent of the table layout.</summary>
public enum LabelWidth
{
    /// <summary>Wrap at the output width without dropping characters.</summary>
    Output,

    /// <summary>Wrap at the table width and ellipsize longer words, as in Dumpify 0.8.0.</summary>
    Table,
}

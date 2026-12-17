namespace Dumpify;

/// <summary>Controls the placement of explicit and automatic dump labels.</summary>
public class LabelConfig : ConfigBase<LabelConfig>
{
    /// <summary>Where to place the label relative to the dump. Defaults to Bottom.</summary>
    public TrackableProperty<LabelPosition> Position { get; set; } = new(LabelPosition.Bottom);

    /// <summary>How to align the label relative to the table. Defaults to Center at either position.</summary>
    public TrackableProperty<LabelAlignment> Alignment { get; set; } = new(LabelAlignment.Center);

    /// <inheritdoc />
    protected override LabelConfig MergeOverride(LabelConfig overrideConfig)
    {
        return new LabelConfig
        {
            Position = MergeTracked(Position, overrideConfig.Position),
            Alignment = MergeTracked(Alignment, overrideConfig.Alignment),
        };
    }
}

namespace Dumpify;

/// <summary>Controls the placement and appearance of explicit and automatic dump labels.</summary>
public class LabelConfig : ConfigBase<LabelConfig>
{
    /// <summary>Where to place the label relative to the dump. Defaults to Bottom.</summary>
    public TrackableProperty<LabelPosition> Position { get; set; } = new(LabelPosition.Bottom);

    /// <summary>How to align the label relative to the table. Defaults to Center at either position.</summary>
    public TrackableProperty<LabelAlignment> Alignment { get; set; } = new(LabelAlignment.Center);

    /// <summary>Defaults to Auto: a heading rule at the top and plain text at the bottom.</summary>
    public TrackableProperty<LabelStyle> Style { get; set; } = new(LabelStyle.Auto);

    /// <summary>Single-cell character for a heading rule. By default, follow the table border.</summary>
    public TrackableProperty<char?> RuleCharacter { get; set; } = new(null);

    /// <summary>Where to wrap the label. Defaults to the available output width.</summary>
    public TrackableProperty<LabelWidth> Width { get; set; } = new(LabelWidth.Output);

    /// <inheritdoc />
    protected override LabelConfig MergeOverride(LabelConfig overrideConfig)
    {
        return new LabelConfig
        {
            Position = MergeTracked(Position, overrideConfig.Position),
            Alignment = MergeTracked(Alignment, overrideConfig.Alignment),
            Style = MergeTracked(Style, overrideConfig.Style),
            RuleCharacter = MergeTracked(RuleCharacter, overrideConfig.RuleCharacter),
            Width = MergeTracked(Width, overrideConfig.Width),
        };
    }
}

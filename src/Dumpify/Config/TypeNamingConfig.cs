namespace Dumpify;

public class TypeNamingConfig : ConfigBase<TypeNamingConfig>
{
    public TrackableProperty<bool> UseAliases { get; set; } = new(true);
    public TrackableProperty<bool> UseFullName { get; set; } = new(false);
    public TrackableProperty<bool> ShowTypeNames { get; set; } = new(true);
    public TrackableProperty<bool> SimplifyAnonymousObjectNames { get; set; } = new(true);
    public TrackableProperty<bool> SeparateTypesWithSpace { get; set; } = new(true);

    /// <inheritdoc />
    protected override TypeNamingConfig MergeOverride(TypeNamingConfig overrideConfig)
    {
        return new TypeNamingConfig
        {
            UseAliases = MergeTracked(UseAliases, overrideConfig.UseAliases),
            UseFullName = MergeTracked(UseFullName, overrideConfig.UseFullName),
            ShowTypeNames = MergeTracked(ShowTypeNames, overrideConfig.ShowTypeNames),
            SimplifyAnonymousObjectNames = MergeTracked(SimplifyAnonymousObjectNames, overrideConfig.SimplifyAnonymousObjectNames),
            SeparateTypesWithSpace = MergeTracked(SeparateTypesWithSpace, overrideConfig.SeparateTypesWithSpace),
        };
    }
}

namespace GlimmerWorks.Engine.Configuration;

/// <summary>
/// <para>PreferenceGroup</para>
/// <para>设置页中的一个分组。</para>
/// </summary>
public sealed class PreferenceGroup
{
    public required string Key { get; init; }

    public required string LabelKey { get; init; }

    public int Order { get; set; }

    public List<PreferenceEntry> Items { get; } = [];
}

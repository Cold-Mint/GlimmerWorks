using GlimmerWorks.Core.Attributes;
using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Core.Mods.Resources.String;

/// <summary>
/// <para>TagStringResources</para>
/// <para>标签字符串资源</para>
/// </summary>
[UsedImplicitly]
[DataPackResource("tag_string", autoDeserialization: false)]
public class TagStringResource : Resource
{
    [UsedImplicitly]
    [TomlPropertyName("value")]
    public string Value { get; set; } = string.Empty;

    public override string GetDisplayName(AppContext appContext)
    {
        return Value;
    }
}
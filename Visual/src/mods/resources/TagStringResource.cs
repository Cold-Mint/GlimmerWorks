using GlimmerWorks.Shared.Attributes;
using GlimmerWorks.Shared.Resources;
using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Visual.Mods.Resources;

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
}
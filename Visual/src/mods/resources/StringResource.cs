using GlimmerWorks.Shared.Attributes;
using GlimmerWorks.Shared.Resources;
using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Visual.Mods.Resources;

/// <summary>
/// <para>StringResources</para>
/// <para>字符串资源</para>
/// </summary>
[DataPackResource("strings", autoDeserialization: false)]
public class StringResource : Resource
{
    [UsedImplicitly]
    [TomlPropertyName("value")]
    public string Value { get; set; } = string.Empty;
}
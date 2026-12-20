using GlimmerWorks.Core.Attributes;
using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Core.Mods.Resources;

/// <summary>
/// <para>DimensionResource</para>
/// <para>维度资源</para>
/// </summary>
[UsedImplicitly]
[DataPackResource("dimension")]
public class DimensionResource : Resource
{
    /// <summary>
    /// <para>AllowAsStarting</para>
    /// <para>是否可以作为新世界的起始维度</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("allow_as_starting")]
    public bool AllowAsStarting { get; set; }
}
using GlimmerWorks.Shared.Attributes;
using GlimmerWorks.Shared.Resources;
using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Core.Mods.Resources;

[UsedImplicitly]
[DataPackResource("tile")]
public class TileResource : Resource
{
    /// <summary>
    /// <para>Hardness</para>
    /// <para>硬度</para>
    /// </summary>
    /// <remarks>
    ///<para>If the hardness is 0 or less than 0, it indicates that it is indestructible.</para>
    ///<para>如果硬度为0或者小于0，那么表示不可破坏。</para>
    /// </remarks>
    [UsedImplicitly]
    [TomlPropertyName("hardness")]
    public int Hardness { get; set; }
}
using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Core.Mods.Resources.Visual;

/// <summary>
/// <para>A serializable 2D vector used by data-pack resources.</para>
/// <para>数据包资源使用的可序列化二维向量。</para>
/// </summary>
[UsedImplicitly]
public sealed class Vector2DResource
{
    [UsedImplicitly]
    [TomlPropertyName("x")]
    public float X { get; set; }

    [UsedImplicitly]
    [TomlPropertyName("y")]
    public float Y { get; set; }
}

using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Game.Graphics;

/// <summary>
/// <para>A named RGBA color asset.</para>
/// <para>一个命名的 RGBA 颜色资源。</para>
/// </summary>
public sealed class ColorAsset
{
    /// <summary>
    /// <para>Red channel, clamped to [0, 255] when converted.</para>
    /// <para>红色通道，转换时限制到 [0, 255]。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("r")]
    public int R { get; set; } = 255;

    /// <summary>
    /// <para>Green channel, clamped to [0, 255] when converted.</para>
    /// <para>绿色通道，转换时限制到 [0, 255]。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("g")]
    public int G { get; set; } = 255;

    /// <summary>
    /// <para>Blue channel, clamped to [0, 255] when converted.</para>
    /// <para>蓝色通道，转换时限制到 [0, 255]。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("b")]
    public int B { get; set; } = 255;

    /// <summary>
    /// <para>Alpha channel, clamped to [0, 255] when converted.</para>
    /// <para>Alpha 通道，转换时限制到 [0, 255]。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("a")]
    public int A { get; set; } = 255;

    /// <summary>
    /// <para>Convert the asset to a runtime color.</para>
    /// <para>把资源转换为运行时颜色。</para>
    /// </summary>
    public GlimmerWorks.Engine.Mods.Color ToColor()
    {
        return new GlimmerWorks.Engine.Mods.Color(
            Math.Clamp(R, 0, 255),
            Math.Clamp(G, 0, 255),
            Math.Clamp(B, 0, 255),
            Math.Clamp(A, 0, 255));
    }
}

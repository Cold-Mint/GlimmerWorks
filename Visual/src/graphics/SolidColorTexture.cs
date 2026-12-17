using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Visual.Graphics;

/// <summary>
/// <para>SolidColorTexture</para>
/// <para>纯色纹理定义。</para>
/// </summary>
public sealed class SolidColorTexture
{
    /// <summary>
    /// <para>Red channel, clamped to [0, 255].</para>
    /// <para>红色通道，运行时限制到 [0, 255]。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("r")]
    public int R { get; set; } = 255;

    /// <summary>
    /// <para>Green channel, clamped to [0, 255].</para>
    /// <para>绿色通道，运行时限制到 [0, 255]。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("g")]
    public int G { get; set; } = 255;

    /// <summary>
    /// <para>Blue channel, clamped to [0, 255].</para>
    /// <para>蓝色通道，运行时限制到 [0, 255]。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("b")]
    public int B { get; set; } = 255;

    /// <summary>
    /// <para>Alpha channel, clamped to [0, 255]. 0 is fully transparent.</para>
    /// <para>Alpha 通道，运行时限制到 [0, 255]。0 表示完全透明。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("a")]
    public int A { get; set; } = 255;

    /// <summary>
    /// <para>Width</para>
    /// <para>纹理宽度</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("width")]
    public int Width { get; set; } = 1;

    /// <summary>
    /// <para>Height</para>
    /// <para>纹理高度</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("height")]
    public int Height { get; set; } = 1;
}

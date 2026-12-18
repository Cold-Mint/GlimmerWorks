using JetBrains.Annotations;
using Tomlyn.Serialization;
using GlimmerWorks.Core.Mods.Resources.Visual;

namespace GlimmerWorks.Core.Mods.Resources.Tile;

/// <summary>
/// <para>MaterialLayer</para>
/// <para>材质图层</para>
/// </summary>
[UsedImplicitly]
public class MaterialLayer
{
    /// <summary>
    /// <para>The material reference for this layer.</para>
    /// <para>该图层的材质引用。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("material")]
    public ResourceRef Material { get; set; } = new();

    /// <summary>
    /// <para>Draw offset, unit pixels; 1 = 1 pixel, not 1 tile.</para>
    /// <para>绘制偏移，单位像素；1 表示 1 像素，不是 1 个瓦片。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("offset_pixels")]
    public Vector2DResource OffsetPixels { get; set; } = new();
}

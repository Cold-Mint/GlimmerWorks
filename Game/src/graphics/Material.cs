using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Game.Graphics.Pipeline;
using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Game.Graphics;

/// <summary>
/// <para>A material asset: a texture plus the pipeline used to draw it.</para>
/// <para>材质资产：一张纹理与用于绘制它的管线。</para>
/// </summary>
public sealed class Material
{
    /// <summary>
    /// <para>The resolved texture.</para>
    /// <para>解析后的纹理。</para>
    /// </summary>
    public TextureData? Texture { get; set; }

    /// <summary>
    /// <para>The resolved pipeline.</para>
    /// <para>解析后的管线。</para>
    /// </summary>
    public GraphicsPipeline? Pipeline { get; set; }

    /// <summary>
    /// <para>Optional default tint. Used when a draw call does not pass its own tint.</para>
    /// <para>可选的默认染色。绘制调用没有传入染色时使用。</para>
    /// </summary>
    public GlimmerWorks.Engine.Mods.Color? Tint { get; set; }

    /// <summary>
    /// <para>Light emitted by this material. Tiles, items and entities inherit it.</para>
    /// <para>该材质发出的光照。瓦片、物品和实体默认继承。</para>
    /// </summary>
    public ResolvedLightEmission Light { get; set; }
}

/// <summary>
/// <para>The TOML representation of a material asset.</para>
/// <para>材质资产的 TOML 表示。</para>
/// </summary>
public sealed class MaterialDefinition
{
    /// <summary>
    /// <para>The texture reference.</para>
    /// <para>纹理引用。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("texture")]
    public ResourceRef? Texture { get; set; }

    /// <summary>
    /// <para>The pipeline reference.</para>
    /// <para>管线引用。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("pipeline")]
    public ResourceRef? Pipeline { get; set; }

    /// <summary>
    /// <para>Optional default tint color reference.</para>
    /// <para>可选的默认染色颜色引用。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("tint")]
    public ResourceRef? Tint { get; set; }

    /// <summary>
    /// <para>Inline light emitted by this material.</para>
    /// <para>该材质的内联光照。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("light")]
    public LightEmissionDefinition? Light { get; set; }

    /// <summary>
    /// <para>Optional reference to a reusable light asset.</para>
    /// <para>可选：引用可复用的 light 资产。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("light_ref")]
    public ResourceRef? LightRef { get; set; }
}
using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Core.Mods.Resources.Visual;

/// <summary>
/// <para>
/// A light emission definition shared by tiles, materials, items, entities and
/// reusable <c>lights/</c> assets.
/// </para>
/// <para>
/// 瓦片、材质、物品、实体以及可复用 <c>lights/</c> 资产共用的光照定义。
/// </para>
/// </summary>
/// <remarks>
/// <para>
/// <see cref="Range"/> uses <c>-1</c> to mean "inherit" (a tile inherits from its
/// material layers), <c>0</c> to mean "explicitly disabled", and a positive value
/// to emit light. The maximum propagation range is 15 tiles.
/// </para>
/// <para>
/// <see cref="Range"/> 为 <c>-1</c> 表示继承（瓦片继承材质层），为 <c>0</c> 表示显式关闭，
/// 大于 0 表示发光。最大传播半径为 15 格。
/// </para>
/// </remarks>
[UsedImplicitly]
public sealed class LightEmissionDefinition
{
    /// <summary>
    /// <para>The maximum light level and propagation range in tiles.</para>
    /// <para>最大光照等级与传播半径（瓦片）。</para>
    /// </summary>
    public const int MaxLevel = 15;

    /// <summary>
    /// <para>The default <see cref="Range"/> value that means "inherit".</para>
    /// <para>表示“继承”的默认 <see cref="Range"/> 值。</para>
    /// </summary>
    public const float InheritRange = -1.0F;

    /// <summary>
    /// <para>Light range in tiles. <c>-1</c> inherits, <c>0</c> disables.</para>
    /// <para>光照半径（瓦片）。<c>-1</c> 表示继承，<c>0</c> 表示关闭。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("range")]
    public float Range { get; set; } = InheritRange;

    /// <summary>
    /// <para>Brightness multiplier in the [0, 1] range.</para>
    /// <para>亮度倍率，范围 [0, 1]。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("intensity")]
    public float Intensity { get; set; } = 1.0F;

    /// <summary>
    /// <para>Optional flicker amplitude in the [0, 1] range. Zero disables flicker.</para>
    /// <para>可选闪烁幅度，范围 [0, 1]。为 0 时不闪烁。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("flicker")]
    public float Flicker { get; set; }

    /// <summary>
    /// <para>Flicker speed in radians per second.</para>
    /// <para>闪烁速度，单位为弧度/秒。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("flicker_speed")]
    public float FlickerSpeed { get; set; } = 1.0F;

    /// <summary>
    /// <para>Light color.</para>
    /// <para>光照颜色。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("color")]
    public LightColorResource Color { get; set; } = new();

    /// <summary>
    /// <para>Whether this definition inherits its light from an outer definition.</para>
    /// <para>该定义是否从外层定义继承光照。</para>
    /// </summary>
    public bool IsInheriting => Range < 0.0F;

    /// <summary>
    /// <para>Whether this definition explicitly disables light emission.</para>
    /// <para>该定义是否显式关闭光照。</para>
    /// </summary>
    public bool IsDisabled => Range >= 0.0F && Range < 0.0001F;

    /// <summary>
    /// <para>Whether this definition emits light.</para>
    /// <para>该定义是否发光。</para>
    /// </summary>
    public bool IsEmitting => Range > 0.0001F;

    /// <summary>
    /// <para>The resolved integer light level (0 when disabled).</para>
    /// <para>解析后的整数光照等级（关闭时为 0）。</para>
    /// </summary>
    public int Level => IsEmitting
        ? System.Math.Clamp((int)System.MathF.Round(Range), 1, MaxLevel)
        : 0;

    /// <summary>
    /// <para>Resolve the definition into runtime light values.</para>
    /// <para>把定义解析为运行时光照值。</para>
    /// </summary>
    public ResolvedLightEmission Resolve()
    {
        if (!IsEmitting)
        {
            return ResolvedLightEmission.None;
        }

        var intensity = System.Math.Clamp(Intensity, 0.0F, 1.0F);
        return new ResolvedLightEmission(
            Level,
            System.Math.Clamp(Color.R / 255.0F, 0.0F, 1.0F) * intensity,
            System.Math.Clamp(Color.G / 255.0F, 0.0F, 1.0F) * intensity,
            System.Math.Clamp(Color.B / 255.0F, 0.0F, 1.0F) * intensity,
            System.Math.Clamp(Flicker, 0.0F, 1.0F),
            System.MathF.Max(0.0F, FlickerSpeed));
    }
}

/// <summary>
/// <para>An RGB light color in TOML.</para>
/// <para>TOML 中的 RGB 光照颜色。</para>
/// </summary>
[UsedImplicitly]
public sealed class LightColorResource
{
    [UsedImplicitly]
    [TomlPropertyName("r")]
    public int R { get; set; } = 255;

    [UsedImplicitly]
    [TomlPropertyName("g")]
    public int G { get; set; } = 255;

    [UsedImplicitly]
    [TomlPropertyName("b")]
    public int B { get; set; } = 255;
}

/// <summary>
/// <para>A resolved light emission used by the lighting runtime.</para>
/// <para>光照运行时使用的已解析光照。</para>
/// </summary>
public readonly record struct ResolvedLightEmission(int Level, float Red, float Green, float Blue,
    float Flicker, float FlickerSpeed)
{
    /// <summary>
    /// <para>No light.</para>
    /// <para>不发光。</para>
    /// </summary>
    public static ResolvedLightEmission None => default;

    /// <summary>
    /// <para>Whether this light emits any visible channel.</para>
    /// <para>该光照是否至少有一个可见颜色通道。</para>
    /// </summary>
    public bool IsEmitting => Level > 0 && (Red > 0.0F || Green > 0.0F || Blue > 0.0F);

    /// <summary>
    /// <para>A rough brightness value used to compare light definitions.</para>
    /// <para>用于比较光照定义的粗略亮度。</para>
    /// </summary>
    public float Brightness => Red + Green + Blue;
}

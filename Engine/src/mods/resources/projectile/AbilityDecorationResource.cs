using GlimmerWorks.Engine.Attributes;
using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Engine.Mods.Resources.Projectile;

/// <summary>
/// <para>
/// Decoration resource that modifies common attributes of the target ability item resource.
/// Unset/neutral fields leave the target value unchanged.
/// </para>
/// <para>
/// 修改目标能力物品资源通用属性的装饰资源。未设置或中性字段保持目标值不变。
/// </para>
/// </summary>
[UsedImplicitly]
[DataPackResource("ability_decoration_item")]
public class AbilityDecorationResource : AbilityItemResource
{
    /// <summary>
    /// <para>Multiplier applied to the target ability's cooldown before the delta is added.</para>
    /// <para>在加上冷却变化量之前，作用于目标能力冷却时间的倍率。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("cooldown_ticks_multiplier")]
    public float CooldownTicksMultiplier { get; set; } = 1.0F;

    /// <summary>
    /// <para>
    /// Added to the target ability's cooldown after the multiplier is applied. Negative
    /// values reduce the cooldown.
    /// </para>
    /// <para>
    /// 在应用倍率后增加到目标能力冷却时间。负数减少冷却。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("cooldown_ticks_delta")]
    public int CooldownTicksDelta { get; set; }

    /// <summary>
    /// <para>Added to the target ability's durability cost per use.</para>
    /// <para>增加到目标能力每次使用的耐久消耗。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("durability_per_use_delta")]
    public float DurabilityPerUseDelta { get; set; }

    /// <summary>
    /// <para>Added to the target ability's durability decay per tick.</para>
    /// <para>增加到目标能力每 Tick 的耐久损耗。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("durability_decay_per_tick_delta")]
    public float DurabilityDecayPerTickDelta { get; set; }
}

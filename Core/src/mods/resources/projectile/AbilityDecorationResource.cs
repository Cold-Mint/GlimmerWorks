using GlimmerWorks.Core.Attributes;
using GlimmerWorks.Core.Mods.Resources.Item;
using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Core.Mods.Resources.Projectile;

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

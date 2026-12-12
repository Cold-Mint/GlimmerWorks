using GlimmerWorks.Engine.Attributes;
using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Engine.Mods.Resources;

/// <summary>
/// <para>An item that can contain ability items.</para>
/// <para>可以容纳能力物品的可组合物品。</para>
/// </summary>
[UsedImplicitly]
[DataPackResource("composable_item")]
public class ComposableItemResource : ItemResource
{
    /// <summary>
    /// <para>Maximum number of ability items a composable item can contain.</para>
    /// <para>可组合物品最多可以容纳的能力物品数量。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("max_ability_slots")]
    public int MaxAbilitySlots { get; set; } = 1;
}

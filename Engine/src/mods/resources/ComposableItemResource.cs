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
    /// <para>Create a composable item resource with default durability.</para>
    /// <para>创建默认带有耐久度的可组合物品资源。</para>
    /// </summary>
    public ComposableItemResource()
    {
        MaxDurability = 100.0F;
    }

    /// <summary>
    /// <para>Maximum number of ability items a composable item can contain.</para>
    /// <para>可组合物品最多可以容纳的能力物品数量。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("max_ability_slots")]
    public int MaxAbilitySlots { get; set; } = 1;

    /// <summary>
    /// <para>The prompt sound played when it returns false upon execution</para>
    /// <para>当执行时返回false时播放的提示音</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("error_sound")]
    public ResourceRef ErrorSound { get; set; } = new();

    public override void BeforeRegister(string selfPackId)
    {
        base.BeforeRegister(selfPackId);
        SetRequesterPackId(ErrorSound, selfPackId);
    }
}

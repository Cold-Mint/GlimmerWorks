using GlimmerWorks.Engine.Attributes;
using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Engine.Mods.Resources;

/// <summary>
/// <para>
/// A data-driven item instance preset. The layout matches the item data stored in save
/// files: an item reference, a count, and optional abilities for a composable item.
/// </para>
/// <para>
/// 数据驱动的物品实例预设。结构与存档中的物品数据一致：物品引用、数量和可选的能力列表。
/// </para>
/// </summary>
[UsedImplicitly]
[DataPackResource("item_preset")]
public class ItemPresetResource : Resource
{
    /// <summary>
    /// <para>The base item reference.</para>
    /// <para>基础物品引用。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("item")]
    public ResourceRef Item { get; set; } = new();

    /// <summary>
    /// <para>The number of items in the preset stack.</para>
    /// <para>预设物品堆叠数量。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("count")]
    public int Count { get; set; } = 1;

    /// <summary>
    /// <para>Ability items inserted into the base composable item.</para>
    /// <para>插入基础可组合物品的能力物品。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("abilities")]
    public List<ResourceRef> Abilities { get; set; } = [];

    /// <summary>
    /// <para>Optional custom item name.</para>
    /// <para>可选的物品自定义名称。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("custom_name")]
    public string CustomName { get; set; } = string.Empty;

    public override void BeforeRegister(string selfPackId)
    {
        base.BeforeRegister(selfPackId);
        SetRequesterPackId(Item, selfPackId);
        foreach (var ability in Abilities)
        {
            SetRequesterPackId(ability, selfPackId);
        }
    }

    private static void SetRequesterPackId(ResourceRef resourceRef, string selfPackId)
    {
        if (!string.IsNullOrEmpty(resourceRef.ResourceType) || !string.IsNullOrEmpty(resourceRef.ResourceId))
        {
            resourceRef.RequesterPackId = selfPackId;
        }
    }
}

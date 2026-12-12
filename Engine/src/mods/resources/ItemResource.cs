using System.Reflection;
using GlimmerWorks.Engine.Attributes;
using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Engine.Mods.Resources;

/// <summary>
/// <para>ItemResource</para>
/// <para>物品资源。</para>
/// </summary>
[UsedImplicitly]
public abstract class ItemResource : Resource
{
    /// <summary>
    /// <para>Material layers used to draw the item, in draw order.</para>
    /// <para>用于绘制物品的材质图层，按绘制顺序排列。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("material_layers")]
    public List<MaterialLayer> MaterialLayerList { get; set; } = [];

    /// <summary>
    /// <para>Tags used by recipes and other matching rules. An item can have multiple tags.</para>
    /// <para>供配方和其他匹配规则使用的标签。一个物品可以拥有多个标签。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("tags")]
    public List<string> Tags { get; set; } = [];

    /// <summary>
    /// <para>ItemRarity</para>
    /// <para>物品稀有度</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("item_rarity")]
    public ItemRarity ItemRarity { get; set; } = ItemRarity.Common;

    /// <summary>
    /// <para>The data-pack resource type declared by this item class.</para>
    /// <para>该物品类声明的数据包资源类型。</para>
    /// </summary>
    public string ResourceTypeName =>
        GetType().GetCustomAttribute<DataPackResourceAttribute>()?.ResourceType ?? string.Empty;

    /// <summary>
    /// <para>Whether this item has the given tag. Tags are case-insensitive and trimmed.</para>
    /// <para>该物品是否拥有指定标签。标签不区分大小写，并会忽略首尾空白。</para>
    /// </summary>
    public bool HasTag(string? tag)
    {
        var expected = tag?.Trim();
        if (string.IsNullOrEmpty(expected))
        {
            return false;
        }

        foreach (var itemTag in Tags)
        {
            if (string.Equals(itemTag.Trim(), expected, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    public override void BeforeRegister(string selfPackId)
    {
        base.BeforeRegister(selfPackId);
        foreach (var layer in MaterialLayerList)
        {
            SetRequesterPackId(layer.Material, selfPackId);
        }
    }

    protected static void SetRequesterPackId(ResourceRef resourceRef, string selfPackId)
    {
        if (!string.IsNullOrEmpty(resourceRef.ResourceType) || !string.IsNullOrEmpty(resourceRef.ResourceId))
        {
            resourceRef.RequesterPackId = selfPackId;
        }
    }
}

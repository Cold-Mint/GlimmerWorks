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
    /// <para>Inline light emission for this item. When omitted, the item inherits its material light.</para>
    /// <para>该物品的内联光照。省略时继承其材质光照。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("light")]
    public LightEmissionDefinition Light { get; set; } = new();

    /// <summary>
    /// <para>Optional reference to a reusable light asset in an assets pack.</para>
    /// <para>可选：引用资产包中的可复用 light 资产。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("light_ref")]
    public ResourceRef LightRef { get; set; } = new();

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
    /// <para>
    /// Whether this item is consumed when successfully used. When true, the game removes one
    /// item from the stack automatically after the item's action succeeds.
    /// </para>
    /// <para>
    /// 该物品成功使用后是否消耗。为 true 时，物品操作成功后游戏会自动从堆叠中移除一个。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("consumable")]
    public bool Consumable { get; set; }

    /// <summary>
    /// <para>
    /// Hunger consumed each time this item is successfully used. Zero disables the cost.
    /// The cost is charged once per handled use, after the item's own action succeeds.
    /// </para>
    /// <para>
    /// 每次成功使用该物品时消耗的饥饿度。为零时不消耗。物品自身操作成功后按次扣除。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("useing_hunger_cost")]
    public float UsingHungerCost { get; set; } = 0.0F;

    /// <summary>
    /// <para>
    /// Magic consumed each time this item is successfully used. Zero disables the cost.
    /// The cost is charged once per handled use, after the item's own action succeeds.
    /// </para>
    /// <para>
    /// 每次成功使用该物品时消耗的法术值。为零时不消耗。物品自身操作成功后按次扣除。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("useing_magic_cost")]
    public float UsingMagicCost { get; set; } = 0.0F;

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

        if (!string.IsNullOrEmpty(LightRef.ResourceType) || !string.IsNullOrEmpty(LightRef.ResourceId))
        {
            LightRef.RequesterPackId = selfPackId;
            if (string.IsNullOrEmpty(LightRef.ResourceType))
            {
                LightRef.ResourceType = ResourceType.Light;
            }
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

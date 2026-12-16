using System.Reflection;
using GlimmerWorks.Engine.Attributes;
using GlimmerWorks.Engine.Items;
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
    /// <para>Item action that triggers this ability.</para>
    /// <para>触发该能力的物品操作。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("action")]
    public ItemActions Action { get; set; } = ItemActions.Main | ItemActions.Secondary;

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
    /// <para>
    /// Whether holding this item makes the signal/circuit overlay layer visible.
    /// The layer is hidden by default.
    /// </para>
    /// <para>
    /// 持有该物品时是否显示信号/电路覆盖层。该图层默认隐藏。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("show_signal_layer")]
    public bool ShowSignalLayer { get; set; }

    /// <summary>
    /// <para>
    /// Whether holding this item makes the power/electric circuit overlay layer visible.
    /// The layer is hidden by default.
    /// </para>
    /// <para>
    /// 持有该物品时是否显示电力/电路覆盖层。该图层默认隐藏。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("show_circuit_layer")]
    public bool ShowCircuitLayer { get; set; }

    /// <summary>
    /// <para>Optional localized item or module description shown in tooltips.</para>
    /// <para>可选的本地化物品或模块描述，在提示框中显示。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("description")]
    public ResourceRef Description { get; set; } = new();

    /// <summary>
    /// <para>Cooldown between uses. Zero disables cooldown.</para>
    /// <para>两次使用之间的冷却时间。为零表示没有冷却。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("cooldown_ticks")]
    public int CooldownTicks { get; set; }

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
    /// <para>Minimum hunger required to use this item. The item cannot be used when the user's hunger is lower.</para>
    /// <para>使用该物品所需的最小饥饿值。饥饿值低于该值时无法使用。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("min_hunger")]
    public float MinHunger { get; set; }

    /// <summary>
    /// <para>The amount by which hunger changes when this item is used. Positive values restore hunger, while negative values reduce hunger.</para>
    /// <para>使用此物品造成的饥饿值变化量。正数恢复饥饿值，负数扣除饥饿值。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("using_hunger_delta")]
    public float UsingHungerDelta { get; set; }

    /// <summary>
    /// <para>Minimum magic required to use this item. The item cannot be used when the user's magic is lower.</para>
    /// <para>使用该物品所需的最小法术值。法术值低于该值时无法使用。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("min_magic")]
    public float MinMagic { get; set; }

    /// <summary>
    /// <para>The amount by which spell points change when this item is used. Positive values increase them, negative values decrease them.</para>
    /// <para>使用此物品造成的法术值变化量。正数增加，负数扣除。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("using_magic_delta")]
    public float UsingMagicDelta { get; set; }

    /// <summary>
    /// <para>Maximum durability. Zero disables durability.</para>
    /// <para>最大耐久度。为零表示不启用耐久度。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("max_durability")]
    public float MaxDurability { get; set; }

    /// <summary>
    /// <para>Durability lost per successful use.</para>
    /// <para>每次成功使用损失的耐久度。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("durability_per_use")]
    public float DurabilityPerUse { get; set; } = 1.0F;

    /// <summary>
    /// <para>Durability lost per tick while the item is in the player's hotbar.</para>
    /// <para>物品在玩家快捷栏中时每 Tick 损失的耐久度。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("durability_decay_per_tick")]
    public float DurabilityDecayPerTick { get; set; }

    /// <summary>
    /// <para>
    /// Item produced or left behind when durability reaches zero. Empty means the item
    /// is simply removed.
    /// </para>
    /// <para>
    /// 耐久度归零时产出或留下的物品。为空表示直接移除该物品。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("durability_exhausted_target")]
    public ResourceRef DurabilityExhaustedTarget { get; set; } = new();

    /// <summary>
    /// <para>
    /// Whether durability exhaustion affects the whole stack instead of one item.
    /// When true, the entire stack is converted to the exhausted target or removed.
    /// </para>
    /// <para>
    /// 耐久度耗尽时是否影响整组物品。为 true 时整组物品都会转化为耗尽目标或被移除。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("durability_exhausted_whole_stack")]
    public bool DurabilityExhaustedWholeStack { get; set; }

    /// <summary>
    /// <para>
    /// Item produced after this consumable is used, for example an empty bowl left after
    /// eating. Empty means no result item.
    /// </para>
    /// <para>
    /// 该消耗品使用后产出的物品，例如吃完后留下的空碗。为空表示不产出物品。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("consume_result")]
    public ResourceRef ConsumeResult { get; set; } = new();

    /// <summary>
    /// <para>Number of result items produced after consumption.</para>
    /// <para>消耗后产出的结果物品数量。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("consume_result_count")]
    public int ConsumeResultCount { get; set; } = 1;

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

        return Tags.Any(itemTag =>
            string.Equals(itemTag.Trim(), expected, StringComparison.OrdinalIgnoreCase));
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

        SetRequesterPackId(ConsumeResult, selfPackId);
        SetRequesterPackId(DurabilityExhaustedTarget, selfPackId);
        SetRequesterPackId(Description, selfPackId);
    }

    protected static void SetRequesterPackId(ResourceRef resourceRef, string selfPackId)
    {
        if (!string.IsNullOrEmpty(resourceRef.ResourceType) || !string.IsNullOrEmpty(resourceRef.ResourceId))
        {
            resourceRef.RequesterPackId = selfPackId;
        }
    }
}
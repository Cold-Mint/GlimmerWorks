using GlimmerWorks.Engine.Attributes;
using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Engine.Mods.Resources;

/// <summary>
/// <para>The three kinds of item defined by a data pack.</para>
/// <para>数据包定义的三种物品类型。</para>
/// </summary>
public enum ItemKind
{
    /// <summary>
    /// <para>A placeable tile item.</para>
    /// <para>可放置的瓦片物品。</para>
    /// </summary>
    Tile,

    /// <summary>
    /// <para>An item that provides an ability, such as a pickaxe or hammer.</para>
    /// <para>提供能力的物品，例如镐子或锤子。</para>
    /// </summary>
    Ability,

    /// <summary>
    /// <para>An item that can contain ability items.</para>
    /// <para>可以容纳能力物品的可组合物品。</para>
    /// </summary>
    Composable
}

/// <summary>
/// <para>ItemResource</para>
/// <para>物品资源。</para>
/// </summary>
[UsedImplicitly]
[DataPackResource("item")]
public class ItemResource : Resource
{
    /// <summary>
    /// <para>Item kind: tile, ability or composable.</para>
    /// <para>物品类型：tile、ability 或 composable。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("item_type")]
    public string ItemType { get; set; } = "tile";

    /// <summary>
    /// <para>Materials used to draw the item.</para>
    /// <para>用于绘制物品的材质列表。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("material_list")]
    public List<ResourceRef> MaterialList { get; set; } = [];

    /// <summary>
    /// <para>Tags used by recipes and other matching rules. An item can have multiple tags.</para>
    /// <para>供配方和其他匹配规则使用的标签。一个物品可以拥有多个标签。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("tags")]
    public List<string> Tags { get; set; } = [];

    /// <summary>
    /// <para>Tile placed by a tile item.</para>
    /// <para>瓦片物品放置的瓦片。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("tile")]
    public ResourceRef Tile { get; set; } = new();

    /// <summary>
    /// <para>Ability provided by an ability item.</para>
    /// <para>能力物品提供的能力。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("ability")]
    public ItemAbilityDefinition? Ability { get; set; }

    /// <summary>
    /// <para>Maximum number of ability items a composable item can contain.</para>
    /// <para>可组合物品最多可以容纳的能力物品数量。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("max_ability_slots")]
    public int MaxAbilitySlots { get; set; }

    /// <summary>
    /// <para>Parse the item kind. Unknown values fall back to tile.</para>
    /// <para>解析物品类型。未知值回退到 tile。</para>
    /// </summary>
    public ItemKind GetItemKind()
    {
        return ItemType?.Trim().ToLowerInvariant() switch
        {
            "ability" or "2" => ItemKind.Ability,
            "composable" or "3" => ItemKind.Composable,
            _ => ItemKind.Tile
        };
    }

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
            if (string.Equals(itemTag?.Trim(), expected, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    public override void BeforeRegister(string selfPackId)
    {
        base.BeforeRegister(selfPackId);
        SetRequesterPackId(Tile, selfPackId);
        foreach (var material in MaterialList)
        {
            SetRequesterPackId(material, selfPackId);
        }

        if (Ability != null)
        {
            SetRequesterPackId(Ability.ShootSound, selfPackId);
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

/// <summary>
/// <para>ItemAbilityDefinition</para>
/// <para>能力物品的能力配置。</para>
/// </summary>
[UsedImplicitly]
public class ItemAbilityDefinition
{
    /// <summary>
    /// <para>Ability type: mining or ranged.</para>
    /// <para>能力类型：mining 或 ranged。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("type")]
    public string Type { get; set; } = "none";

    /// <summary>
    /// <para>Layers this tool can mine, using the TileLayerType bit values.</para>
    /// <para>该工具可以挖掘的图层，使用 TileLayerType 的位值。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("mineable_layers")]
    public int MineableLayers { get; set; }

    /// <summary>
    /// <para>Maximum mining distance in tiles.</para>
    /// <para>最大挖掘距离（瓦片）。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("mining_range")]
    public float MiningRange { get; set; } = 5.0F;

    /// <summary>
    /// <para>Mining efficiency multiplier. Reserved for future timed mining.</para>
    /// <para>挖掘效率倍率。为后续限时挖掘保留。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("mining_efficiency")]
    public float MiningEfficiency { get; set; } = 1.0F;

    /// <summary>
    /// <para>Cooldown between mining actions, in milliseconds.</para>
    /// <para>两次挖掘之间的冷却时间（毫秒）。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("cooldown_ms")]
    public int CooldownMs { get; set; } = 180;

    /// <summary>
    /// <para>Damage dealt by a ranged projectile.</para>
    /// <para>远程弹丸造成的伤害。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("damage")]
    public float Damage { get; set; } = 10.0F;

    /// <summary>
    /// <para>Projectile speed in pixels per second.</para>
    /// <para>弹丸速度，单位为像素/秒。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("projectile_speed")]
    public float ProjectileSpeed { get; set; } = 800.0F;

    /// <summary>
    /// <para>Maximum projectile travel distance in tiles.</para>
    /// <para>弹丸最大飞行距离，单位为瓦片。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("range")]
    public float Range { get; set; } = 12.0F;

    /// <summary>
    /// <para>Projectile sprite size in pixels.</para>
    /// <para>弹丸精灵尺寸，单位为像素。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("projectile_size")]
    public float ProjectileSize { get; set; } = 4.0F;

    /// <summary>
    /// <para>Projectile color in hexadecimal form.</para>
    /// <para>弹丸颜色，十六进制格式。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("projectile_color")]
    public string ProjectileColor { get; set; } = "#FFE066";

    /// <summary>
    /// <para>Sound played when this ranged ability fires.</para>
    /// <para>该远程能力开火时播放的音效。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("shoot_sound")]
    public ResourceRef ShootSound { get; set; } = new();

    /// <summary>
    /// <para>Whether this ability item can be used without being inserted into a composable item.</para>
    /// <para>该能力物品是否可以脱离可组合物品单独使用。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("can_use_alone")]
    public bool CanUseAlone { get; set; } = true;
}

using GlimmerWorks.Engine.Attributes;
using GlimmerWorks.Engine.World;
using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Engine.Mods.Resources;

/// <summary>
/// <para>TileResource</para>
/// <para>瓦片资源。描述一种方块/墙体/装饰的静态属性；具体格子上的动态状态由瓦片状态保存。</para>
/// </summary>
/// <remarks>
/// <para>A tile resource is shared by every cell that uses it. Never store per-cell data here.</para>
/// <para>瓦片资源是共享的。任何与具体格子相关的内容都必须放在瓦片状态中。</para>
/// </remarks>
[DataPackResource("tile")]
public class TileResource : Resource
{
    /// <summary>
    /// <para>MaterialList</para>
    /// <para>瓦片的材质列表</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("material_list")]
    public List<ResourceRef> MaterialList { get; set; } = [];

    /// <summary>
    /// <para>Loot table rolled when this tile is mined.</para>
    /// <para>挖掘该瓦片时使用的战利品表。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("loot_table")]
    public ResourceRef LootTable { get; set; } = new();

    /// <summary>
    /// <para>Mining health. Tools deal efficiency-based damage until this reaches zero.</para>
    /// <para>挖掘血量。工具按效率造成伤害，降到零时方块被破坏。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("hardness")]
    public float Hardness { get; set; } = 100.0F;

    /// <summary>
    /// <para>Width</para>
    /// <para>瓦片的宽度</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("width")]
    public int Width { get; set; } = 1;

    /// <summary>
    /// <para>Height</para>
    /// <para>瓦片的高度</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("height")]
    public int Height { get; set; } = 1;
    
    /// <summary>
    /// <para>TileLayerType</para>
    /// <para>瓦片图层</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("tile_layer_type")]
    public TileLayerType TileLayerType { get; set; } = TileLayerType.BackGroud;

    /// <summary>
    /// <para>The crafting station provided by this tile. Empty for normal tiles.</para>
    /// <para>该瓦片提供的加工站。普通瓦片为空。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("station")]
    public ResourceRef Station { get; set; } = new();

    /// <summary>
    /// <para>
    /// Per-side collision mask: bit 1 top, bit 2 bottom, bit 3 left, bit 4 right.
    /// A negative value means "infer from the layer": Ground defaults to all sides, other layers to none.
    /// </para>
    /// <para>
    /// 逐面碰撞掩码：第 1 位上、第 2 位下、第 3 位左、第 4 位右。
    /// 负值表示按图层推断：Ground 默认四面阻挡，其他图层默认不阻挡。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("collision_mask")]
    public int CollisionMask { get; set; } = -1;

    /// <summary>
    /// <para>The resolved collision mask of this tile.</para>
    /// <para>该瓦片最终生效的碰撞掩码。</para>
    /// </summary>
    public TileCollisionMask EffectiveCollisionMask
    {
        get
        {
            if (CollisionMask < 0)
            {
                return TileLayerType == TileLayerType.Ground
                    ? TileCollisionMask.All
                    : TileCollisionMask.None;
            }

            return (TileCollisionMask)CollisionMask & TileCollisionMask.All;
        }
    }

    /// <inheritdoc />
    public override void BeforeRegister(string selfPackId)
    {
        base.BeforeRegister(selfPackId);
        foreach (var material in MaterialList)
        {
            if (string.IsNullOrEmpty(material.RequesterPackId))
            {
                material.RequesterPackId = selfPackId;
            }
        }

        if (!string.IsNullOrEmpty(LootTable.ResourceType) || !string.IsNullOrEmpty(LootTable.ResourceId))
        {
            LootTable.RequesterPackId = selfPackId;
        }

        if (!string.IsNullOrEmpty(Station.ResourceType) || !string.IsNullOrEmpty(Station.ResourceId))
        {
            Station.RequesterPackId = selfPackId;
        }
    }
}
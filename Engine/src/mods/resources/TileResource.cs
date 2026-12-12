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
    /// <para>Material layers used to draw this tile, in draw order.</para>
    /// <para>用于绘制瓦片的材质图层，按绘制顺序排列。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("material_layers")]
    public List<MaterialLayer> MaterialLayerList { get; set; } = [];

    /// <summary>
    /// <para>Loot table rolled when this tile is mined.</para>
    /// <para>挖掘该瓦片时使用的战利品表。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("loot_table")]
    public ResourceRef LootTable { get; set; } = new();

    /// <summary>
    /// <para>Sound played when this tile is destroyed.</para>
    /// <para>该瓦片被破坏时播放的音效。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("break_sound")]
    public ResourceRef BreakSound { get; set; } = new();

    /// <summary>
    /// <para>Sound played when this tile is hit but not destroyed.</para>
    /// <para>该瓦片受击但尚未被破坏时播放的音效。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("hit_sound")]
    public ResourceRef HitSound { get; set; } = new();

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
    /// <para>TileLayerTypes</para>
    /// <para>瓦片图层</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("tile_layer_type")]
    public TileLayerTypes TileLayerTypes { get; set; } = TileLayerTypes.BackGroud;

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
    /// <para>
    /// Collision box offset from the tile origin, in tiles.
    /// Defaults to { x = 0, y = 0 }.
    /// </para>
    /// <para>
    /// 碰撞盒相对瓦片原点的偏移，单位为瓦片。默认 { x = 0, y = 0 }。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("collision_offset")]
    public Vector2DResource CollisionOffset { get; set; } = new();

    /// <summary>
    /// <para>
    /// Collision box size, in tiles.
    /// Defaults to the tile resource's width and height.
    /// </para>
    /// <para>
    /// 碰撞盒尺寸，单位为瓦片。默认使用瓦片资源的 width 和 height。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("collision_size")]
    public Vector2DResource CollisionSize { get; set; } = new();
    

    /// <summary>
    /// <para>Collision width in tiles. Non-positive values fall back to the tile width.</para>
    /// <para>碰撞盒宽度，单位为瓦片。非正值回退到瓦片宽度。</para>
    /// </summary>
    public float CollisionWidth => CollisionSize.X > 0.0F
        ? CollisionSize.X
        : System.Math.Max(1, Width);

    /// <summary>
    /// <para>Collision height in tiles. Non-positive values fall back to the tile height.</para>
    /// <para>碰撞盒高度，单位为瓦片。非正值回退到瓦片高度。</para>
    /// </summary>
    public float CollisionHeight => CollisionSize.Y > 0.0F
        ? CollisionSize.Y
        : System.Math.Max(1, Height);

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
                return TileLayerTypes == TileLayerTypes.Ground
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
        foreach (var layer in MaterialLayerList.Where(layer =>
                     string.IsNullOrEmpty(layer.Material.RequesterPackId)))
        {
            layer.Material.RequesterPackId = selfPackId;
        }

        if (!string.IsNullOrEmpty(LootTable.ResourceType) || !string.IsNullOrEmpty(LootTable.ResourceId))
        {
            LootTable.RequesterPackId = selfPackId;
        }

        if (!string.IsNullOrEmpty(BreakSound.ResourceType) || !string.IsNullOrEmpty(BreakSound.ResourceId))
        {
            BreakSound.RequesterPackId = selfPackId;
        }

        if (!string.IsNullOrEmpty(HitSound.ResourceType) || !string.IsNullOrEmpty(HitSound.ResourceId))
        {
            HitSound.RequesterPackId = selfPackId;
        }

        if (!string.IsNullOrEmpty(Station.ResourceType) || !string.IsNullOrEmpty(Station.ResourceId))
        {
            Station.RequesterPackId = selfPackId;
        }
    }
}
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
    /// <para>
    /// Inline light emission for this tile. When omitted or <c>range = -1</c>, the tile
    /// inherits the strongest light emitted by its material layers.
    /// </para>
    /// <para>
    /// 该瓦片的内联光照。省略或 <c>range = -1</c> 时，瓦片继承其材质层中最强的光照。
    /// </para>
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
    /// <para>
    /// Light opacity of this tile cell: <c>0</c> is fully transparent, <c>15</c> is fully
    /// opaque. <c>-1</c> infers a value from the tile layer, collision mask and station.
    /// </para>
    /// <para>
    /// 该瓦片格子的挡光值：<c>0</c> 完全透光，<c>15</c> 完全挡光。<c>-1</c> 根据图层、
    /// 碰撞掩码和加工站自动推断。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("light_opacity")]
    public int LightOpacity { get; set; } = -1;

    /// <summary>
    /// <para>Loot table rolled when this tile is mined.</para>
    /// <para>挖掘该瓦片时使用的战利品表。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("loot_table")]
    public ResourceRef LootTable { get; set; } = new();

    /// <summary>
    /// <para>
    /// Optional loot table rolled once when a newly generated container tile is first opened.
    /// Empty means the station starts empty (for example a player-crafted chest).
    /// </para>
    /// <para>
    /// 可选：新生成的容器瓦片第一次打开时抽取一次的宝箱战利品表。为空表示容器初始为空
    /// （例如玩家自己制作的箱子）。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("container_loot")]
    public ResourceRef ContainerLoot { get; set; } = new();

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
    /// <para>Can this tile be destroyed?</para>
    /// <para>这个瓦片是否可以被破坏</para>
    /// </summary>
    public bool CanBreak => Hardness > 0;

    /// <summary>
    /// <para>
    /// Total hunger consumed by the player when this tile is fully mined. The cost is spread
    /// across hits in proportion to the mining progress each hit makes. Zero disables the cost.
    /// </para>
    /// <para>
    /// 玩家完整挖掉该瓦片总共消耗的饥饿度。消耗会按每次敲击造成的挖掘进度比例分摊。
    /// 为零时不消耗饥饿度。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("mining_hunger_cost")]
    public float MiningHungerCost { get; set; }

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
    /// <para>Optional circuit device attached to this tile.</para>
    /// <para>可选：挂载在该瓦片上的电路设备。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("circuit_device")]
    public ResourceRef CircuitDevice { get; set; } = new();

    /// <summary>
    /// <para>
    /// Connection group used by rule-tile appearance variants. Adjacent tiles with the
    /// same non-empty group count as connected.
    /// </para>
    /// <para>
    /// 规则瓦片外观变体使用的连接组。相邻且具有相同非空连接组的瓦片视为连通。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("connection_group")]
    public string ConnectionGroup { get; set; } = string.Empty;

    /// <summary>
    /// <para>
    /// Sides of this tile that may connect to the connection group. Bits use
    /// TileConnectionMask: Left=1, Right=2, Top=4, Bottom=8. Defaults to all sides.
    /// </para>
    /// <para>
    /// 该瓦片允许连接连接组的边。位值使用 TileConnectionMask：左=1，右=2，上=4，下=8。
    /// 默认四面都可连接。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("connection_mask")]
    public int ConnectionMask { get; set; } = (int)TileConnectionMask.All;

    /// <summary>
    /// <para>Appearance variants selected from the neighbour connection mask.</para>
    /// <para>根据邻居连接掩码选择的外观变体。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("state_variants")]
    public List<TileStateVariant> StateVariants { get; set; } = [];

    /// <summary>
    /// <para>Whether the O key may rotate this tile. Defaults to true.</para>
    /// <para>是否允许按 O 旋转该瓦片。默认允许。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("rotatable")]
    public bool Rotatable { get; set; } = true;

    /// <summary>
    /// <para>
    /// Allowed orientations as a bit mask: 1 = 0°, 2 = 90°, 4 = 180°, 8 = 270°.
    /// The default 15 allows every orientation.
    /// </para>
    /// <para>
    /// 允许的方向位掩码：1 = 0°，2 = 90°，4 = 180°，8 = 270°。默认 15 表示全部允许。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("rotation_mask")]
    public int RotationMask { get; set; } = (int)TileRotationMasks.All;

    /// <summary>
    /// <para>The effective rotation mask after applying <see cref="Rotatable"/>.</para>
    /// <para>应用 <see cref="Rotatable"/> 后最终生效的旋转掩码。</para>
    /// </summary>
    public TileRotationMasks EffectiveRotationMask
    {
        get
        {
            if (!Rotatable)
            {
                return TileRotationMasks.Deg0;
            }

            var mask = (TileRotationMasks)RotationMask & TileRotationMasks.All;
            return mask == TileRotationMasks.None ? TileRotationMasks.Deg0 : mask;
        }
    }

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

        foreach (var variant in StateVariants)
        {
            foreach (var layer in variant.MaterialLayerList.Where(layer =>
                         string.IsNullOrEmpty(layer.Material.RequesterPackId)))
            {
                layer.Material.RequesterPackId = selfPackId;
            }
        }

        if (!string.IsNullOrEmpty(LootTable.ResourceType) || !string.IsNullOrEmpty(LootTable.ResourceId))
        {
            LootTable.RequesterPackId = selfPackId;
        }

        if (!string.IsNullOrEmpty(ContainerLoot.ResourceType) ||
            !string.IsNullOrEmpty(ContainerLoot.ResourceId))
        {
            ContainerLoot.RequesterPackId = selfPackId;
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

        if (!string.IsNullOrEmpty(CircuitDevice.ResourceType) ||
            !string.IsNullOrEmpty(CircuitDevice.ResourceId))
        {
            CircuitDevice.RequesterPackId = selfPackId;
            if (string.IsNullOrEmpty(CircuitDevice.ResourceType))
            {
                CircuitDevice.ResourceType = "circuit_device";
            }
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
}
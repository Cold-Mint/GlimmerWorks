using GlimmerWorks.Engine.Attributes;
using GlimmerWorks.Engine.World;
using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Engine.Mods.Resources;

/// <summary>
/// <para>StructureResource</para>
/// <para>结构资源。结构由条件列表与结构生成器组成。</para>
/// </summary>
/// <remarks>
/// <para>Supported generator types: static, tree, open_pit_mine.</para>
/// <para>支持的结构生成器类型：static（静态结构）、tree（树结构）、open_pit_mine（露天矿洞）。</para>
/// </remarks>
[UsedImplicitly]
[DataPackResource("structure")]
public class StructureResource : Resource
{
    /// <summary>
    /// <para>Generator type.</para>
    /// <para>结构生成器类型。</para>
    /// </summary>
    [UsedImplicitly] [TomlPropertyName("type")]
    public string StructureType { get; set; } = "none";

    /// <summary>
    /// <para>Placement priority. Higher values are evaluated first.</para>
    /// <para>放置优先级。数值越大越先放置。</para>
    /// </summary>
    [UsedImplicitly] [TomlPropertyName("priority")]
    public int Priority { get; set; }

    /// <summary>
    /// <para>Placement conditions. An empty list means the structure is never placed.</para>
    /// <para>放置条件列表。为空表示永远不会放置。</para>
    /// </summary>
    [UsedImplicitly] [TomlPropertyName("conditions")]
    public List<ResourceRef> Conditions { get; set; } = [];

    /// <summary>
    /// <para>Static structure tiles. Positions are local offsets from the structure origin.</para>
    /// <para>静态结构的瓦片列表。位置是相对结构原点的局部偏移。</para>
    /// </summary>
    [UsedImplicitly] [TomlPropertyName("tiles")]
    public List<StaticStructureTileResource> Tiles { get; set; } = [];

    /// <summary>
    /// <para>Generic data references used by the tree generator.</para>
    /// </summary>
    [UsedImplicitly] [TomlPropertyName("data")]
    public List<ResourceRef> Data { get; set; } = [];

    /// <summary>
    /// <para>Index of the trunk resource in <see cref="Data"/>.</para>
    /// </summary>
    [UsedImplicitly] [TomlPropertyName("trunk_data_index")]
    public int TrunkDataIndex { get; set; }

    /// <summary>
    /// <para>Index of the leaves resource in <see cref="Data"/>.</para>
    /// </summary>
    [UsedImplicitly] [TomlPropertyName("leaves_data_index")]
    public int LeavesDataIndex { get; set; }

    /// <summary>
    /// <para>Resolve the trunk reference from direct data or the indexed data list.</para>
    /// </summary>
    public ResourceRef GetTrunkTile() =>
        !string.IsNullOrEmpty(TrunkTile.ResourceId)
            ? TrunkTile
            : TrunkDataIndex >= 0 && TrunkDataIndex < Data.Count ? Data[TrunkDataIndex] : TrunkTile;

    /// <summary>
    /// <para>Resolve the leaves reference from direct data or the indexed data list.</para>
    /// </summary>
    public ResourceRef GetLeavesTile() =>
        !string.IsNullOrEmpty(LeavesTile.ResourceId)
            ? LeavesTile
            : LeavesDataIndex >= 0 && LeavesDataIndex < Data.Count ? Data[LeavesDataIndex] : LeavesTile;

    /// <summary>
    /// <para>Resolve the fruit leaves reference.</para>
    /// <para>获取果树叶瓦片引用。</para>
    /// </summary>
    public ResourceRef GetFruitLeavesTile() => FruitLeavesTile;

    /// <summary>
    /// <para>Tree trunk tile.</para>
    /// <para>树干瓦片。</para>
    /// </summary>
    [UsedImplicitly] [TomlPropertyName("trunk_tile")]
    public ResourceRef TrunkTile { get; set; } = new();

    /// <summary>
    /// <para>Tree leaves tile.</para>
    /// <para>树叶瓦片。</para>
    /// </summary>
    [UsedImplicitly] [TomlPropertyName("leaves_tile")]
    public ResourceRef LeavesTile { get; set; } = new();

    /// <summary>
    /// <para>Optional tile used for leaves that carry fruit. Empty disables fruit leaves.</para>
    /// <para>可选：带有果实的树叶瓦片。为空时不生成果树叶。</para>
    /// </summary>
    [UsedImplicitly] [TomlPropertyName("fruit_leaves_tile")]
    public ResourceRef FruitLeavesTile { get; set; } = new();

    /// <summary>
    /// <para>
    /// Probability in the range [0, 1] that an individual generated leaf becomes a fruit leaf.
    /// </para>
    /// <para>
    /// 单块生成的树叶转换为果树叶的概率，范围 [0, 1]。
    /// </para>
    /// </summary>
    [UsedImplicitly] [TomlPropertyName("fruit_leaves_chance")]
    public float FruitLeavesChance { get; set; }

    /// <summary>
    /// <para>Minimum trunk height.</para>
    /// <para>树干最小高度。</para>
    /// </summary>
    [UsedImplicitly] [TomlPropertyName("min_trunk_height")]
    public int MinTrunkHeight { get; set; } = 5;

    /// <summary>
    /// <para>Maximum trunk height.</para>
    /// <para>树干最大高度。</para>
    /// </summary>
    [UsedImplicitly] [TomlPropertyName("max_trunk_height")]
    public int MaxTrunkHeight { get; set; } = 9;

    /// <summary>
    /// <para>Trunk width in cells.</para>
    /// <para>树干宽度（格）。</para>
    /// </summary>
    [UsedImplicitly] [TomlPropertyName("trunk_width")]
    public int TrunkWidth { get; set; } = 1;

    /// <summary>
    /// <para>Whether leaves are generated.</para>
    /// <para>是否生成树叶。</para>
    /// </summary>
    [UsedImplicitly] [TomlPropertyName("has_leaves")]
    public bool HasLeaves { get; set; }

    /// <summary>
    /// <para>Leaf cluster radius.</para>
    /// <para>叶簇半径。</para>
    /// </summary>
    [UsedImplicitly] [TomlPropertyName("leaf_radius")]
    public int LeafRadius { get; set; } = 2;

    /// <summary>
    /// <para>Number of leaf clusters.</para>
    /// <para>叶簇数量。</para>
    /// </summary>
    [UsedImplicitly] [TomlPropertyName("leaf_clusters")]
    public int LeafClusters { get; set; } = 1;

    /// <summary>
    /// <para>Vertical spacing between leaf clusters.</para>
    /// <para>叶簇之间的垂直间距。</para>
    /// </summary>
    [UsedImplicitly] [TomlPropertyName("leaf_vertical_spacing")]
    public int LeafVerticalSpacing { get; set; }

    /// <summary>
    /// <para>Trunk target layer: 1 background, 4 background decoration, 8 ground.</para>
    /// <para>树干目标图层：1 背景、4 背景装饰、8 地面。</para>
    /// </summary>
    [UsedImplicitly] [TomlPropertyName("trunk_layer")]
    public TileLayerTypes TrunkLayer { get; set; }

    /// <summary>
    /// <para>Leaves target layer: 1 background, 4 background decoration, 8 ground.</para>
    /// <para>树叶目标图层：1 背景、4 背景装饰、8 地面。</para>
    /// </summary>
    [UsedImplicitly] [TomlPropertyName("leaves_layer")]
    public TileLayerTypes LeavesLayer { get; set; }

    /// <summary>
    /// <para>Horizontal radius of an open-pit mine, in tiles.</para>
    /// <para>露天矿洞的水平半径（瓦片）。</para>
    /// </summary>
    [UsedImplicitly] [TomlPropertyName("pit_radius")]
    public int PitRadius { get; set; } = 5;

    /// <summary>
    /// <para>Vertical depth of an open-pit mine, in tiles.</para>
    /// <para>露天矿洞的垂直深度（瓦片）。</para>
    /// </summary>
    [UsedImplicitly] [TomlPropertyName("pit_depth")]
    public int PitDepth { get; set; } = 7;

    /// <summary>
    /// <para>Depth at which exposed ore walls begin.</para>
    /// <para>开始出现裸露矿石壁的深度。</para>
    /// </summary>
    [UsedImplicitly] [TomlPropertyName("pit_ore_start_depth")]
    public int PitOreStartDepth { get; set; } = 2;

    /// <summary>
    /// <para>Tile used for exposed ore on the pit floor and walls.</para>
    /// <para>矿洞底部与矿壁使用的裸露矿石瓦片。</para>
    /// </summary>
    [UsedImplicitly] [TomlPropertyName("pit_ore_tile")]
    public ResourceRef PitOreTile { get; set; } = new();

    public override void BeforeRegister(string selfPackId)
    {
        base.BeforeRegister(selfPackId);
        foreach (var condition in Conditions)
        {
            condition.RequesterPackId = selfPackId;
        }

        foreach (var tile in Tiles)
        {
            tile.Tile.RequesterPackId = selfPackId;
        }

        foreach (var data in Data)
        {
            data.RequesterPackId = selfPackId;
        }

        SetRequesterPackId(TrunkTile, selfPackId);
        SetRequesterPackId(LeavesTile, selfPackId);
        SetRequesterPackId(FruitLeavesTile, selfPackId);
        SetRequesterPackId(PitOreTile, selfPackId);
    }

    private static void SetRequesterPackId(ResourceRef resourceRef, string selfPackId)
    {
        if (string.IsNullOrEmpty(resourceRef.ResourceType) && string.IsNullOrEmpty(resourceRef.ResourceId))
        {
            return;
        }

        resourceRef.RequesterPackId = selfPackId;
    }
}

/// <summary>
/// <para>StaticStructureTileResource</para>
/// <para>静态结构中的一个瓦片。</para>
/// </summary>
[UsedImplicitly]
public class StaticStructureTileResource
{
    [UsedImplicitly] [TomlPropertyName("tile")]
    public ResourceRef Tile { get; set; } = new();

    [UsedImplicitly] [TomlPropertyName("x")]
    public int X { get; set; }

    [UsedImplicitly] [TomlPropertyName("y")]
    public int Y { get; set; }

    /// <summary>
    /// <para>Target layer: 1 background, 4 background decoration, 8 ground.</para>
    /// <para>目标图层：1 背景、4 背景装饰、8 地面。</para>
    /// </summary>
    [UsedImplicitly] [TomlPropertyName("layer")]
    public TileLayerTypes Layer { get; set; }
}

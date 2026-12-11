using GlimmerWorks.Engine.Attributes;
using GlimmerWorks.Engine.World;
using GlimmerWorks.Engine.World.Terrain;
using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Engine.Mods.Resources;

/// <summary>
/// <para>Biome decorator data.</para>
/// <para>生物群系装饰器数据。</para>
/// </summary>
[UsedImplicitly]
[DataPackResource("biome_decorator")]
public class BiomeDecoratorResource : Resource
{
    /// <summary>
    /// <para>Decorator implementation type: fill, random, noise_threshold, terrain_offset or ore_vein.</para>
    /// <para>装饰器实现类型：fill、random、noise_threshold、terrain_offset 或 ore_vein。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("type")]
    public string DecoratorType { get; set; } = "fill";

    /// <summary>
    /// <para>Target tile layer.</para>
    /// <para>目标瓦片图层。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("layer")]
    public TileLayerTypes Layer { get; set; } = TileLayerTypes.Ground;

    /// <summary>
    /// <para>Tile used by the fill decorator.</para>
    /// <para>填充装饰器使用的瓦片。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("tile")]
    public ResourceRef Tile { get; set; } = new();

    /// <summary>
    /// <para>Tile list used by the random decorator.</para>
    /// <para>随机装饰器使用的瓦片列表。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("tiles")]
    public List<ResourceRef> Tiles { get; set; } = [];

    /// <summary>
    /// <para>Optional seed offset for the random decorator.</para>
    /// <para>随机装饰器的可选种子偏移。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("seed_offset")]
    public int SeedOffset { get; set; }

    /// <summary>
    /// <para>Noise field sampled by the noise_threshold decorator. Empty uses a deterministic default noise.</para>
    /// <para>noise_threshold 装饰器采样的噪声场。为空时使用确定性的默认噪声。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("noise")]
    public ResourceRef Noise { get; set; } = new();

    /// <summary>
    /// <para>Normalized noise threshold in [0,1]. The tile is placed when the sample reaches it.</para>
    /// <para>归一化噪声阈值，范围 [0,1]。采样值达到该阈值时放置瓦片。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("threshold")]
    public float Threshold { get; set; } = 0.5F;

    /// <summary>
    /// <para>When true, the tile is placed when the sample is below the threshold instead of above it.</para>
    /// <para>为 true 时，采样值低于阈值才放置瓦片，而不是高于阈值。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("invert")]
    public bool Invert { get; set; }

    /// <summary>
    /// <para>Horizontal offset used by the terrain_offset decorator, in tiles.</para>
    /// <para>terrain_offset 装饰器使用的水平偏移，单位为瓦片。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("offset_x")]
    public int OffsetX { get; set; }

    /// <summary>
    /// <para>Vertical offset used by the terrain_offset decorator, in tiles.</para>
    /// <para>terrain_offset 装饰器使用的垂直偏移，单位为瓦片。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("offset_y")]
    public int OffsetY { get; set; }

    /// <summary>
    /// <para>
    /// Terrain type checked by the terrain_offset decorator: air, solid, structure or bedrock.
    /// </para>
    /// <para>
    /// terrain_offset 装饰器检查的地形类型：air、solid、structure 或 bedrock。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("terrain")]
    public string Terrain { get; set; } = "air";

    /// <summary>
    /// <para>Minimum normalized depth below the surface for the ore_vein decorator.</para>
    /// <para>ore_vein 装饰器允许生成的最小归一化地表下深度。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("min_depth")]
    public float MinDepth { get; set; }

    /// <summary>
    /// <para>Maximum normalized depth below the surface for the ore_vein decorator.</para>
    /// <para>ore_vein 装饰器允许生成的最大归一化地表下深度。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("max_depth")]
    public float MaxDepth { get; set; } = 1.0F;

    /// <summary>
    /// <para>Reverse the depth-based vein size curve. Use this for more ore near the surface.</para>
    /// <para>反转基于深度的矿脉尺寸曲线。开启后越靠近地表矿脉越大。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("invert_depth")]
    public bool InvertDepth { get; set; }

    /// <summary>
    /// <para>Whether vein radius grows from the shallow end to the deep end of the depth range.</para>
    /// <para>矿脉半径是否从深度范围的上端到下端逐渐增大。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("size_grows_with_depth")]
    public bool SizeGrowsWithDepth { get; set; }

    /// <summary>
    /// <para>Base vein radius used by the ore_vein decorator, in tiles.</para>
    /// <para>ore_vein 装饰器使用的基础矿脉半径，单位为瓦片。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("vein_radius")]
    public float VeinRadius { get; set; } = 2.0F;

    /// <summary>
    /// <para>Additional radius applied at the deep end when size_grows_with_depth is enabled.</para>
    /// <para>开启 size_grows_with_depth 时，在深度范围下端额外增加的半径。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("depth_radius_bonus")]
    public float DepthRadiusBonus { get; set; }

    /// <summary>
    /// <para>How many vein centers are attempted per chunk.</para>
    /// <para>每个区块尝试生成的矿脉中心数量。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("veins_per_chunk")]
    public int VeinsPerChunk { get; set; } = 1;

    /// <summary>
    /// <para>Parse the configured terrain condition.</para>
    /// <para>解析配置的地形条件。</para>
    /// </summary>
    public bool TryGetTerrainType(out TerrainType terrainType)
    {
        switch (Terrain?.Trim().ToLowerInvariant())
        {
            case "air":
                terrainType = TerrainType.Air;
                return true;
            case "solid":
                terrainType = TerrainType.Solid;
                return true;
            case "structure":
                terrainType = TerrainType.Structure;
                return true;
            case "bedrock":
            case "bed_rock":
                terrainType = TerrainType.BedRock;
                return true;
            default:
                terrainType = default;
                return false;
        }
    }

    public override void BeforeRegister(string selfPackId)
    {
        base.BeforeRegister(selfPackId);
        SetRequesterPackId(Tile, selfPackId);
        SetRequesterPackId(Noise, selfPackId);
        foreach (var tile in Tiles)
        {
            SetRequesterPackId(tile, selfPackId);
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

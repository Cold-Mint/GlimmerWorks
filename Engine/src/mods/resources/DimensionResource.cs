using GlimmerWorks.Engine.Attributes;
using GlimmerWorks.Engine.World;
using GlimmerWorks.Engine.World.Terrain;
using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Engine.Mods.Resources;

/// <summary>
/// <para>DimensionResource</para>
/// <para>维度资源。描述一套独立的地形边界、噪声配置、群系集合、时间流速和区块存储。</para>
/// </summary>
[UsedImplicitly]
[DataPackResource("dimension")]
public class DimensionResource : Resource
{
    /// <summary>
    /// <para>AllowAsStarting</para>
    /// <para>是否可以作为新世界的起始维度</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("allow_as_starting")]
    public bool AllowAsStarting { get; set; }

    /// <summary>
    /// <para>The percentage of the lowest point of the mountain range</para>
    /// <para>山脉最低点的百分比</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("min_peak_ratio")]
    public float MinPeakRatio { get; set; }
    
    /// <summary>
    /// <para>The percentage of the highest point of the mountain range</para>
    /// <para>山脉最高点的百分比</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("max_peak_ratio")]
    public float MaxPeakRatio { get; set; }

    /// <summary>
    /// <para>Continental height noise. Sampled once per column to produce the surface height.</para>
    /// <para>大陆高度噪声。每列采样一次，用于生成地表高度。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("elevation_noise")]
    public ResourceRef ElevationNoise { get; set; } = new();

    /// <summary>
    /// <para>Humidity noise</para>
    /// <para>湿度噪声</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("humidity_noise")]
    public ResourceRef HumidityNoise { get; set; } = new();

    /// <summary>
    /// <para>Temperature noise</para>
    /// <para>温度噪声</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("temperature_noise")]
    public ResourceRef TemperatureNoise { get; set; } = new();

    /// <summary>
    /// <para>Weirdness noise</para>
    /// <para>怪异度噪声</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("weirdness_noise")]
    public ResourceRef WeirdnessNoise { get; set; } = new();

    /// <summary>
    /// <para>Erosion noise</para>
    /// <para>侵蚀度噪声</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("erosion_noise")]
    public ResourceRef ErosionNoise { get; set; } = new();

    /// <summary>
    /// <para>Biomes available in this dimension.</para>
    /// <para>该维度可用的群系列表。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("biomes")]
    public List<ResourceRef> Biomes { get; set; } = [];

    /// <summary>
    /// <para>Structures available in this dimension.</para>
    /// <para>该维度可用的结构列表。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("structures")]
    public List<ResourceRef> Structures { get; set; } = [];

    /// <summary>
    /// <para>Large winding cave systems carved into this dimension.</para>
    /// <para>该维度中雕刻的大型蜿蜒矿洞。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("caves")]
    public List<ResourceRef> Caves { get; set; } = [];

    /// <summary>
    /// <para>Background music played in this dimension.</para>
    /// <para>该维度播放的背景音乐。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("music")]
    public ResourceRef Music { get; set; } = new();

    /// <summary>
    /// <para>Day/night and sky light configuration for this dimension.</para>
    /// <para>该维度的昼夜与天空光配置。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("lighting")]
    public DimensionLightingResource Lighting { get; set; } = new();

    private const string TileResourceType = "tile";

    /// <summary>
    /// <para>Dimension-level default tiles. The dimension data may override any entry.</para>
    /// <para>维度级默认瓦片。维度数据可以覆盖任意一项。</para>
    /// </summary>
    private static readonly TileOverRide[] DefaultTileOverrides =
    [
        CreateDefaultTile("air_wall", TileLayerTypes.BackGroud, TerrainType.Air),
        CreateDefaultTile("air_decoration", TileLayerTypes.BackgroundDecoration, TerrainType.Air),
        CreateDefaultTile("air", TileLayerTypes.Ground, TerrainType.Air),

        CreateDefaultTile("void_wall", TileLayerTypes.BackGroud, TerrainType.BedRock),
        CreateDefaultTile("void_decoration", TileLayerTypes.BackgroundDecoration, TerrainType.BedRock),
        CreateDefaultTile("bedrock", TileLayerTypes.Ground, TerrainType.BedRock)
    ];

    /// <summary>
    /// <para>Tile overrides declared by the dimension. They take precedence over the defaults.</para>
    /// <para>维度声明的瓦片覆盖项，优先于默认值。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("tile_over_ride")]
    public List<TileOverRide> TileOverRide { get; set; } = [];

    /// <summary>
    /// <para>Get the tile reference for a terrain type and layer. Missing entries fall back to the void tiles.</para>
    /// <para>根据地形类型和图层获取瓦片引用。找不到时回退到虚空瓦片。</para>
    /// </summary>
    /// <param name="terrainType"></param>
    /// <param name="tileLayerType"></param>
    /// <returns></returns>
    public ResourceRef GetTileRef(TerrainType terrainType, TileLayerTypes tileLayerType)
    {
        // Overlay layers have no terrain tile. Empty cells simply contain no device.
        // 覆盖层没有地形瓦片。空格子就是不包含任何设备。
        if (tileLayerType is TileLayerTypes.Signal or TileLayerTypes.Circuit)
        {
            return new ResourceRef();
        }

        var overRide = TileOverRide.FirstOrDefault(
                           candidate => candidate.TerrainType == terrainType &&
                                        candidate.TileLayerTypes == tileLayerType)
                       ?? DefaultTileOverrides.FirstOrDefault(
                           candidate => candidate.TerrainType == terrainType &&
                                        candidate.TileLayerTypes == tileLayerType);

        return overRide != null
            ? overRide.ResourceRef.Clone()
            : GetVoidTileRef(tileLayerType);
    }

    /// <summary>
    /// <para>Get the void tile reference for a layer.</para>
    /// <para>获取指定图层的虚空瓦片引用。</para>
    /// </summary>
    /// <param name="tileLayerType"></param>
    /// <returns></returns>
    public ResourceRef GetVoidTileRef(TileLayerTypes tileLayerType)
    {
        if (tileLayerType is TileLayerTypes.Signal or TileLayerTypes.Circuit)
        {
            return new ResourceRef();
        }

        return ResourceRef.Create(TileResourceType, ResourceRef.CoreDataPackId, GetVoidTileId(tileLayerType));
    }

    private static TileOverRide CreateDefaultTile(string resourceId, TileLayerTypes tileLayerType,
        TerrainType terrainType)
    {
        return new TileOverRide
        {
            ResourceRef = ResourceRef.Create(TileResourceType, ResourceRef.CoreDataPackId, resourceId),
            TileLayerTypes = tileLayerType,
            TerrainType = terrainType
        };
    }

    private static string GetVoidTileId(TileLayerTypes tileLayerType)
    {
        return tileLayerType switch
        {
            TileLayerTypes.BackGroud => "void_wall",
            TileLayerTypes.BackgroundDecoration => "void_decoration",
            _ => "void"
        };
    }

    public override void BeforeRegister(string selfPackId)
    {
        base.BeforeRegister(selfPackId);
        ElevationNoise.RequesterPackId = selfPackId;
        HumidityNoise.RequesterPackId = selfPackId;
        TemperatureNoise.RequesterPackId = selfPackId;
        WeirdnessNoise.RequesterPackId = selfPackId;
        ErosionNoise.RequesterPackId = selfPackId;
        foreach (var biome in Biomes)
        {
            biome.RequesterPackId = selfPackId;
        }

        foreach (var structure in Structures)
        {
            structure.RequesterPackId = selfPackId;
        }

        foreach (var cave in Caves)
        {
            cave.RequesterPackId = selfPackId;
        }

        if (!string.IsNullOrEmpty(Music.ResourceType) || !string.IsNullOrEmpty(Music.ResourceId))
        {
            Music.RequesterPackId = selfPackId;
        }

        foreach (var tileOverRide in TileOverRide)
        {
            // Keep explicit requester IDs (the built-in defaults use @core), but fill in
            // references declared by a data pack.
            // 保留显式的请求包 ID（内置默认值使用 @core），但为数据包声明的引用补全。
            if (string.IsNullOrEmpty(tileOverRide.ResourceRef.RequesterPackId))
            {
                tileOverRide.ResourceRef.RequesterPackId = selfPackId;
            }
        }
    }
}
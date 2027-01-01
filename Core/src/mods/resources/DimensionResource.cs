using GlimmerWorks.Core.World.Terrains;
using GlimmerWorks.Shared.Attributes;
using GlimmerWorks.Shared.Resources;
using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Core.Mods.Resources;

/// <summary>
/// <para>DimensionResource</para>
/// <para>维度资源</para>
/// </summary>
[UsedImplicitly]
[DataPackResource("dimension")]
public class DimensionResource : Resource
{
    private readonly Dictionary<TerrainRuleKey, ResourceRef> _cachedOverrideTerrainToTile = [];

    /// <summary>
    /// <para>AllowAsStarting</para>
    /// <para>是否可以作为新世界的起始维度</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("allow_as_starting")]
    public bool AllowAsStarting { get; set; }

    /// <summary>
    /// <para>OverrideTerrainToTile</para>
    /// <para>覆盖地形到瓦片的规则</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("override_terrain_to_tile")]
    public List<TerrainToTileData> OverrideTerrainToTile { get; set; } = [];

    /// <summary>
    /// <para>minLandHeight</para>
    /// <para>最低陆地高度</para>
    /// </summary>
    /// <remarks>
    ///<para>A floating-point value between 0 and 1</para>
    ///<para>0-1之间的浮点值</para>
    /// </remarks>
    [UsedImplicitly]
    [TomlPropertyName("max_land_height_normalized")]
    public float MaxLandHeightNormalized { get; set; }

    /// <summary>
    /// <para>surfaceNoiseRef</para>
    /// <para>地表噪声引用</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("surface_noise_ref")]
    public ResourceRef? SurfaceNoiseRef { get; set; }


    /// <summary>
    /// <para>temperatureNoiseRef</para>
    /// <para>温度噪声引用</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("temperature_noise_ref")]
    public ResourceRef? TemperatureNoiseRef { get; set; }


    /// <summary>
    /// <para>WeirdnessNoiseRef</para>
    /// <para>奇异度噪声引用</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("weirdness_noise_ref")]
    public ResourceRef? WeirdnessNoiseRef { get; set; }


    /// <summary>
    /// <para>humidityNoiseRef</para>
    /// <para>湿度噪声引用</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("humidity_noise_ref")]
    public ResourceRef? HumidityNoiseRef { get; set; }

    /// <summary>
    /// <para>LandNoiseYSampling</para>
    /// <para>陆地噪声Y采样</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("surface_noise_y_sampling")]
    public int SurfaceNoiseYSampling { get; set; }

    /// <summary>
    /// <para>The minimum height of the dimension (starting height)</para>
    /// <para>维度的最低高度（起始高度）</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("min_y")]
    public int MinY { get; set; }

    /// <summary>
    /// <para>minLandHeight</para>
    /// <para>最低陆地高度</para>
    /// </summary>
    /// <remarks>
    ///<para>A floating-point value between 0 and 1</para>
    ///<para>0-1之间的浮点值</para>
    /// </remarks>
    [UsedImplicitly]
    [TomlPropertyName("min_land_height_normalized")]
    public float MinLandHeightNormalized { set; get; } = 0.3F;

    /// <summary>
    /// <para>OceanHeight</para>
    /// <para>海洋高度</para>
    /// </summary>
    /// <remarks>
    ///<para>A floating-point value between 0 and 1</para>
    ///<para>0-1之间的浮点值</para>
    /// </remarks>
    [UsedImplicitly]
    [TomlPropertyName("ocean_height_normalized")]
    public float OceanHeightNormalized { get; set; }

    /// <summary>
    /// <para>BiomeList</para>
    /// <para>生物群系列表</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("biome_list")]
    public List<ResourceRef> BiomeList { get; set; } = [];

    /// <summary>
    /// <para>Get Override Terrain To Tile</para>
    /// <para>获取覆盖的地形转瓦片引用</para>
    /// </summary>
    /// <param name="terrainRuleKey"></param>
    /// <returns></returns>
    public ResourceRef? GetOverrideTerrainToTile(TerrainRuleKey terrainRuleKey)
    {
        _cachedOverrideTerrainToTile.TryGetValue(terrainRuleKey, out var result);
        return result;
    }

    public override void AfterCreate(string packId)
    {
        base.AfterCreate(packId);
        _cachedOverrideTerrainToTile.Clear();
        foreach (var terrainToTile in OverrideTerrainToTile)
        {
            var tileResourceRef = terrainToTile.TileResourceRef;
            if (tileResourceRef == null)
            {
                continue;
            }

            tileResourceRef.RequesterPackId = packId;
            _cachedOverrideTerrainToTile[new TerrainRuleKey
            {
                TileLayerType = terrainToTile.TileLayerType,
                TerrainType = terrainToTile.TerrainType
            }] = tileResourceRef;
        }

        SurfaceNoiseRef?.RequesterPackId = packId;
        TemperatureNoiseRef?.RequesterPackId = packId;
        WeirdnessNoiseRef?.RequesterPackId = packId;
        HumidityNoiseRef?.RequesterPackId = packId;
        foreach (var biomeResourceRef in BiomeList)
        {
            biomeResourceRef.RequesterPackId = packId;
        }
    }
}
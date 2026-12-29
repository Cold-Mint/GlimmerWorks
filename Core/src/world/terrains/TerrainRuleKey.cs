using GlimmerWorks.Core.World.Ecs;

namespace GlimmerWorks.Core.World.Terrains;

/// <summary>
/// <para>Terrain Rules Key</para>
/// <para>地形规则Key</para>
/// </summary>
/// <param name="TileLayerType"></param>
/// <param name="TerrainType"></param>
public record struct TerrainRuleKey(
    TileLayerType TileLayerType = TileLayerType.BackGround,
    TerrainType TerrainType = TerrainType.Void);
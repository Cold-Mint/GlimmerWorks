using GlimmerWorks.Engine.Mods.Resources;

namespace GlimmerWorks.Engine.World.Terrain;

public struct TerrainTile()
{
    public TerrainType TerrainType { get; set; } = TerrainType.Air;
    public BiomeResource? BiomeResource { get; set; } = null;
}
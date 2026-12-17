using GlimmerWorks.Core.Mods.Resources;

namespace GlimmerWorks.Core.World.Terrain;

public struct TerrainTile()
{
    public TerrainType TerrainType { get; set; } = TerrainType.Air;
    public BiomeResource? BiomeResource { get; set; } = null;
}
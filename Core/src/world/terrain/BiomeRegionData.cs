using GlimmerWorks.Core.Math;
using GlimmerWorks.Core.Mods.Resources;
using GlimmerWorks.Core.Mods.Resources.World;

namespace GlimmerWorks.Core.World.Terrain;

public sealed class BiomeRegionData(BiomeResource biome)
{
    public BiomeResource Biome { get; } = biome;

    public List<ChunkRelativeVector> Cells { get; } = [];
}
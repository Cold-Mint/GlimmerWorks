using GlimmerWorks.Core.Math;
using GlimmerWorks.Core.Mods.Resources;

namespace GlimmerWorks.Core.World;

public sealed class BiomeRegionData(BiomeResource biome)
{
    public BiomeResource Biome { get; } = biome;

    public List<ChunkRelativeVector> Cells { get; } = [];
}
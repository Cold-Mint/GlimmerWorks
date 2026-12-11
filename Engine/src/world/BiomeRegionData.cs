using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.Mods.Resources;

namespace GlimmerWorks.Engine.World;

public sealed class BiomeRegionData(BiomeResource biome)
{
    public BiomeResource Biome { get; } = biome;

    public List<ChunkRelativeVector> Cells { get; } = [];
}
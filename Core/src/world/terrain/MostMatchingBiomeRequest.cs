using GlimmerWorks.Core.Math;
using GlimmerWorks.Core.Mods.Resources;
using GlimmerWorks.Core.World.Noise;
using GlimmerWorks.Core.World.Runtime;
using GlimmerWorks.Core.Mods.Resources.World;

namespace GlimmerWorks.Core.World.Terrain;

public class MostMatchingBiomeRequest
{
    public WorldSettings? Settings { get; init; }
    public int SurfaceHeight { get; set; }
    public BiomeResource[] BiomeResources { get; init; } = [];
    public TileVector? TileVector { get; set; }
    public NoiseSampler? ErosionNoiseSampler { get; init; }
    public NoiseSampler? ElevationNoiseSampler { get; init; }
    public NoiseSampler? HumidityNoiseSampler { get; init; }
    public NoiseSampler? TemperatureNoiseSampler { get; init; }
    public NoiseSampler? WeirdnessNoiseSampler { get; init; }
}
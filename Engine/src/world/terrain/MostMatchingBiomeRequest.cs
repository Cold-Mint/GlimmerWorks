using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Engine.World.Noise;

namespace GlimmerWorks.Engine.World.Terrain;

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
using GlimmerWorks.Core.Log;
using GlimmerWorks.Core.Math;
using GlimmerWorks.Core.Mods.Resources;
using GlimmerWorks.Core.World.Noise;
using GlimmerWorks.Core.World.Structures;
using GlimmerWorks.Core.World.Runtime;
using GlimmerWorks.Core.Mods.Resources.World;

namespace GlimmerWorks.Core.World.Terrain;

public class TerrainGenerator
{
    private readonly StructurePlacer _structurePlacer;

    public TerrainGenerator(StructurePlacer? structurePlacer = null)
    {
        _structurePlacer = structurePlacer ?? new StructurePlacer();
    }

    /// <summary>
    /// <para>Generate one terrain set from the dimension's elevation noise.</para>
    /// <para>根据维度的高度噪声生成一个地形集合。</para>
    /// </summary>
    /// <param name="appContext">Application context. 应用上下文。</param>
    /// <param name="dimensionResource">Dimension definition. 维度定义。</param>
    /// <param name="terrainVertexVector">Bottom-left vertex of the terrain set, in tiles. 地形集合左下角（瓦片坐标）。</param>
    /// <param name="worldSettings">World Settings.世界设置</param>
    public TerrainSet? Generator(
        AppContext appContext,
        DimensionResource dimensionResource,
        TerrainVertexVector terrainVertexVector,
        WorldSettings worldSettings)
    {
        var elevationNoise = appContext.DataRepository.Get<NoiseResource>(dimensionResource.ElevationNoise);
        var erosionNoise = appContext.DataRepository.Get<NoiseResource>(dimensionResource.ErosionNoise);
        var humidityNoise = appContext.DataRepository.Get<NoiseResource>(dimensionResource.HumidityNoise);
        var temperatureNoise = appContext.DataRepository.Get<NoiseResource>(dimensionResource.TemperatureNoise);
        var weirdnessNoise = appContext.DataRepository.Get<NoiseResource>(dimensionResource.WeirdnessNoise);
        if (elevationNoise == null || erosionNoise == null || humidityNoise == null || temperatureNoise == null ||
            weirdnessNoise == null)
        {
            LogCat.Error("The dimension lacks a definition of noise.");
            return null;
        }

        var biomeResources = new List<BiomeResource>();
        foreach (var dimensionResourceBiome in dimensionResource.Biomes)
        {
            var biomeResource = appContext.DataRepository.Get<BiomeResource>(dimensionResourceBiome);
            if (biomeResource == null)
            {
                continue;
            }

            biomeResources.Add(biomeResource);
        }

        var matchingBiomeRequest = new MostMatchingBiomeRequest
        {
            Settings = worldSettings,
            BiomeResources = [.. biomeResources],
            ErosionNoiseSampler = NoiseSampler.Create(erosionNoise, worldSettings.Seed),
            ElevationNoiseSampler = NoiseSampler.Create(elevationNoise, worldSettings.Seed),
            HumidityNoiseSampler = NoiseSampler.Create(humidityNoise, worldSettings.Seed),
            TemperatureNoiseSampler = NoiseSampler.Create(temperatureNoise, worldSettings.Seed),
            WeirdnessNoiseSampler = NoiseSampler.Create(weirdnessNoise, worldSettings.Seed)
        };
        var terrainSet = new TerrainSet();
        for (var localX = 0; localX < EngineConstant.TerrainSetEdgeTiles; localX++)
        {
            var elevationRatio =
                matchingBiomeRequest.ElevationNoiseSampler.SampleNormalized(terrainVertexVector.X + localX, 0);
            matchingBiomeRequest.SurfaceHeight = (int)(worldSettings.Height * dimensionResource.MinPeakRatio +
                                                       worldSettings.Height *
                                                       (dimensionResource.MaxPeakRatio -
                                                        dimensionResource.MinPeakRatio) * elevationRatio);
            for (var localY = 0; localY < EngineConstant.TerrainSetEdgeTiles; localY++)
            {
                matchingBiomeRequest.TileVector =
                    new TileVector(terrainVertexVector.X + localX, terrainVertexVector.Y + localY);
                var terrainType = TerrainType.Air;
                if (matchingBiomeRequest.TileVector?.Y == 0)
                {
                    terrainType = TerrainType.BedRock;
                }
                else if (matchingBiomeRequest.TileVector?.Y <= matchingBiomeRequest.SurfaceHeight)
                {
                    terrainType = TerrainType.Solid;
                }

                BiomeResource? biomeResource = null;
                if (matchingBiomeRequest.TileVector?.Y <= matchingBiomeRequest.SurfaceHeight)
                {
                    biomeResource = FindMostMatchingBiome(matchingBiomeRequest);
                }

                terrainSet.SetTerrainTile(
                    new TerrainRelativeVector((uint)localX, (uint)localY),
                    new TerrainTile { TerrainType = terrainType, BiomeResource = biomeResource });
            }
        }

        _structurePlacer.PlaceStructures(appContext, dimensionResource, terrainSet, terrainVertexVector,
            worldSettings);
        return terrainSet;
    }

    private static BiomeResource? FindMostMatchingBiome(MostMatchingBiomeRequest request)
    {
        if (request.BiomeResources.Length == 0 ||
            request.TileVector is not { } tile ||
            request.Settings is not { } settings ||
            request.HumidityNoiseSampler is not { } humiditySampler ||
            request.TemperatureNoiseSampler is not { } temperatureSampler ||
            request.WeirdnessNoiseSampler is not { } weirdnessSampler ||
            request.ErosionNoiseSampler is not { } erosionSampler ||
            settings.Height <= 0)
        {
            return null;
        }

        var humidity = humiditySampler.SampleNormalized(tile.X, tile.Y);
        var temperature = temperatureSampler.SampleNormalized(tile.X, tile.Y);
        var weirdness = weirdnessSampler.SampleNormalized(tile.X, tile.Y);
        var erosion = erosionSampler.SampleNormalized(tile.X, tile.Y);

        var surfaceNormalized = request.SurfaceHeight / (float)settings.Height;
        var elevation = tile.Y / (float)settings.Height;

        var surfaceProximity = System.Math.Clamp(
            0.5F + (elevation - surfaceNormalized) * 0.5F,
            0F, 1F);

        BiomeResource? best = null;
        var bestScore = float.PositiveInfinity;

        foreach (var biome in request.BiomeResources)
        {
            var score =
                Squared(biome.Humidity - humidity) * biome.StrictnessHumidity +
                Squared(biome.Temperature - temperature) * biome.StrictnessTemperature +
                Squared(biome.Weirdness - weirdness) * biome.StrictnessWeirdness +
                Squared(biome.Erosion - erosion) * biome.StrictnessErosion +
                Squared(biome.Elevation - elevation) * biome.StrictnessElevation +
                Squared(biome.SurfaceProximity - surfaceProximity) *
                biome.StrictnessSurfaceProximity;

            if (score < bestScore)
            {
                bestScore = score;
                best = biome;
            }
        }

        return best;
    }

    private static float Squared(float value)
    {
        return value * value;
    }
}
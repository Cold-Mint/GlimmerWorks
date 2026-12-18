using GlimmerWorks.Core.Log;
using GlimmerWorks.Core.Mods.Resources;
using GlimmerWorks.Core.Mods.Resources.World;
using GlimmerWorks.Core.World.Noise;

namespace GlimmerWorks.Core.World.Decorators;

/// <summary>
/// <para>Creates a biome decorator implementation from its data resource.</para>
/// <para>根据数据资源创建生物群系装饰器实现。</para>
/// </summary>
public static class BiomeDecoratorFactory
{
    public static IBiomeDecorator? Create(BiomeDecoratorResource resource, DataRepository? dataRepository = null,
        long worldSeed = 0)
    {
        return resource.DecoratorType.ToLowerInvariant() switch
        {
            "fill" => new FillBiomeDecorator(resource),
            "random" => new RandomBiomeDecorator(resource),
            "noise_threshold" => CreateNoiseThreshold(resource, dataRepository, worldSeed),
            "terrain_offset" => new TerrainOffsetBiomeDecorator(resource),
            "ore_vein" => new OreVeinBiomeDecorator(resource),
            _ => LogUnknownType(resource)
        };
    }

    private static IBiomeDecorator CreateNoiseThreshold(BiomeDecoratorResource resource,
        DataRepository? dataRepository, long worldSeed)
    {
        NoiseResource? noiseResource = null;
        if (dataRepository != null)
        {
            noiseResource = dataRepository.Get<NoiseResource>(resource.Noise);
        }

        // Fall back to a deterministic default noise when no noise resource is configured.
        // 未配置噪声资源时回退到确定性的默认噪声。
        noiseResource ??= new NoiseResource
        {
            SeedOffset = unchecked((int)DeterministicRandom.HashString($"{resource.PackId}:{resource.ResourceId}"))
        };

        return new NoiseThresholdBiomeDecorator(resource, NoiseSampler.Create(noiseResource, worldSeed));
    }

    private static IBiomeDecorator? LogUnknownType(BiomeDecoratorResource resource)
    {
        LogCat.Warn($"Unknown biome decorator type: {resource.DecoratorType} ({resource.PackId}:{resource.ResourceId}).");
        return null;
    }
}

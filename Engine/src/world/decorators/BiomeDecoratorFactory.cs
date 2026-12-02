using GlimmerWorks.Engine.Log;
using GlimmerWorks.Engine.Mods.Resources;

namespace GlimmerWorks.Engine.World.Decorators;

/// <summary>
/// <para>Creates a biome decorator implementation from its data resource.</para>
/// <para>根据数据资源创建生物群系装饰器实现。</para>
/// </summary>
public static class BiomeDecoratorFactory
{
    public static IBiomeDecorator? Create(BiomeDecoratorResource resource)
    {
        return resource.DecoratorType.ToLowerInvariant() switch
        {
            "fill" => new FillBiomeDecorator(resource),
            "random" => new RandomBiomeDecorator(resource),
            _ => LogUnknownType(resource)
        };
    }

    private static IBiomeDecorator? LogUnknownType(BiomeDecoratorResource resource)
    {
        LogCat.Warn($"Unknown biome decorator type: {resource.DecoratorType} ({resource.PackId}:{resource.ResourceId}).");
        return null;
    }
}

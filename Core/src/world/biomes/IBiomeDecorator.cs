using GlimmerWorks.Core.Mods.Resources.BiomeDecorators;
using GlimmerWorks.Core.World.Chunks;

namespace GlimmerWorks.Core.World.Biomes;

/// <summary>
/// <para>Non-generic biome decorator interface</para>
/// <para>非泛型生物群系装饰器接口</para>
/// </summary>
public interface IBiomeDecorator
{
    /// <summary>
    /// <para>Decorate the given biome block cells with the biome decorator resource</para>
    /// <para>使用生物群系装饰器资源装饰指定的生物群系格子</para>
    /// </summary>
    /// <param name="resource">
    /// <para>The biome decorator resource</para>
    /// <para>生物群系装饰器资源</para>
    /// </param>
    /// <param name="biomeBlockCells">
    /// <para>The biome block cells to decorate</para>
    /// <para>需要装饰的生物群系格子</para>
    /// </param>
    void Decorator(BaseBiomeDecoratorResource resource, IReadOnlyList<BiomeBlockCell> biomeBlockCells);
}

/// <summary>
/// <para>Biome decorator interface for a specific resource type</para>
/// <para>指定资源类型的生物群系装饰器接口</para>
/// </summary>
/// <typeparam name="T">
/// <para>The biome decorator resource type</para>
/// <para>生物群系装饰器资源类型</para>
/// </typeparam>
public interface IBiomeDecorator<T> : IBiomeDecorator
    where T : BaseBiomeDecoratorResource
{
    /// <summary>
    /// <para>Decorate the given biome block cells with the biome decorator resource</para>
    /// <para>使用生物群系装饰器资源装饰指定的生物群系格子</para>
    /// </summary>
    /// <param name="biomeDecoratorResource">
    /// <para>The biome decorator resource</para>
    /// <para>生物群系装饰器资源</para>
    /// </param>
    /// <param name="biomeBlockCells">
    /// <para>The biome block cells to decorate</para>
    /// <para>需要装饰的生物群系格子</para>
    /// </param>
    void Decorator(T biomeDecoratorResource, IReadOnlyList<BiomeBlockCell> biomeBlockCells);

    /// <summary>
    /// <para>Decorate the given biome block cells when the resource matches <typeparamref name="T"/></para>
    /// <para>当资源匹配 <typeparamref name="T"/> 时，装饰指定的生物群系格子</para>
    /// </summary>
    /// <param name="resource">
    /// <para>The biome decorator resource</para>
    /// <para>生物群系装饰器资源</para>
    /// </param>
    /// <param name="biomeBlockCells">
    /// <para>The biome block cells to decorate</para>
    /// <para>需要装饰的生物群系格子</para>
    /// </param>
    void IBiomeDecorator.Decorator(BaseBiomeDecoratorResource resource, IReadOnlyList<BiomeBlockCell> biomeBlockCells)
    {
        if (resource is T typedResource)
        {
            Decorator(typedResource, biomeBlockCells);
        }
    }
}
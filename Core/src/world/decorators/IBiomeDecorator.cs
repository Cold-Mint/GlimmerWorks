using GlimmerWorks.Core.World.Tile;
namespace GlimmerWorks.Core.World.Decorators;

/// <summary>
/// <para>Decorates the Solid cells belonging to one biome inside a single chunk.</para>
/// <para>装饰单个区块内属于某个生物群系的 Solid 格子。</para>
/// </summary>
public interface IBiomeDecorator
{
    /// <summary>
    /// <para>Decorate the given biome region for one tile layer.</para>
    /// <para>处理指定图层的生物群系区域。</para>
    /// </summary>
    /// <param name="context"></param>
    /// <param name="region"></param>
    /// <param name="tileLayerType"></param>
    void Decorate(BiomeDecorationContext context, BiomeDecorationRegion region, TileLayerTypes tileLayerType);
}

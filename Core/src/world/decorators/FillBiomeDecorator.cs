using GlimmerWorks.Core.Log;
using GlimmerWorks.Core.Mods.Resources;
using GlimmerWorks.Core.Mods.Resources.World;
using GlimmerWorks.Core.World.Tile;

namespace GlimmerWorks.Core.World.Decorators;

/// <summary>
/// <para>Fills every cell in the biome region with one tile, overwriting existing tiles.</para>
/// <para>使用同一个瓦片无条件填充生物群系区域，并覆盖已有瓦片。</para>
/// </summary>
public sealed class FillBiomeDecorator(BiomeDecoratorResource resource) : IBiomeDecorator
{
    public void Decorate(BiomeDecorationContext context, BiomeDecorationRegion region, TileLayerTypes tileLayerType)
    {
        if ((tileLayerType & resource.Layer) == 0)
        {
            return;
        }

        foreach (var cell in region.Cells)
        {
            region.SetTile(tileLayerType, (int)cell.X, (int)cell.Y, resource.Tile);
        }
    }
}
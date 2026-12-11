using GlimmerWorks.Engine.Log;
using GlimmerWorks.Engine.Mods.Resources;

namespace GlimmerWorks.Engine.World.Decorators;

/// <summary>
/// <para>
/// Replaces a cell when the terrain at a fixed offset matches a configured terrain type.
/// The lookup can cross chunk borders because terrain is generated for the whole terrain set
/// before chunks are created.
/// </para>
/// <para>
/// 当指定偏移位置的地形类型与配置匹配时，替换当前格子。地形在区块创建前就已经按整个
/// 地形集合生成，因此这里的判断可以跨越区块边界。
/// </para>
/// </summary>
public sealed class TerrainOffsetBiomeDecorator(BiomeDecoratorResource resource) : IBiomeDecorator
{
    public void Decorate(BiomeDecorationContext context, BiomeDecorationRegion region, TileLayerTypes tileLayerType)
    {
        if ((tileLayerType & resource.Layer) == 0)
        {
            return;
        }

        if (!resource.Tile.IsValid)
        {
            LogCat.Warn(
                $"Terrain offset biome decorator {resource.PackId}:{resource.ResourceId} has no tile.");
            return;
        }

        if (!resource.TryGetTerrainType(out var expectedTerrain))
        {
            LogCat.Warn(
                $"Terrain offset biome decorator {resource.PackId}:{resource.ResourceId} has an unknown terrain type: {resource.Terrain}.");
            return;
        }

        foreach (var cell in region.Cells)
        {
            var localX = (int)cell.X;
            var localY = (int)cell.Y;
            var target = context.GetTerrainTileAtOffset(
                localX, localY, resource.OffsetX, resource.OffsetY);
            if (target == null)
            {
                continue;
            }

            var matches = target.Value.TerrainType == expectedTerrain;
            if (resource.Invert)
            {
                matches = !matches;
            }

            if (!matches)
            {
                continue;
            }

            region.SetTile(tileLayerType, localX, localY, resource.Tile);
        }
    }
}

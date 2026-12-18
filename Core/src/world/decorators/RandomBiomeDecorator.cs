using GlimmerWorks.Core.Log;
using GlimmerWorks.Core.Mods.Resources;
using GlimmerWorks.Core.Mods.Resources.World;
using GlimmerWorks.Core.World.Tile;
using GlimmerWorks.Core.World.Runtime;

namespace GlimmerWorks.Core.World.Decorators;

/// <summary>
/// <para>Selects a tile from the resource's tile list for each cell using a deterministic, world-seed-based random.</para>
/// <para>使用基于世界种子的可预测随机函数，为区域内的每个格子从瓦片列表中选择一个瓦片。</para>
/// </summary>
public sealed class RandomBiomeDecorator(BiomeDecoratorResource resource) : IBiomeDecorator
{
    private readonly ulong _decoratorSeed = DeterministicRandom.HashString($"{resource.PackId}:{resource.ResourceId}") ^
                                            (uint)resource.SeedOffset;

    public void Decorate(BiomeDecorationContext context, BiomeDecorationRegion region, TileLayerTypes tileLayerType)
    {
        if ((tileLayerType & resource.Layer) == 0)
        {
            return;
        }

        if (resource.Tiles.Count == 0)
        {
            LogCat.Warn($"Random biome decorator {resource.PackId}:{resource.ResourceId} has no tiles.");
            return;
        }

        var chunk = context.ChunkVertexVector;
        foreach (var cell in region.Cells)
        {
            var index = DeterministicRandom.NextIndex(
                resource.Tiles.Count,
                context.WorldSettings.Seed,
                chunk.X,
                chunk.Y,
                (int)cell.X,
                (int)cell.Y,
                (int)tileLayerType,
                _decoratorSeed);
            region.SetTile(tileLayerType, (int)cell.X, (int)cell.Y, resource.Tiles[index]);
        }
    }
}
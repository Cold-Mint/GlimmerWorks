using GlimmerWorks.Engine.Log;
using GlimmerWorks.Engine.Mods.Resources;

namespace GlimmerWorks.Engine.World.Decorators;

/// <summary>
/// <para>Selects a tile from the resource's tile list for each cell using a deterministic, world-seed-based random.</para>
/// <para>使用基于世界种子的可预测随机函数，为区域内的每个格子从瓦片列表中选择一个瓦片。</para>
/// </summary>
public sealed class RandomBiomeDecorator : IBiomeDecorator
{
    private readonly BiomeDecoratorResource _resource;
    private readonly ulong _decoratorSeed;

    public RandomBiomeDecorator(BiomeDecoratorResource resource)
    {
        _resource = resource;
        _decoratorSeed = DeterministicRandom.HashString($"{resource.PackId}:{resource.ResourceId}") ^
                         (ulong)(uint)resource.SeedOffset;
    }

    public void Decorate(BiomeDecorationContext context, BiomeDecorationRegion region, TileLayerType tileLayerType)
    {
        if ((tileLayerType & _resource.Layer) == 0)
        {
            return;
        }

        if (_resource.Tiles.Count == 0)
        {
            LogCat.Warn($"Random biome decorator {_resource.PackId}:{_resource.ResourceId} has no tiles.");
            return;
        }

        var chunk = context.ChunkVertexVector;
        foreach (var cell in region.Cells)
        {
            var index = DeterministicRandom.NextIndex(
                _resource.Tiles.Count,
                context.WorldSettings.Seed,
                chunk.X,
                chunk.Y,
                (int)cell.X,
                (int)cell.Y,
                (int)tileLayerType,
                _decoratorSeed);

            region.SetTile(tileLayerType, (int)cell.X, (int)cell.Y, _resource.Tiles[index]);
        }
    }
}

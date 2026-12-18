using GlimmerWorks.Core.Log;
using GlimmerWorks.Core.Mods.Resources;
using GlimmerWorks.Core.Mods.Resources.World;
using GlimmerWorks.Core.World.Noise;
using GlimmerWorks.Core.World.Tile;

namespace GlimmerWorks.Core.World.Decorators;

/// <summary>
/// <para>Places a tile in the cells whose normalized noise sample passes a threshold.</para>
/// <para>在归一化噪声采样值通过阈值的格子里放置瓦片。</para>
/// </summary>
public sealed class NoiseThresholdBiomeDecorator(
    BiomeDecoratorResource resource,
    NoiseSampler sampler) : IBiomeDecorator
{
    public void Decorate(BiomeDecorationContext context, BiomeDecorationRegion region, TileLayerTypes tileLayerType)
    {
        if ((tileLayerType & resource.Layer) == 0)
        {
            return;
        }

        if (string.IsNullOrEmpty(resource.Tile.ResourceId))
        {
            LogCat.Warn(
                $"Noise threshold biome decorator {resource.PackId}:{resource.ResourceId} has no tile.");
            return;
        }

        foreach (var cell in region.Cells)
        {
            // Sample in world coordinates so neighboring chunks share one continuous field.
            // 使用世界坐标采样，使相邻区块共享同一个连续的噪声场。
            var worldX = context.ChunkVertexVector.X + (int)cell.X;
            var worldY = context.ChunkVertexVector.Y + (int)cell.Y;
            var sample = sampler.SampleNormalized(worldX, worldY);
            var matches = resource.Invert
                ? sample < resource.Threshold
                : sample >= resource.Threshold;
            if (!matches)
            {
                continue;
            }

            region.SetTile(tileLayerType, (int)cell.X, (int)cell.Y, resource.Tile);
        }
    }
}

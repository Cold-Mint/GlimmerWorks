using GlimmerWorks.Engine.Log;
using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.Mods.Resources;

namespace GlimmerWorks.Engine.World.Decorators;

/// <summary>
/// <para>
/// Places one ore tile in deterministic vein-shaped clusters. Each decorator handles one
/// ore type. Veins are generated from centers in the surrounding chunks, so veins can cross
/// chunk borders, and their radius can grow or shrink with normalized depth.
/// </para>
/// <para>
/// 以确定性的矿脉簇放置一种矿石。每个装饰器只处理一种矿物。矿脉中心会从周围区块生成，
/// 因此矿脉可以跨越区块边界，并且半径可以随归一化深度增大或减小。
/// </para>
/// </summary>
public sealed class OreVeinBiomeDecorator(BiomeDecoratorResource resource) : IBiomeDecorator
{
    private readonly ulong _decoratorSeed =
        DeterministicRandom.HashString($"{resource.PackId}:{resource.ResourceId}") ^
        (uint)resource.SeedOffset;

    public void Decorate(BiomeDecorationContext context, BiomeDecorationRegion region, TileLayerTypes tileLayerType)
    {
        if ((tileLayerType & resource.Layer) == 0)
        {
            return;
        }

        if (!resource.Tile.IsValid)
        {
            LogCat.Warn($"Ore vein biome decorator {resource.PackId}:{resource.ResourceId} has no tile.");
            return;
        }

        var minDepth = System.Math.Clamp(System.Math.Min(resource.MinDepth, resource.MaxDepth), 0.0F, 1.0F);
        var maxDepth = System.Math.Clamp(System.Math.Max(resource.MinDepth, resource.MaxDepth), 0.0F, 1.0F);
        var baseRadius = System.Math.Max(0.0F, resource.VeinRadius);
        var radiusBonus = System.Math.Max(0.0F, resource.DepthRadiusBonus);
        var maxRadius = baseRadius + (resource.SizeGrowsWithDepth ? radiusBonus : 0.0F);
        if (maxRadius <= 0.0F || resource.VeinsPerChunk <= 0)
        {
            return;
        }

        var chunk = context.ChunkVertexVector;
        var radiusChunks = System.Math.Max(1,
            (int)System.MathF.Ceiling(maxRadius / EngineConstant.ChunkEdgeTiles));
        var veins = BuildVeins(context, chunk, minDepth, maxDepth, baseRadius, radiusBonus,
            radiusChunks, tileLayerType);
        if (veins.Count == 0)
        {
            return;
        }

        foreach (var cell in region.Cells)
        {
            var localX = (int)cell.X;
            var localY = (int)cell.Y;
            var worldX = chunk.X + localX;
            var worldY = chunk.Y + localY;
            var depth = context.GetNormalizedDepth(worldX, worldY);
            if (depth < minDepth || depth > maxDepth)
            {
                continue;
            }

            foreach (var vein in veins)
            {
                var dx = worldX - vein.X;
                var dy = worldY - vein.Y;
                if (dx * dx + dy * dy > vein.RadiusSquared)
                {
                    continue;
                }

                region.SetTile(tileLayerType, localX, localY, resource.Tile);
                break;
            }
        }
    }

    private List<Vein> BuildVeins(BiomeDecorationContext context, ChunkVertexVector currentChunk,
        float minDepth, float maxDepth, float baseRadius, float radiusBonus, int radiusChunks,
        TileLayerTypes tileLayerType)
    {
        var veins = new List<Vein>();
        var chunkEdge = EngineConstant.ChunkEdgeTiles;
        for (var offsetY = -radiusChunks; offsetY <= radiusChunks; offsetY++)
        {
            for (var offsetX = -radiusChunks; offsetX <= radiusChunks; offsetX++)
            {
                var chunkX = currentChunk.X + offsetX * chunkEdge;
                var chunkY = currentChunk.Y + offsetY * chunkEdge;
                for (var veinIndex = 0; veinIndex < resource.VeinsPerChunk; veinIndex++)
                {
                    var localX = DeterministicRandom.NextIndex(chunkEdge,
                        context.WorldSettings.Seed, chunkX, chunkY, veinIndex, 17,
                        (int)tileLayerType, _decoratorSeed);
                    var localY = DeterministicRandom.NextIndex(chunkEdge,
                        context.WorldSettings.Seed, chunkX, chunkY, veinIndex, 43,
                        (int)tileLayerType, _decoratorSeed ^ 0xA24BAED4963EE407UL);
                    var worldX = chunkX + localX;
                    var worldY = chunkY + localY;
                    var depth = context.GetNormalizedDepth(worldX, worldY);
                    if (depth < minDepth || depth > maxDepth)
                    {
                        continue;
                    }

                    var depthFactor = maxDepth > minDepth
                        ? (depth - minDepth) / (maxDepth - minDepth)
                        : 0.5F;
                    if (resource.InvertDepth)
                    {
                        depthFactor = 1.0F - depthFactor;
                    }

                    var radius = resource.SizeGrowsWithDepth
                        ? baseRadius + radiusBonus * depthFactor
                        : baseRadius;
                    if (radius <= 0.0F)
                    {
                        continue;
                    }

                    veins.Add(new Vein(worldX, worldY, radius * radius));
                }
            }
        }

        return veins;
    }

    private readonly record struct Vein(int X, int Y, float RadiusSquared);
}

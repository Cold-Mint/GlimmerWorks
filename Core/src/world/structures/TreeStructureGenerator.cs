using GlimmerWorks.Core.Log;
using GlimmerWorks.Core.Math;
using GlimmerWorks.Core.Mods.Resources;
using GlimmerWorks.Core.World.Decorators;
using GlimmerWorks.Core.World.Tile;
using GlimmerWorks.Core.Mods.Resources.World;

namespace GlimmerWorks.Core.World.Structures;

/// <summary>
/// <para>Builds a trunk-and-leaves structure from the tree parameters in a structure TOML file.</para>
/// <para>根据结构 TOML 文件中的树木参数生成树干与树叶结构。</para>
/// </summary>
public sealed class TreeStructureGenerator : IStructureGenerator
{
    public Structure? Generate(StructureGenerationContext context, TileVector origin, StructureResource definition)
    {
        var trunkTile = definition.GetTrunkTile();
        if (!definition.TrunkLayer.IsSingleLayer() || string.IsNullOrEmpty(trunkTile.ResourceId))
        {
            LogCat.Warn(
                $"Tree structure {definition.PackId}:{definition.ResourceId} has an invalid trunk layer or tile.");
            return null;
        }

        var minHeight = System.Math.Max(1, definition.MinTrunkHeight);
        var maxHeight = System.Math.Max(minHeight, definition.MaxTrunkHeight);
        var height = minHeight + DeterministicRandom.NextIndex(
            maxHeight - minHeight + 1,
            context.WorldSeed,
            origin.X,
            origin.Y,
            0,
            0,
            (int)definition.TrunkLayer,
            DeterministicRandom.HashString($"{definition.PackId}:{definition.ResourceId}"));

        var trunkWidth = System.Math.Clamp(definition.TrunkWidth, 1, EngineConstant.ChunkEdgeTiles);
        var structure = new Structure();
        for (var y = 1; y <= height; y++)
        {
            for (var x = 0; x < trunkWidth; x++)
            {
                structure.SetTile(definition.TrunkLayer, x, y, trunkTile.Clone());
            }
        }

        if (!definition.HasLeaves || definition.LeafClusters <= 0)
        {
            return structure;
        }

        var leavesTile = definition.GetLeavesTile();
        if (!definition.LeavesLayer.IsSingleLayer() || string.IsNullOrEmpty(leavesTile.ResourceId))
        {
            LogCat.Warn(
                $"Tree structure {definition.PackId}:{definition.ResourceId} has an invalid leaves layer or tile.");
            return null;
        }

        var fruitLeavesTile = definition.GetFruitLeavesTile();
        var fruitLeavesChance = System.Math.Clamp(definition.FruitLeavesChance, 0.0F, 1.0F);
        var useFruitLeaves = fruitLeavesChance > 0.0F;
        if (useFruitLeaves && string.IsNullOrEmpty(fruitLeavesTile.ResourceId))
        {
            LogCat.Warn(
                $"Tree structure {definition.PackId}:{definition.ResourceId} has a fruit leaves chance " +
                "but no fruit leaves tile; using normal leaves.");
            useFruitLeaves = false;
        }

        // Fruit leaves are selected from the world seed and the leaf's world position, so their
        // placement is stable for a seed and independent of generation order or chunk noise.
        // 果树叶由世界种子和叶片世界坐标决定，因此同一种子下位置稳定，并与生成顺序或区块噪声无关。
        var fruitLeavesSeed = DeterministicRandom.HashString(
            $"{definition.PackId}:{definition.ResourceId}:fruit_leaves");

        var radius = System.Math.Max(0, definition.LeafRadius);
        var verticalSpacing = System.Math.Max(1, definition.LeafVerticalSpacing);
        for (var cluster = 0; cluster < definition.LeafClusters; cluster++)
        {
            var centerY = height + 1 - cluster * verticalSpacing;
            for (var x = -radius; x <= radius; x++)
            {
                for (var y = -radius; y <= radius; y++)
                {
                    if (y < 0 || x * x + y * y > radius * radius)
                    {
                        continue;
                    }

                    var leafX = x + trunkWidth / 2;
                    var leafY = centerY + y;
                    var leafTile = useFruitLeaves &&
                                   IsFruitLeaf(context, definition, origin, leafX, leafY,
                                       fruitLeavesChance, fruitLeavesSeed)
                        ? fruitLeavesTile
                        : leavesTile;
                    structure.SetTile(definition.LeavesLayer, leafX, leafY, leafTile.Clone());
                }
            }
        }

        return structure;
    }

    /// <summary>
    /// <para>
    /// Deterministically decides whether one leaf at a world position is a fruit leaf.
    /// </para>
    /// <para>
    /// 根据世界种子和叶片世界坐标确定性地判断一块树叶是否为果树叶。
    /// </para>
    /// </summary>
    private static bool IsFruitLeaf(StructureGenerationContext context, StructureResource definition,
        TileVector origin, int localX, int localY, float chance, ulong seed)
    {
        const int chanceResolution = 10000;
        var threshold = (int)System.MathF.Round(chance * chanceResolution);
        if (threshold <= 0)
        {
            return false;
        }

        var roll = DeterministicRandom.NextIndex(
            chanceResolution,
            context.WorldSeed,
            origin.X,
            origin.Y,
            localX,
            localY,
            (int)definition.LeavesLayer,
            seed);
        return roll < threshold;
    }
}

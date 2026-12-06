using GlimmerWorks.Engine.Log;
using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Engine.World.Decorators;

namespace GlimmerWorks.Engine.World.Structures;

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

                    structure.SetTile(
                        definition.LeavesLayer,
                        x + trunkWidth / 2,
                        centerY + y,
                        leavesTile.Clone());
                }
            }
        }

        return structure;
    }
}

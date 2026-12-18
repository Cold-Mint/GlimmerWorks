using GlimmerWorks.Core.Mods.Resources;
using GlimmerWorks.Core.World.Decorators;
using GlimmerWorks.Core.Mods.Resources.World;

namespace GlimmerWorks.Core.World.Structures;

/// <summary>
/// <para>
/// Accepts cells with a deterministic random chance based on the world seed and the
/// world-space cell position. It does not change when chunks are generated in a different order.
/// </para>
/// <para>
/// 根据世界种子和世界空间格坐标，以确定性随机概率接受格子。不随区块生成顺序变化。
/// </para>
/// </summary>
public sealed class RandomStructureCondition : IStructurePlacementCondition
{
    private const int ChanceResolution = 10000;

    public void FillMask(StructureGenerationContext context, StructureConditionResource condition, bool[] mask)
    {
        var chance = System.Math.Clamp(condition.Chance, 0.0F, 1.0F);
        if (chance <= 0.0F)
        {
            return;
        }

        var threshold = (int)System.MathF.Round(chance * ChanceResolution);
        var seed = DeterministicRandom.HashString($"{condition.PackId}:{condition.ResourceId}");
        for (var index = 0; index < mask.Length; index++)
        {
            var localX = index % EngineConstant.TerrainSetEdgeTiles;
            var localY = index / EngineConstant.TerrainSetEdgeTiles;
            var worldX = context.TerrainVertexVector.X + localX;
            var worldY = context.TerrainVertexVector.Y + localY;
            var roll = DeterministicRandom.NextIndex(ChanceResolution, context.WorldSeed,
                worldX, worldY, 0, 0, 0, seed);
            if (roll < threshold)
            {
                mask[index] = true;
            }
        }
    }
}

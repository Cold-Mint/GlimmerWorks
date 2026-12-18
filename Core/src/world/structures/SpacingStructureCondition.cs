using GlimmerWorks.Core.Mods.Resources;
using GlimmerWorks.Core.Mods.Resources.World;

namespace GlimmerWorks.Core.World.Structures;

/// <summary>
/// <para>Accepts cells on a deterministic world-space grid. This keeps structures spaced without global state.</para>
/// <para>接受世界空间固定网格上的格子。无需全局状态即可保证结构间距。</para>
/// </summary>
public sealed class SpacingStructureCondition : IStructurePlacementCondition
{
    public void FillMask(StructureGenerationContext context, StructureConditionResource condition, bool[] mask)
    {
        var spacing = condition.MinSpacing <= 0 ? 4 : condition.MinSpacing;
        var axis = condition.Vertical ? "y" : condition.Axis?.Trim().ToLowerInvariant() ?? "x";

        for (var index = 0; index < mask.Length; index++)
        {
            var localX = index % EngineConstant.TerrainSetEdgeTiles;
            var localY = index / EngineConstant.TerrainSetEdgeTiles;
            var worldX = context.TerrainVertexVector.X + localX;
            var worldY = context.TerrainVertexVector.Y + localY;

            var matches = axis switch
            {
                "y" => worldY % spacing == 0,
                "both" => worldX % spacing == 0 && worldY % spacing == 0,
                _ => worldX % spacing == 0
            };

            if (matches)
            {
                mask[index] = true;
            }
        }
    }
}

using GlimmerWorks.Core.Mods.Resources;
using GlimmerWorks.Core.World.Runtime;
using GlimmerWorks.Core.Mods.Resources.World;

namespace GlimmerWorks.Core.World.Structures;

/// <summary>
/// <para>Accepts cells whose world Y is inside a percentage range of the dimension height.</para>
/// <para>接受世界 Y 位于维度高度百分比范围内的格子。</para>
/// </summary>
public sealed class HeightStructureCondition : IStructurePlacementCondition
{
    public void FillMask(StructureGenerationContext context, StructureConditionResource condition, bool[] mask)
    {
        var height = context.WorldSettings.Height;
        if (height <= 0)
        {
            return;
        }

        var minPercent = System.Math.Min(condition.MinPercent, condition.MaxPercent);
        var maxPercent = System.Math.Max(condition.MinPercent, condition.MaxPercent);

        for (var index = 0; index < mask.Length; index++)
        {
            var localY = index / EngineConstant.TerrainSetEdgeTiles;
            var worldY = context.TerrainVertexVector.Y + localY;
            var percent = worldY / (float)height;
            if (percent >= minPercent && percent <= maxPercent)
            {
                mask[index] = true;
            }
        }
    }
}

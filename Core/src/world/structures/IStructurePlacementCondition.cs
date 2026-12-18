using GlimmerWorks.Core.Mods.Resources;
using GlimmerWorks.Core.Mods.Resources.World;

namespace GlimmerWorks.Core.World.Structures;

/// <summary>
/// <para>Confirms which cells of a terrain set can be used as structure origins.</para>
/// <para>确认地形集合中哪些格子可以作为结构原点。</para>
/// </summary>
public interface IStructurePlacementCondition
{
    /// <summary>
    /// <para>Fill a mask. <c>true</c> means the cell is accepted by this condition.</para>
    /// <para>填充掩码。<c>true</c> 表示该格子满足此条件。</para>
    /// </summary>
    void FillMask(StructureGenerationContext context, StructureConditionResource condition, bool[] mask);
}

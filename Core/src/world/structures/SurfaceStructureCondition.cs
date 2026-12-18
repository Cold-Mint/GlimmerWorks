using GlimmerWorks.Core.Mods.Resources;
using GlimmerWorks.Core.World.Terrain;
using GlimmerWorks.Core.Mods.Resources.World;

namespace GlimmerWorks.Core.World.Structures;

/// <summary>
/// <para>Accepts Solid cells whose upper neighbor is Air, i.e. the terrain surface.</para>
/// <para>接受上方为 Air 的 Solid 格子，也就是地表。</para>
/// </summary>
public sealed class SurfaceStructureCondition : IStructurePlacementCondition
{
    public void FillMask(StructureGenerationContext context, StructureConditionResource condition, bool[] mask)
    {
        var edge = EngineConstant.TerrainSetEdgeTiles;
        for (var localY = 0; localY < edge - 1; localY++)
        {
            for (var localX = 0; localX < edge; localX++)
            {
                var index = localY * edge + localX;
                var terrainTile = context.TerrainSet.GetTerrainTile(index);
                if (terrainTile.TerrainType != TerrainType.Solid)
                {
                    continue;
                }

                var above = context.TerrainSet.GetTerrainTile(index + edge);
                if (above.TerrainType == TerrainType.Air)
                {
                    mask[index] = true;
                }
            }
        }
    }
}

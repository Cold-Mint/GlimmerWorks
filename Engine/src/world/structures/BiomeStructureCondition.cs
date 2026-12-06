using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Engine.World.Terrain;

namespace GlimmerWorks.Engine.World.Structures;

/// <summary>
/// <para>Accepts Solid cells belonging to one of the configured biomes.</para>
/// <para>接受属于指定生物群系的 Solid 格子。</para>
/// </summary>
public sealed class BiomeStructureCondition : IStructurePlacementCondition
{
    public void FillMask(StructureGenerationContext context, StructureConditionResource condition, bool[] mask)
    {
        var accepted = condition.Biomes
            .Select(static biome => (biome.TargetPackId, biome.ResourceId))
            .ToHashSet();

        for (var index = 0; index < mask.Length; index++)
        {
            var terrainTile = context.TerrainSet.GetTerrainTile(index);
            if (terrainTile.TerrainType != TerrainType.Solid || terrainTile.BiomeResource is not { } biome)
            {
                continue;
            }

            if (accepted.Contains((biome.PackId, biome.ResourceId)))
            {
                mask[index] = true;
            }
        }
    }
}

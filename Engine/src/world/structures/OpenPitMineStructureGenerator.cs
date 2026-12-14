using GlimmerWorks.Engine.Log;
using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Engine.World;
using GlimmerWorks.Engine.World.Terrain;

namespace GlimmerWorks.Engine.World.Structures;

/// <summary>
/// <para>
/// Generates an open-pit mine: a tapered vertical pit open to the surface, with exposed
/// ore on the floor and lower walls. Only the ground layer is cleared; background walls
/// and decorations are preserved.
/// </para>
/// <para>
/// 生成露天矿洞：一个向地表敞开的锥形深坑，底部和下半部矿壁裸露矿石。只清除地面层，
/// 保留背景墙与背景装饰。
/// </para>
/// </summary>
public sealed class OpenPitMineStructureGenerator : IStructureGenerator
{
    public Structure? Generate(StructureGenerationContext context, TileVector origin,
        StructureResource definition)
    {
        var radius = System.Math.Clamp(definition.PitRadius, 1, 16);
        var depth = System.Math.Clamp(definition.PitDepth, 1, 32);
        var oreStartDepth = System.Math.Clamp(definition.PitOreStartDepth, 0, depth);
        var oreTile = definition.PitOreTile;
        var structure = new Structure();

        var groundAir = context.Dimension.GetTileRef(TerrainType.Air, TileLayerTypes.Ground);

        for (var level = 0; level <= depth; level++)
        {
            var depthFactor = depth > 0 ? level / (float)depth : 0.0F;
            var levelRadius = System.Math.Max(1,
                (int)System.MathF.Round(radius * (1.0F - depthFactor * 0.35F)));

            for (var x = -levelRadius; x <= levelRadius; x++)
            {
                SetLayerTile(structure, TileLayerTypes.Ground, x, -level, groundAir);
            }

            if (!oreTile.IsValid || level < oreStartDepth)
            {
                continue;
            }

            // Exposed ore floor at the bottom of the pit.
            // 矿洞底部裸露的矿石地板。
            if (level == depth)
            {
                for (var x = -levelRadius; x <= levelRadius; x++)
                {
                    SetLayerTile(structure, TileLayerTypes.Ground, x, -level - 1, oreTile);
                }
            }
            else
            {
                // Exposed ore veins running down the pit walls.
                // 沿矿洞两侧向下延伸的裸露矿脉。
                SetLayerTile(structure, TileLayerTypes.Ground, -levelRadius - 1, -level, oreTile);
                SetLayerTile(structure, TileLayerTypes.Ground, levelRadius + 1, -level, oreTile);
            }
        }

        if (structure.IsEmpty)
        {
            LogCat.Warn(
                $"Open-pit mine {definition.PackId}:{definition.ResourceId} generated no tiles.");
            return null;
        }

        return structure;
    }

    private static void SetLayerTile(Structure structure, TileLayerTypes layer, int x, int y,
        ResourceRef tile)
    {
        if (string.IsNullOrEmpty(tile.ResourceId))
        {
            return;
        }

        structure.SetTile(layer, x, y, tile.Clone());
    }
}

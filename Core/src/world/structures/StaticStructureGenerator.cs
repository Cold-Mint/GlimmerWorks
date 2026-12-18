using GlimmerWorks.Core.Log;
using GlimmerWorks.Core.Math;
using GlimmerWorks.Core.Mods.Resources;
using GlimmerWorks.Core.World.Tile;
using GlimmerWorks.Core.Mods.Resources.World;

namespace GlimmerWorks.Core.World.Structures;

/// <summary>
/// <para>Builds a structure from the explicit tile list in a static structure TOML file.</para>
/// <para>根据静态结构 TOML 文件中的显式瓦片列表生成结构。</para>
/// </summary>
public sealed class StaticStructureGenerator : IStructureGenerator
{
    public Structure? Generate(StructureGenerationContext context, TileVector origin, StructureResource definition)
    {
        var structure = new Structure();
        foreach (var tile in definition.Tiles)
        {
            if (!tile.Layer.IsSingleLayer() || string.IsNullOrEmpty(tile.Tile.ResourceId))
            {
                LogCat.Warn(
                    $"Static structure {definition.PackId}:{definition.ResourceId} contains an invalid tile.");
                return null;
            }

            structure.SetTile(tile.Layer, tile.X, tile.Y, tile.Tile.Clone());
        }

        return structure.IsEmpty ? null : structure;
    }
}

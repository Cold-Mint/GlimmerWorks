using GlimmerWorks.Core.World;
using GlimmerWorks.Core.World.Terrain;
using JetBrains.Annotations;
using Tomlyn.Serialization;
using GlimmerWorks.Core.World.Tile;

namespace GlimmerWorks.Core.Mods.Resources.Tile;

/// <summary>
/// <para>Maps a terrain type and tile layer to the tile resource used in that cell.</para>
/// <para>把地形类型和瓦片图层映射到该格使用的瓦片资源。</para>
/// </summary>
public class TileOverRide
{
    [UsedImplicitly]
    [TomlPropertyName("resource_ref")]
    public ResourceRef ResourceRef { get; set; } = new();

    [UsedImplicitly]
    [TomlPropertyName("layer")]
    public TileLayerTypes TileLayerTypes { get; set; } = TileLayerTypes.BackGroud;

    [UsedImplicitly]
    [TomlPropertyName("terrain_type")]
    public TerrainType TerrainType { get; set; } = TerrainType.Air;
}

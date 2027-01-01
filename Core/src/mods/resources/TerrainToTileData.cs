using GlimmerWorks.Core.World.Ecs;
using GlimmerWorks.Core.World.Terrains;
using GlimmerWorks.Shared.Resources;
using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Core.Mods.Resources;

/// <summary>
/// <para>TerrainToTileResourceRef</para>
/// <para>地形到瓦片资源引用</para>
/// </summary>
[UsedImplicitly]
public class TerrainToTileData
{
    [UsedImplicitly]
    [TomlPropertyName("tile_layer_type")]
    public TileLayerType TileLayerType { get; set; } = TileLayerType.BackGround;

    [UsedImplicitly]
    [TomlPropertyName("terrain_type")]
    public TerrainType TerrainType { get; set; } = TerrainType.Air;

    [UsedImplicitly]
    [TomlPropertyName("tile_resource_ref")]
    public ResourceRef? TileResourceRef { get; set; }
}
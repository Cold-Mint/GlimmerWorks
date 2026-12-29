using GlimmerWorks.Core.Math;
using GlimmerWorks.Core.World.Ecs;

namespace GlimmerWorks.Core.World.Terrains;

public record struct TerrainKey(
    TerrainRelativeVector TerrainRelativeVector,
    TileLayerType TileLayerType = TileLayerType.BackGround);
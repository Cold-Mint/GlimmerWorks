using GlimmerWorks.Core.Math;
using GlimmerWorks.Core.World.Ecs;
using MemoryPack;

namespace GlimmerWorks.Core.World.Chunks;

[MemoryPackable]
public partial record struct ChunkTileKey(
    ChunkRelativeVector ChunkRelativeVector,
    TileLayerType TileLayerType = TileLayerType.BackGround);
using GlimmerWorks.Core.Math;

namespace GlimmerWorks.Core.World.Tile;

/// <summary>
/// <para>A persisted player edit of one tile layer.</para>
/// <para>一个已持久化的玩家瓦片图层修改。</para>
/// </summary>
public readonly record struct TileEditSnapshot(
    ChunkVertexVector Chunk,
    TileLayerTypes Layer,
    int Index,
    TileStatus Status);

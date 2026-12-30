using MemoryPack;

namespace GlimmerWorks.Core.World.Chunks;

/// <summary>
/// <para>Chunk</para>
/// <para>区块</para>
/// </summary>
[MemoryPackable]
public partial class Chunk
{
    public Dictionary<ChunkTileKey, TileStatus> TileStatus { get; set; } = [];

    internal Chunk()
    {
    }
}
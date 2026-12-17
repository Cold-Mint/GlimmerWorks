using MemoryPack;

namespace GlimmerWorks.Visual.Save;

/// <summary>
/// <para>All saved state for one chunk.</para>
/// <para>一个区块的完整存档数据。</para>
/// </summary>
[MemoryPackable]
public sealed partial class ChunkSaveData
{
    public int Version { get; set; } = 1;
    public int ChunkX { get; set; }
    public int ChunkY { get; set; }
    public List<SavedTileEdit> TileEdits { get; set; } = [];
    public List<SavedMiningProgress> MiningProgress { get; set; } = [];
    public List<SavedDrop> DroppedItems { get; set; } = [];
    public List<SavedContainer> Containers { get; set; } = [];
    public List<SavedCircuitState> CircuitStates { get; set; } = [];
}

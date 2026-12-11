using MemoryPack;

namespace GlimmerWorks.Game.Save;

/// <summary>
/// <para>Runtime state that belongs to one dimension.</para>
/// <para>属于一个维度的运行时存档数据。</para>
/// </summary>
[MemoryPackable]
public sealed partial class DimensionSaveData
{
    public int Version { get; set; } = 1;
    public string PackId { get; set; } = string.Empty;
    public string ResourceId { get; set; } = string.Empty;
    public List<SavedTileEdit> TileEdits { get; set; } = [];
    public List<SavedMiningProgress> MiningProgress { get; set; } = [];
    public List<SavedDrop> DroppedItems { get; set; } = [];
    public List<SavedContainer> Containers { get; set; } = [];
}

using MemoryPack;

namespace GlimmerWorks.Visual.Save;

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

    /// <summary>
    /// <para>Normalized time of day in [0, 1). Negative means "use the dimension start time".</para>
    /// <para>归一化的世界时间，范围 [0, 1)。负值表示使用维度起始时间。</para>
    /// </summary>
    public float TimeOfDay { get; set; } = -1.0F;
    public List<SavedTileEdit> TileEdits { get; set; } = [];
    public List<SavedMiningProgress> MiningProgress { get; set; } = [];
    public List<SavedDrop> DroppedItems { get; set; } = [];
    public List<SavedContainer> Containers { get; set; } = [];
    public List<SavedCircuitState> CircuitStates { get; set; } = [];
}

/// <summary>
/// <para>Small sidecar file that stores the dimensions' world clock.</para>
/// <para>保存维度世界时间的小型附属文件。</para>
/// </summary>
[MemoryPackable]
public sealed partial class DimensionLightingSaveData
{
    /// <summary>
    /// <para>Normalized time of day in [0, 1).</para>
    /// <para>归一化的世界时间，范围 [0, 1)。</para>
    /// </summary>
    public float TimeOfDay { get; set; } = -1.0F;
}

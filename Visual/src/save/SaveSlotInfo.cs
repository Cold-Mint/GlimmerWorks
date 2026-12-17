namespace GlimmerWorks.Visual.Save;

/// <summary>
/// <para>A save slot discovered on disk.</para>
/// <para>磁盘上发现的一个存档槽位。</para>
/// </summary>
public sealed class SaveSlotInfo(string slotId, SaveManifest manifest)
{
    public string SlotId { get; } = slotId;

    public SaveManifest Manifest { get; } = manifest;
}

/// <summary>
/// <para>All data required to continue a save slot.</para>
/// <para>继续一个存档所需的全部数据。</para>
/// </summary>
public sealed class SaveLoadResult(
    string slotId,
    SaveManifest manifest,
    PlayerSaveData player,
    DimensionSaveData? dimension)
{
    public string SlotId { get; } = slotId;

    public SaveManifest Manifest { get; } = manifest;

    public PlayerSaveData Player { get; } = player;

    public DimensionSaveData? Dimension { get; } = dimension;
}

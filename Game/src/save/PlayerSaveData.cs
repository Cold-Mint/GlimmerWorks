using MemoryPack;

namespace GlimmerWorks.Game.Save;

/// <summary>
/// <para>The local player's saved position and inventory.</para>
/// <para>本地玩家的位置和物品栏存档。</para>
/// </summary>
[MemoryPackable]
public sealed partial class PlayerSaveData
{
    public int Version { get; set; } = 3;
    public float X { get; set; }
    public float Y { get; set; }
    public int SelectedHotbarIndex { get; set; }
    public List<SavedItem> Hotbar { get; set; } = [];
    public List<SavedItem> Backpack { get; set; } = [];

    /// <summary>
    /// <para>Saved health. Negative means the save predates health persistence.</para>
    /// <para>保存的生命值。负数表示该存档尚未记录生命值。</para>
    /// </summary>
    public float Health { get; set; } = -1.0F;

    /// <summary>
    /// <para>Saved hunger. Negative means the save predates hunger persistence.</para>
    /// <para>保存的饥饿度。负数表示该存档尚未记录饥饿度。</para>
    /// </summary>
    public float Hunger { get; set; } = -1.0F;

    /// <summary>
    /// <para>Saved magic. Negative means the save predates magic persistence.</para>
    /// <para>保存的法术值。负数表示该存档尚未记录法术值。</para>
    /// </summary>
    public float Magic { get; set; } = -1.0F;
}

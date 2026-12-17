using MemoryPack;

namespace GlimmerWorks.Visual.Save;

/// <summary>
/// <para>The local player's saved position and inventory.</para>
/// <para>本地玩家的位置和物品栏存档。</para>
/// </summary>
[MemoryPackable]
public sealed partial class PlayerSaveData
{
    public int Version { get; set; } = 4;
    public float X { get; set; }
    public float Y { get; set; }
    public int SelectedHotbarIndex { get; set; }
    public List<SavedItem> Hotbar { get; set; } = [];
    public List<SavedItem> Backpack { get; set; } = [];

    /// <summary>
    /// <para>Saved health.</para>
    /// <para>保存的生命值。</para>
    /// </summary>
    public float Health { get; set; }

    /// <summary>
    /// <para>Saved hunger.</para>
    /// <para>保存的饥饿度。</para>
    /// </summary>
    public float Hunger { get; set; }

    /// <summary>
    /// <para>Saved magic.</para>
    /// <para>保存的法术值。</para>
    /// </summary>
    public float Magic { get; set; }
}

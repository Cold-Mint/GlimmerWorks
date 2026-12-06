using MemoryPack;

namespace GlimmerWorks.Game.Save;

/// <summary>
/// <para>The local player's saved position and inventory.</para>
/// <para>本地玩家的位置和物品栏存档。</para>
/// </summary>
[MemoryPackable]
public sealed partial class PlayerSaveData
{
    public int Version { get; set; } = 1;
    public float X { get; set; }
    public float Y { get; set; }
    public int SelectedHotbarIndex { get; set; }
    public List<SavedItemStack> Hotbar { get; set; } = [];
    public List<SavedItemStack> Backpack { get; set; } = [];
}

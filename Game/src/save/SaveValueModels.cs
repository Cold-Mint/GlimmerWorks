using GlimmerWorks.Engine.Mods;
using MemoryPack;

namespace GlimmerWorks.Game.Save;

[MemoryPackable]
public sealed partial class SavedResourceRef
{
    public string RequesterPackId { get; set; } = string.Empty;
    public string TargetPackId { get; set; } = string.Empty;
    public string ResourceType { get; set; } = string.Empty;
    public string ResourceId { get; set; } = string.Empty;

    public static SavedResourceRef From(ResourceRef reference)
    {
        return new SavedResourceRef
        {
            RequesterPackId = reference.RequesterPackId,
            TargetPackId = reference.TargetPackId,
            ResourceType = reference.ResourceType,
            ResourceId = reference.ResourceId
        };
    }

    public ResourceRef ToResourceRef()
    {
        return new ResourceRef
        {
            RequesterPackId = RequesterPackId,
            TargetPackId = TargetPackId,
            ResourceType = ResourceType,
            ResourceId = ResourceId
        };
    }
}

[MemoryPackable]
public sealed partial class SavedItem
{
    public SavedResourceRef Item { get; set; } = new();
    public int Count { get; set; } = 1;
    public List<SavedResourceRef> Abilities { get; set; } = [];

    /// <summary>
    /// <para>Optional player-given item name.</para>
    /// <para>可选的玩家自定义物品名称。</para>
    /// </summary>
    public string CustomName { get; set; } = string.Empty;

    /// <summary>
    /// <para>Durability of each inserted ability, aligned with <see cref="Abilities"/>.</para>
    /// <para>每个已插入能力的耐久度，与 <see cref="Abilities"/> 顺序对应。</para>
    /// </summary>
    public List<float> AbilityDurabilities { get; set; } = [];

    /// <summary>
    /// <para>Current durability.</para>
    /// <para>当前耐久度。</para>
    /// </summary>
    public float Durability { get; set; }
}

[MemoryPackable]
public sealed partial class SavedTileEdit
{
    public int ChunkX { get; set; }
    public int ChunkY { get; set; }
    public int Layer { get; set; }
    public int Index { get; set; }
    public SavedResourceRef Tile { get; set; } = new();
    public int TerrainType { get; set; }
    public bool IsLargeTilePart { get; set; }
    public int LargeOriginX { get; set; }
    public int LargeOriginY { get; set; }
    public int Rotation { get; set; } = 1;
}

[MemoryPackable]
public sealed partial class SavedMiningProgress
{
    public int ChunkX { get; set; }
    public int ChunkY { get; set; }
    public int Layer { get; set; }
    public int Index { get; set; }
    public float Progress { get; set; }
}

[MemoryPackable]
public sealed partial class SavedDrop
{
    public float X { get; set; }
    public float Y { get; set; }
    public SavedItem Item { get; set; } = new();
}

[MemoryPackable]
public sealed partial class SavedContainer
{
    public int X { get; set; }
    public int Y { get; set; }
    public SavedResourceRef Station { get; set; } = new();
    public List<SavedContainerSlot> Slots { get; set; } = [];
}

[MemoryPackable]
public sealed partial class SavedContainerSlot
{
    public int Index { get; set; }
    public SavedItem Item { get; set; } = new();
}

[MemoryPackable]
public sealed partial class SavedCircuitState
{
    public int X { get; set; }
    public int Y { get; set; }
    public int Layer { get; set; }
    public int DeviceSlot { get; set; }
    public SavedResourceRef Device { get; set; } = new();
    public List<double> State { get; set; } = [];
}

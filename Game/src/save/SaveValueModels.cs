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
    public SavedCapturedCreature? CapturedCreature { get; set; }

    /// <summary>
    /// <para>Optional player-given item name.</para>
    /// <para>可选的玩家自定义物品名称。</para>
    /// </summary>
    public string CustomName { get; set; } = string.Empty;
}

[MemoryPackable]
public sealed partial class SavedCapturedCreature
{
    public SavedResourceRef Definition { get; set; } = new();
    public List<SavedCapturedPart> Parts { get; set; } = [];
}

[MemoryPackable]
public sealed partial class SavedCapturedPart
{
    public string SlotPath { get; set; } = string.Empty;
    public SavedResourceRef Part { get; set; } = new();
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

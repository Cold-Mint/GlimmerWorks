using GlimmerWorks.Shared.Resources;
using MemoryPack;

namespace GlimmerWorks.Core.World.Chunks;

[MemoryPackable]
public partial record TileStatus
{
    //Tile resource reference
    //瓦片的资源引用
    public ResourceRef? ResourceRef { get; set; }
}
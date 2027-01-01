using GlimmerWorks.Shared;
using GlimmerWorks.Shared.Resources;
using MemoryPack;

namespace GlimmerWorks.Core.World;

[MemoryPackable]
public sealed partial class DimensionManifest
{
    public string Uuid { get; set; } = Guid.NewGuid().ToString();
    public int GameCode { get; set; } = SharedConstant.GameCode;

    public int Width { get; set; } = 120000;
    public int Height { get; set; } = 512;

    /// <summary>
    /// <para>DimensionResourceRef</para>
    /// <para>维度资源引用</para>
    /// </summary>
    public ResourceRef? DimensionResourceRef { get; set; }
}
using GlimmerWorks.Core.Mods;
using MemoryPack;

namespace GlimmerWorks.Core.Saves;

/// <summary>
/// <para>A dimension file stored inside the save's dimension directory.</para>
/// <para>存档 dimension 目录中的一个维度文件。</para>
/// </summary>
[MemoryPackable]
public sealed partial class SavedDimensionInfo
{
    public ResourceRef? Dimension { get; set; }
    public long UpdatedAtTicks { get; set; }
}

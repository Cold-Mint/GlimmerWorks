using MemoryPack;

namespace GlimmerWorks.Core.Saves;

/// <summary>
/// <para>The save slot manifest. One save directory contains one manifest.</para>
/// <para>存档槽位清单。每个存档目录包含一个清单文件。</para>
/// </summary>
[MemoryPackable]
public sealed partial class SaveManifest
{
    public string UUID { get; set; } = Guid.NewGuid().ToString();
    public int Version { get; set; } = 1;
    public string WorldName { get; set; } = string.Empty;
    public int Seed { get; set; }
    public int Width { get; set; } = 120000;
    public int Height { get; set; } = 512;
    public long CreatedAtTicks { get; set; }
    public long UpdatedAtTicks { get; set; }
    public List<SavedDimensionInfo> Dimensions { get; set; } = [];
}
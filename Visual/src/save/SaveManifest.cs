using MemoryPack;

namespace GlimmerWorks.Visual.Save;

/// <summary>
/// <para>The save slot manifest. One save directory contains one manifest.</para>
/// <para>存档槽位清单。每个存档目录包含一个清单文件。</para>
/// </summary>
[MemoryPackable]
public sealed partial class SaveManifest
{
    public int Version { get; set; } = 1;
    public string SlotId { get; set; } = string.Empty;
    public string WorldName { get; set; } = string.Empty;
    public int Seed { get; set; }
    public int Width { get; set; } = 120000;
    public int Height { get; set; } = 512;
    public string ActiveDimensionPackId { get; set; } = string.Empty;
    public string ActiveDimensionResourceId { get; set; } = string.Empty;
    public long CreatedAtUtcTicks { get; set; }
    public long UpdatedAtUtcTicks { get; set; }
    public List<SavedDimensionInfo> Dimensions { get; set; } = [];
}

/// <summary>
/// <para>A dimension file stored inside the save's dimension directory.</para>
/// <para>存档 dimension 目录中的一个维度文件。</para>
/// </summary>
[MemoryPackable]
public sealed partial class SavedDimensionInfo
{
    public string PackId { get; set; } = string.Empty;
    public string ResourceId { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public long UpdatedAtUtcTicks { get; set; }
}

using MemoryPack;

namespace GlimmerWorks.Core.Archive;

/// <summary>
/// <para>ArchiveManifest</para>
/// <para>存档清单文件</para>
/// </summary>
[MemoryPackable]
public sealed partial class ArchiveManifest
{
    public string Uuid { get; set; } = Guid.NewGuid().ToString();
    public int GameCode { get; set; } = 1;
    public string WorldName { get; set; } = string.Empty;
    public int Seed { get; set; }
    public int Width { get; set; } = 120000;
    public int Height { get; set; } = 512;
    public long CreatedAtTicks { get; set; }
    public long UpdatedAtTicks { get; set; }
}
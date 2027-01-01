using MemoryPack;

namespace GlimmerWorks.Shared.Cache;

/// <summary>
/// <para>CacheManifest</para>
/// <para>缓存清单</para>
/// </summary>
[MemoryPackable]
internal sealed partial class CacheManifest
{
    public long CacheCode { get; set; }

    public Dictionary<string, string> PathToId { get; } = new();
}
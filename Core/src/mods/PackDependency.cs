using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Core.Mods;

/// <summary>
/// A dependency on another pack.
/// 对另一个资源包的依赖。
/// </summary>
[UsedImplicitly]
public sealed class PackDependency
{
    [UsedImplicitly]
    [TomlPropertyName("min_version")]
    public long MinVersion { get; set; }

    [UsedImplicitly]
    [TomlPropertyName("pack_id")]
    public string PackId { get; set; } = string.Empty;
}
using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Shared.Mods.Packs;

/// <summary>
/// Pack dependency entry, mirroring [[pack_dependencies]] in pack.toml.
/// 资源包依赖项，对应 pack.toml 中的 [[pack_dependencies]]。
/// </summary>
[UsedImplicitly]
public sealed class PackDependency
{
    [UsedImplicitly]
    [TomlPropertyName("pack_id")]
    public string PackId { get; set; } = string.Empty;
}
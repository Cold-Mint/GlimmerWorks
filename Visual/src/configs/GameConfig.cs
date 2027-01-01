using GlimmerWorks.Shared;
using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Visual.Configs;

public class GameConfig : SharedConfig
{
    [UsedImplicitly]
    [TomlPropertyName("window")]
    public WindowConfig Window { get; set; } = new();
}
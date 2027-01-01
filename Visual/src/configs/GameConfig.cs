using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Visual.Configs;

public class GameConfig
{
    [UsedImplicitly]
    [TomlPropertyName("window")]
    public WindowConfig Window { get; set; } = new();
}
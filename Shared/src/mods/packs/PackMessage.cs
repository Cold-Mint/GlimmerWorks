using GlimmerWorks.Shared.Log;
using GlimmerWorks.Shared.Vfs;

namespace GlimmerWorks.Shared.Mods.Packs;

public sealed class PackMessage(string name, params object[] args)
{
    public string Name => name;

    public object[] Args => args;

    public VirtualPath? Path { get; init; }

    public LogLevels Level { get; init; } = LogLevels.Info;
}
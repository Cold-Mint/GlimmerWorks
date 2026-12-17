using GlimmerWorks.Core.Log;
using GlimmerWorks.Core.Vfs;

namespace GlimmerWorks.Core.Mods;

public sealed class PackMessage(string name, params object[] args)
{
    public string Name => name;

    public object[] Args => args;

    public VirtualPath? Path { get; init; }

    public LogLevels Level { get; init; } = LogLevels.Info;
}
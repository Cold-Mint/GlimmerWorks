using GlimmerWorks.Core.Vfs;

namespace GlimmerWorks.Core.Contexts;

/// <summary>
/// <para>AppContext</para>
/// <para>应用上下文</para>
/// </summary>
public class AppContext
{
    public VirtualFileSystem VirtualFileSystem { get; } = new();

    public DataRepository DataRepository { get; } = new();
}
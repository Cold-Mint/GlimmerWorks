using GlimmerWorks.Shared.Vfs;

namespace GlimmerWorks.Shared;

/// <summary>
/// <para>TomlContext</para>
/// <para>Toml解析上下文</para>
/// </summary>
public class TomlContext
{
    public VirtualFileSystem? VirtualFileSystem { get; set; }
    public DataRepository? DataRepository { get; set; }

    public string? RequesterPackId { get; set; }
}
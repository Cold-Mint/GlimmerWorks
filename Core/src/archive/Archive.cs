using GlimmerWorks.Core.Vfs;

namespace GlimmerWorks.Core.Archive;

/// <summary>
/// <para>Archive</para>
/// <para>玩家的游戏档案。</para>
/// </summary>
public class Archive
{
    /// <summary>
    /// <para>ArchiveManifest</para>
    /// <para>存档的清单文件</para>
    /// </summary>
    public ArchiveManifest ArchiveManifest { get; }

    /// <summary>
    /// <para>Path</para>
    /// <para>存档的路径</para>
    /// </summary>
    public VirtualPath Path { get; }

    /// <summary>
    /// <para>Use the internal keyword in the constructor to prevent external creation of instances</para>
    /// <para>在构造函数使用internal关键字来禁止外部创建实例</para>
    /// </summary>
    /// <param name="path"></param>
    /// <param name="archiveManifest"></param>
    internal Archive(VirtualPath path, ArchiveManifest archiveManifest)
    {
        ArchiveManifest = archiveManifest;
        Path = path;
    }
}
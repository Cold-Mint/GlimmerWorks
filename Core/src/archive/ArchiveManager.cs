using GlimmerWorks.Core.Archive;
using GlimmerWorks.Core.Extensions;
using GlimmerWorks.Core.Vfs;

namespace GlimmerWorks.Core.archive;

using AppContext = GlimmerWorks.Core.Contexts.AppContext;

public class ArchiveManager(AppContext appContext)
{
    private readonly Dictionary<string, Archive.Archive> _archiveDictionary = new();
    public const string ArchiveManifestFileName = "manifest.bin";
    public int Count => _archiveDictionary.Count;

    /// <summary>
    /// <para>CreateArchive</para>
    /// <para>创建存档</para>
    /// </summary>
    /// <param name="archiveManifest"></param>
    /// <returns></returns>
    public Archive.Archive CreateArchive(ArchiveManifest archiveManifest)
    {
        var archive = new Archive.Archive(GetArchivePath(archiveManifest.Uuid), archiveManifest);
        _archiveDictionary[archiveManifest.Uuid] = archive;
        return archive;
    }

    /// <summary>
    /// <para>Save</para>
    /// <para>保存存档</para>
    /// </summary>
    /// <param name="uuid"></param>
    public bool Save(string uuid)
    {
        if (_archiveDictionary.TryGetValue(uuid, out var archive))
        {
            var virtualPath = GetArchivePath(uuid);
            if (!appContext.VirtualFileSystem.Mkdir(virtualPath))
            {
                return false;
            }

            appContext.VirtualFileSystem.WriteMemoryPack(virtualPath.Combine(ArchiveManifestFileName),
                archive.ArchiveManifest);
            return true;
        }

        return false;
    }

    /// <summary>
    /// <para>GetArchivePath</para>
    /// <para>获取存档路径</para>
    /// </summary>
    /// <param name="uuid"></param>
    /// <returns></returns>
    private VirtualPath GetArchivePath(string uuid)
    {
        return new VirtualPath(appContext.Config.ArchivePath.SplitPath()).Combine(uuid);
    }

    /// <summary>
    /// <para>DeleteArchive</para>
    /// <para>删除存档</para>
    /// </summary>
    /// <param name="uuid"></param>
    /// <returns></returns>
    public bool DeleteArchive(string uuid)
    {
        if (_archiveDictionary.Remove(uuid))
        {
            return appContext.VirtualFileSystem.Delete(GetArchivePath(uuid));
        }
        return false;
    }
}
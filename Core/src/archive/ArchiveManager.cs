using GlimmerWorks.Core.Archive;
using GlimmerWorks.Core.Extensions;
using GlimmerWorks.Core.Log;
using GlimmerWorks.Core.Vfs;

namespace GlimmerWorks.Core.archive;

using AppContext = GlimmerWorks.Core.Contexts.AppContext;

/// <summary>
/// <para>存档管理器</para>
/// <para>ArchiveManager</para>
/// </summary>
public class ArchiveManager
{
    private readonly Dictionary<string, Archive.Archive> _archiveDictionary = new();
    public const string ArchiveManifestFileName = "manifest.bin";
    public int Count => _archiveDictionary.Count;

    private readonly AppContext _appContext;

    private readonly VirtualPath _archivePath;

    internal ArchiveManager(AppContext appContext)
    {
        _appContext = appContext;
        _archivePath = new VirtualPath(_appContext.Config.ArchivePath.SplitPath());
        if (!appContext.VirtualFileSystem.Mkdir(_archivePath))
        {
            LogCat.Warn("ArchiveManager: cannot create archive: " + _archivePath.Path);
            return;
        }

        LoadArchives();
    }

    /// <summary>
    /// <para>Load Archives</para>
    /// <para>加载存档</para>
    /// </summary>
    public void LoadArchives()
    {
        var list = _appContext.VirtualFileSystem.List(_archivePath);
        if (list == null)
        {
            return;
        }

        foreach (var fileEntry in list)
        {
            if (!fileEntry.IsDirectory)
            {
                continue;
            }

            var path = fileEntry.Path;
            if (path == null)
            {
                continue;
            }

            LoadArchivesFromPath(new VirtualPath(path.Path).Combine(ArchiveManifestFileName));
        }
    }

    /// <summary>
    /// <para>When loading a save, the path to the manifest file must be passed in.</para>
    /// <para>加载存档时需要传入清单文件路径</para>
    /// </summary>
    /// <param name="manifestPath"></param>
    private void LoadArchivesFromPath(VirtualPath manifestPath)
    {
        var archiveManifest = ReadArchiveManifest(manifestPath);
        if (archiveManifest == null)
        {
            return;
        }

        if (_archiveDictionary.ContainsKey(archiveManifest.Uuid))
        {
            return;
        }

        CreateArchive(archiveManifest);
    }

    /// <summary>
    /// <para>ReadArchiveManifest</para>
    /// <para>读取存档清单文件</para>
    /// </summary>
    /// <param name="manifestPath"></param>
    /// <returns></returns>
    private ArchiveManifest? ReadArchiveManifest(VirtualPath manifestPath)
    {
        if (!_appContext.VirtualFileSystem.FileExists(manifestPath))
        {
            return null;
        }

        var archiveManifest = _appContext.VirtualFileSystem.ReadMemoryPack<ArchiveManifest>(manifestPath);
        if (archiveManifest == null)
        {
            return null;
        }

        return archiveManifest;
    }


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
            if (!_appContext.VirtualFileSystem.Mkdir(virtualPath))
            {
                return false;
            }

            _appContext.VirtualFileSystem.WriteMemoryPack(virtualPath.Combine(ArchiveManifestFileName),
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
        return new VirtualPath(_appContext.Config.ArchivePath.SplitPath()).Combine(uuid);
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
            return _appContext.VirtualFileSystem.Delete(GetArchivePath(uuid));
        }
        return false;
    }
}
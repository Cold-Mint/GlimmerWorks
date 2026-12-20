using GlimmerWorks.Core.Extensions;
using GlimmerWorks.Core.Log;
using GlimmerWorks.Core.Vfs;
using AppContext = GlimmerWorks.Core.Contexts.AppContext;

namespace GlimmerWorks.Core.Mods.Packs;

/// <summary>
/// <para>PackManager</para>
/// <para>包管理器</para>
/// </summary>
/// <typeparam name="TPack"></typeparam>
public abstract class PackManager<TPack>(AppContext appContext) where TPack : BasePack
{
    private readonly Dictionary<string, TPack> _packDictionary = new();
    private readonly HashSet<string> _readOnlyPack = new();
    private Action<PackMessage>? _onMessage;
    private readonly Dictionary<string, VirtualPath> _idToVirtualPath = new();
    private readonly List<TPack> _packs = [];
    private bool _scaning;

    /// <summary>
    /// <para>Message callback for this manager and all loaded packs.</para>
    /// <para>包管理器及所有已加载包的消息回调。</para>
    /// </summary>
    public Action<PackMessage>? OnMessage
    {
        get => _onMessage;
        set
        {
            _onMessage = value;
            foreach (var basePack in _packs)
            {
                basePack.OnMessage = value;
            }
        }
    }

    protected IEnumerable<TPack> GetPacks(
        Func<TPack, bool>? filter = null,
        IComparer<TPack>? comparer = null)
    {
        IEnumerable<TPack> query = _packs;
        if (filter is not null)
        {
            query = query.Where(filter);
        }

        if (comparer is not null)
        {
            query = query.OrderBy(p => p, comparer);
        }

        return query;
    }

    /// <summary>
    /// <para>The number of loaded packs.</para>
    /// <para>已加载的包数量。</para>
    /// </summary>
    public int PackCount => _packs.Count;

    /// <summary>
    /// <para>Is it a read-only package</para>
    /// <para>是否为只读包</para>
    /// </summary>
    /// <param name="packId"></param>
    /// <returns></returns>
    public bool IsReadOnlyPack(string packId)
    {
        return _readOnlyPack.Contains(packId);
    }

    /// <summary>
    /// <para>GetPack</para>
    /// <para>获取某个包</para>
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    public TPack? GetPack(string id)
    {
        return _packDictionary.GetValueOrDefault(id);
    }

    /// <summary>
    /// <para>Scan</para>
    /// <para>扫描某个目录的包</para>
    /// </summary>
    /// <param name="virtualPath"></param>
    /// <param name="append">
    ///<para>Keep the already loaded packs and add the scanned packs after them.</para>
    ///<para>是否追加到已加载的包之后，而不是清空后重新加载。</para>
    /// </param>
    /// <param name="readOnly">
    ///<para>Mark the scanned packs as read-only (built-in packs).</para>
    ///<para>是否将扫描到的包标记为只读包（内置包）。</para>
    /// </param>
    /// <returns>
    ///<para>The number of newly loaded packs, if it is -1, indicates that the scanning process failed.</para>
    ///<para>新加载的包数量，如果为-1，那么表示扫描失败。</para>
    /// </returns>
    public async Task<int> ScanAndLoad(VirtualPath virtualPath,
        bool append = false, bool readOnly = false)
    {
        if (_scaning)
        {
            return -1;
        }

        return await Task.Run(() =>
        {
            _scaning = true;
            try
            {
                return ScanAndLoadCore(virtualPath, append, readOnly);
            }
            finally
            {
                _scaning = false;
            }
        });
    }

    private int ScanAndLoadCore(VirtualPath virtualPath, bool append, bool readOnly)
    {
        if (!append)
        {
            _packs.Clear();
            _idToVirtualPath.Clear();
            _packDictionary.Clear();
        }

        var fileEntryList = appContext.VirtualFileSystem.List(virtualPath);
        if (fileEntryList == null)
        {
            return 0;
        }

        var loadedPacks = LoadPacks(fileEntryList, readOnly);

        foreach (var basePack in loadedPacks)
        {
            basePack.RegisterResourceType(basePack.ResourceTypeDictionary);
            basePack.Load();
        }

        //Apply patch resources.
        //应用补丁资源。
        appContext.DataRepository.ApplyPatch();
        return loadedPacks.Count;
    }

    private List<TPack> LoadPacks(IEnumerable<FileEntry> fileEntryList, bool readOnly)
    {
        List<TPack> loadedPacks = [];
        foreach (var fileEntry in fileEntryList)
        {
            var pack = TryLoadPack(fileEntry, readOnly);
            if (pack != null)
            {
                loadedPacks.Add(pack);
            }
        }

        return loadedPacks;
    }

    private TPack? TryLoadPack(FileEntry fileEntry, bool readOnly)
    {
        if (!fileEntry.IsDirectory)
        {
            return null;
        }

        var path = fileEntry.Path;
        if (path == null)
        {
            return null;
        }

        var packManifest = ReadAndCheckManifest(path);
        if (packManifest == null)
        {
            return null;
        }

        var pack = CreatePack(path, packManifest);
        pack.OnMessage = _onMessage;
        pack.IsReadOnly = readOnly;
        if (readOnly)
        {
            _readOnlyPack.Add(packManifest.Id);
        }

        pack.LoadAllTemplate();
        _packDictionary[packManifest.Id] = pack;
        _idToVirtualPath[packManifest.Id] = path;
        _packs.Add(pack);
        return pack;
    }

    /// <summary>
    /// <para>ExtraChecklist</para>
    /// <para>额外检查清单文件</para>
    /// </summary>
    /// <param name="packManifest"></param>
    /// <param name="manifestPath"></param>
    /// <returns></returns>
    protected virtual bool ExtraCheckManifest(PackManifest packManifest, VirtualPath manifestPath)
    {
        return true;
    }


    /// <summary>
    /// <para>ReadAndCheckManifest</para>
    /// <para>读取并检查清单文件</para>
    /// </summary>
    /// <param name="path"></param>
    /// <returns></returns>
    private PackManifest? ReadAndCheckManifest(VirtualPath path)
    {
        var manifestPath = path.Combine("manifest.toml");
        var packManifest = appContext.VirtualFileSystem.ReadToml<PackManifest>(manifestPath);
        if (packManifest == null)
        {
            OnMessage?.Invoke(new PackMessage(
                "The manifest.toml file cannot be read.")
            {
                Path = manifestPath,
                Level = LogLevels.Warn
            });
            return null;
        }

        if (packManifest.MinGameCode > Constant.GameCode)
        {
            OnMessage?.Invoke(new PackMessage(
                "The minimum game version is higher than the current game version.")
            {
                Path = manifestPath,
                Level = LogLevels.Warn
            });
            return null;
        }

        if (_idToVirtualPath.TryGetValue(packManifest.Id, out var oldPath))
        {
            OnMessage?.Invoke(new PackMessage(
                "Due to the duplicate package ID, loading is prohibited. The solution is as follows:\n1. Modify the manifest.toml file located in the {0} directory and change the ID to {2} to achieve simultaneous loading.\n2. Remove the package located at {0} or remove the package located at {1}.",
                path.Path, oldPath.Path, $"{packManifest.Id}_alt")
            {
                Path = manifestPath,
                Level = LogLevels.Error
            });
            return null;
        }

        if (!packManifest.Id.IsSnakeCase())
        {
            OnMessage?.Invoke(new PackMessage(
                "{0} must use snake_case (expected: {1}, actual: {2}).", "id",
                packManifest.Id.ToSnakeCase(), packManifest.Id)
            {
                Path = manifestPath,
                Level = LogLevels.Error
            });
        }

        return ExtraCheckManifest(packManifest, manifestPath) ? packManifest : null;
    }

    protected abstract TPack CreatePack(VirtualPath packRootPath, PackManifest manifest);
}
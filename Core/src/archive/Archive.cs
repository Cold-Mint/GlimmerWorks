using GlimmerWorks.Core.Mods;
using GlimmerWorks.Core.Mods.Resources;
using GlimmerWorks.Core.Vfs;
using GlimmerWorks.Core.Workers;
using GlimmerWorks.Core.Workers.Tasks;
using GlimmerWorks.Core.World;
using AppContext = GlimmerWorks.Core.Contexts.AppContext;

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

    private readonly AppContext _appContext;

    private readonly Dictionary<string, LoadedDimension> _dimensionDictionary = [];


    /// <summary>
    /// <para>Path</para>
    /// <para>存档的路径</para>
    /// </summary>
    public VirtualPath Path { get; }

    /// <summary>
    /// <para>Use the internal keyword in the constructor to prevent external creation of instances</para>
    /// <para>在构造函数使用internal关键字来禁止外部创建实例</para>
    /// </summary>
    /// <param name="appContext"></param>
    /// <param name="path"></param>
    /// <param name="archiveManifest"></param>
    internal Archive(AppContext appContext, VirtualPath path, ArchiveManifest archiveManifest)
    {
        _appContext = appContext;
        ArchiveManifest = archiveManifest;
        Path = path;
    }

    public VirtualPath GetDimensionFolder(string dimensionInstanceName)
    {
        return Path.Combine(Constant.DimensionFolderName, dimensionInstanceName);
    }


    /// <summary>
    /// <para>GetLoadedDimension</para>
    /// <para>获取加载的维度</para>
    /// </summary>
    /// <param name="dimensionInstanceName"></param>
    /// <returns></returns>
    public LoadedDimension? GetLoadedDimension(string dimensionInstanceName)
    {
        return _dimensionDictionary.GetValueOrDefault(dimensionInstanceName);
    }

    /// <summary>
    /// <para>LoadDimension</para>
    /// <para>加载维度</para>
    /// </summary>
    /// <param name="dimensionInstanceName"></param>
    /// <returns>
    ///<para>Whether loaded successfully</para>
    ///<para>是否加载成功</para>
    /// </returns>
    public LoadedDimension? LoadDimension(string dimensionInstanceName)
    {
        if (_dimensionDictionary.TryGetValue(dimensionInstanceName, out var value))
        {
            return value;
        }

        var dimensionFolder = GetDimensionFolder(dimensionInstanceName);
        if (!_appContext.VirtualFileSystem.DirectoryExists(dimensionFolder))
        {
            return null;
        }

        var dimensionManifestFile = dimensionFolder.Combine(Constant.DimensionManifestFileName);
        if (!_appContext.VirtualFileSystem.FileExists(dimensionManifestFile))
        {
            return null;
        }

        var dimensionManifest =
            _appContext.VirtualFileSystem.ReadMemoryPack<DimensionManifest>(dimensionManifestFile);
        if (dimensionManifest == null)
        {
            return null;
        }

        var dimensionResourceRef = dimensionManifest.DimensionResourceRef;
        if (dimensionResourceRef == null)
        {
            return null;
        }

        var dimensionResource = _appContext.DataRepository.Get<DimensionResource>(dimensionResourceRef);
        if (dimensionResource == null)
        {
            return null;
        }

        var loadedDimension = new LoadedDimension(_appContext.DataRepository, dimensionManifest, dimensionResource);
        _dimensionDictionary[dimensionInstanceName] = loadedDimension;
        return loadedDimension;
    }

    /// <summary>
    /// <para>List all dimensional instances on the disk</para>
    /// <para>列出磁盘上的所有维度实例</para>
    /// </summary>
    /// <param name="dimensionInstanceNames"></param>
    public void ListDimensionsFromDisk(List<string> dimensionInstanceNames)
    {
        dimensionInstanceNames.Clear();
        var dimensionFolder = Path.Combine(Constant.DimensionFolderName);
        var fileEntries = _appContext.VirtualFileSystem.List(dimensionFolder);
        if (fileEntries == null)
        {
            return;
        }

        foreach (var fileEntry in fileEntries)
        {
            if (!fileEntry.IsDirectory)
            {
                continue;
            }

            var folderPath = fileEntry.Path;
            if (folderPath == null)
            {
                continue;
            }

            if (_appContext.VirtualFileSystem.FileExists(folderPath.Combine(Constant.DimensionManifestFileName)))
            {
                var name = fileEntry.Name;
                if (!string.IsNullOrEmpty(name))
                {
                    //Folder name
                    //文件夹名
                    dimensionInstanceNames.Add(name);
                }
            }
        }
    }

    /// <summary>
    /// <para>ListLoadedDimensions</para>
    /// <para>列出已加载的维度</para>
    /// </summary>
    /// <param name="loadedDimensions"></param>
    public void ListLoadedDimensions(List<LoadedDimension> loadedDimensions)
    {
        loadedDimensions.Clear();
        loadedDimensions.AddRange(_dimensionDictionary.Select(keyValuePair => keyValuePair.Value));
    }

    /// <summary>
    /// <para>CreateDimension</para>
    /// <para>创建维度</para>
    /// </summary>
    /// <param name="dimensionResource"></param>
    /// <returns></returns>
    public LoadedDimension? CreateDimension(DimensionResource dimensionResource)
    {
        var dimensionResourceRef = dimensionResource.ToResourceRef();
        if (dimensionResourceRef == null)
        {
            return null;
        }

        var dimensionManifest = new DimensionManifest
        {
            DimensionResourceRef = dimensionResourceRef
        };
        var loadedDimension = new LoadedDimension(_appContext.DataRepository, dimensionManifest, dimensionResource);
        _dimensionDictionary[dimensionManifest.Uuid] = loadedDimension;
        return loadedDimension;
    }

    /// <summary>
    /// <para>PushSaveAllTask</para>
    /// <para>把存档所有的东西全保存</para>
    /// </summary>
    /// <returns></returns>
    public BackgroundTask? PushSaveAllTask()
    {
        var scheduler =
            _appContext.BackgroundTaskWorker.BackgroundTaskScheduler;
        if (scheduler == null)
        {
            return null;
        }

        var saveDimensionTask = new SaveAllTask(_appContext, this);
        scheduler.AddTask(saveDimensionTask);
        return saveDimensionTask;
    }

    /// <summary>
    /// <para>SaveDimension</para>
    /// <para>保存维度</para>
    /// </summary>
    /// <param name="dimensionInstanceName"></param>
    public BackgroundTask? PushSaveDimensionTask(string dimensionInstanceName)
    {
        var scheduler =
            _appContext.BackgroundTaskWorker.BackgroundTaskScheduler;
        if (scheduler == null)
        {
            return null;
        }

        var saveDimensionTask = new SaveDimensionTask(_appContext, this, dimensionInstanceName);
        scheduler.AddTask(saveDimensionTask);
        return saveDimensionTask;
    }
}
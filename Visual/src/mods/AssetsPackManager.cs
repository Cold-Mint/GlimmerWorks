using System.Reflection;
using GlimmerWorks.Shared;
using GlimmerWorks.Shared.Log;
using GlimmerWorks.Shared.Mods.Packs;
using GlimmerWorks.Shared.Vfs;
using GlimmerWorks.Visual.Attributes;

namespace GlimmerWorks.Visual.Mods;

/// <summary>
/// <para>AssetsPackManager</para>
/// <para>资源包管理器</para>
/// </summary>
public class AssetsPackManager(VirtualFileSystem virtualFileSystem, DataRepository dataRepository)
    : PackManager<AssetsPack>(virtualFileSystem, dataRepository), IComparer<AssetsPack>
{
    /// <summary>
    /// <para>The list of reading orders for the resource packages (with "string" being AssetsPack.Manifest.id)</para>
    /// <para>资源包的读取顺序（string为AssetsPack.Manifest.id）的列表</para>
    /// </summary>
    /// <remarks>
    ///<para>For example: When searching for a certain resource, the search will start from the top of the list and proceed downwards. If the resource package at the top returns the corresponding resource, then the bottom part will not be read. If no resource is found at either the top or the bottom, then it will return that the resource is not found.</para>
    ///<para>例如：当查找某个资源时，会从列表的顶部向底部查找，如果上面的资源包返回了对应的资源，那么就不在读取底部的，如果都没读到那么返回找不到资源</para>
    /// </remarks>
    public List<string> Order { get; set; } = new();

    /// <summary>
    /// <para>_assetsParser</para>
    /// <para>资产解析器</para>
    /// </summary>
    private readonly Dictionary<string, object> _assetsParserDictionary = new();

    private readonly Lock _assetLock = new();
    private readonly VirtualFileSystem _virtualFileSystem = virtualFileSystem;
    private readonly DataRepository _dataRepository = dataRepository;


    /// <summary>
    /// <para>ScanAssetsPaster</para>
    /// <para>扫描资源解析器</para>
    /// </summary>
    public void ScanAssetsPaster()
    {
        var assetsParsers = new Dictionary<string, object>();
        var assembly = Assembly.GetExecutingAssembly();
        foreach (var type in assembly.GetTypes())
        {
            if (type.IsAbstract || type.IsInterface)
            {
                continue;
            }

            var attr = type.GetCustomAttribute<AssetsPasterAttribute>();
            if (attr is null)
            {
                continue;
            }

            var assetsParser = Activator.CreateInstance(type);
            if (assetsParser == null)
            {
                continue;
            }

            if (!assetsParsers.TryAdd(attr.ResourceType, assetsParser))
            {
                LogCat.Error(
                    $"AssetsPackManager has the same resourceType: {attr.ResourceType}, type: {type.FullName ?? type.Name}");
                continue;
            }

            LogCat.Info($"Register assetsParser: {attr.ResourceType}");
        }

        lock (_assetLock)
        {
            _assetsParserDictionary.Clear();
            foreach (var (resourceType, assetsParser) in assetsParsers)
            {
                _assetsParserDictionary[resourceType] = assetsParser;
            }
        }
    }

    // protected override bool ExtraCheckManifest(PackManifest packManifest, VirtualPath manifestPath,
    //     Action<PackMessage> onMessage)
    // {
    //     if (packManifest.ResPack)
    //     {
    //         return true;
    //     }
    //
    //     onMessage.Invoke(new PackMessage(
    //         "Please add \"res_pack = true\" in the file. To solve this error.")
    //     {
    //         Path = manifestPath,
    //         Level = LogLevels.Error
    //     });
    //     return false;
    // }

    // private static T? TryLoadAssets<T>(GameAppContext appContext, string resourceType,
    //     VirtualPath assetsPath, string assetsPackId,
    //     BaseAssetsParser<T> parser)
    // {
    //     if (!appContext.VirtualFileSystem.FileExists(assetsPath))
    //     {
    //         return default;
    //     }
    //
    //     if (parser.EnableFileCache())
    //     {
    //         var cacheEntry =
    //             appContext.CacheManager.GetCacheIfAvailable(appContext, resourceType,
    //                 assetsPath);
    //         var cacheData = cacheEntry?.Data;
    //         if (cacheData != null)
    //         {
    //             var assetObj = MemoryPackSerializer.Deserialize<T>(cacheData);
    //             if (!Equals(assetObj, default(T)))
    //             {
    //                 //Success: Data has been recovered from the cache.
    //                 //成功从缓存中恢复。
    //                 return assetObj;
    //             }
    //         }
    //     }
    //
    //     var fileEntry = appContext.VirtualFileSystem.GetFileEntry(assetsPath);
    //     if (fileEntry == null)
    //     {
    //         return default;
    //     }
    //
    //     var asset = parser.Parser(appContext, fileEntry, assetsPackId);
    //     if (Equals(asset, default(T)))
    //     {
    //         return default;
    //     }
    //
    //     if (parser.EnableFileCache())
    //     {
    //         appContext.CacheManager.MakeCache(appContext, resourceType, assetsPath,
    //             MemoryPackSerializer.Serialize(asset), assetsPackId);
    //     }
    //
    //     return asset;
    // }
    //
    // public AssetResult<T> FindAsset<T>(GameAppContext appContext, ResourceRef resourceRef)
    // {
    //     // Materials are loaded by the render thread (tile drawing) and by the tick
    //     // thread (tile light resolution). The asset cache manifest is a shared file,
    //     // so asset loading must be serialized across threads.
    //     // 材质会被渲染线程（瓦片绘制）与 Tick 线程（瓦片光照解析）同时加载；资产缓存
    //     // 清单是共享文件，因此资产加载需要跨线程串行化。
    //     lock (_assetLock)
    //     {
    //         var result = new AssetResult<T>();
    //         if (string.IsNullOrEmpty(resourceRef.RequesterPackId) || string.IsNullOrEmpty(resourceRef.ResourceId) ||
    //             string.IsNullOrEmpty(resourceRef.ResourceType))
    //         {
    //             return result;
    //         }
    //
    //         var filePath = resourceRef.ResourceId.SplitPath();
    //         if (_assetsParserDictionary.TryGetValue(resourceRef.ResourceType, out var parser))
    //         {
    //             var typedAssetsParser = parser as BaseAssetsParser<T>;
    //             if (typedAssetsParser == null)
    //             {
    //                 return result;
    //             }
    //
    //             filePath[^1] += "." + typedAssetsParser.GetFileTypeName();
    //             foreach (var assetsPack in GetPacks(comparer: this))
    //             {
    //                 var assetsPath =
    //                     assetsPack.GetAssetsPath([
    //                         typedAssetsParser.GetFolderName(), resourceRef.TargetPackId, .. filePath
    //                     ]);
    //                 var assets = TryLoadAssets(appContext, resourceRef.ResourceType, assetsPath, assetsPack.Manifest.Id,
    //                     typedAssetsParser);
    //                 if (Equals(assets, default(T)))
    //                 {
    //                     continue;
    //                 }
    //
    //                 result.Result = assets;
    //                 return result;
    //             }
    //         }
    //
    //         return result;
    //     }
    // }


    public int Compare(AssetsPack? x, AssetsPack? y)
    {
        if (ReferenceEquals(x, y))
        {
            return 0;
        }

        if (x is null)
        {
            return 1;
        }

        if (y is null)
        {
            return 1;
        }

        // // Read-only (built-in) packs are the fallback layer, so user packs are searched first
        // // and can override built-in assets.
        // // 只读（内置）包作为兜底层，因此优先搜索用户包，使用户包可以覆盖内置资产。
        // if (x.IsReadOnly != y.IsReadOnly)
        // {
        //     return x.IsReadOnly ? 1 : -1;
        // }

        var ix = Order.IndexOf(x.Manifest.Id);
        var iy = Order.IndexOf(y.Manifest.Id);
        if (ix < 0)
        {
            ix = int.MaxValue;
        }

        if (iy < 0)
        {
            iy = int.MaxValue;
        }

        return ix.CompareTo(iy);
    }

    protected override AssetsPack CreatePack(VirtualPath packRootPath, PackManifest manifest)
    {
        return new AssetsPack(_virtualFileSystem, _dataRepository, packRootPath, manifest);
    }
}
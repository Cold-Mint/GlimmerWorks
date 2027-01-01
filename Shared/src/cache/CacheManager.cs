using Blake3;
using GlimmerWorks.Shared.Extensions;
using GlimmerWorks.Shared.Vfs;

namespace GlimmerWorks.Shared.Cache;

/// <summary>
/// <para>CacheManager</para>
/// <para>缓存管理器</para>
/// </summary>
public class CacheManager
{
    public string? CachePath { get; set; }
    public VirtualFileSystem? VirtualFileSystem { get; set; }

    /// <summary>
    /// <para>CacheCode</para>
    /// <para>缓存系统的版本</para>
    /// </summary>
    /// <remarks>
    ///<para>Modifying the version number will cause the old cache to become invalid.</para>
    ///<para>修改版本号会让旧缓存失效。</para>
    /// </remarks>
    private const long CacheCode = 1;

    private CacheManifest _manifest = new()
    {
        CacheCode = CacheCode
    };

    /// <summary>
    /// <para>Read the list file stored in the cache</para>
    /// <para>读取缓存的清单文件</para>
    /// </summary>
    public bool ReadCacheManifest()
    {
        var virtualPath = GetCacheManifestPath();
        if (virtualPath == null || VirtualFileSystem == null)
        {
            return false;
        }

        var fileEntry = VirtualFileSystem.GetFileEntry(virtualPath);
        if (fileEntry == null || fileEntry.IsDirectory || !fileEntry.Exists)
        {
            return false;
        }

        var cacheManifest = VirtualFileSystem.ReadMemoryPack<CacheManifest>(virtualPath);
        if (cacheManifest is not { CacheCode: CacheCode })
        {
            return false;
        }

        _manifest = cacheManifest;
        return true;
    }

    /// <summary>
    /// <para>GetCacheIfAvailable</para>
    /// <para>获取缓存</para>
    /// </summary>
    /// <param name="cacheType"></param>
    /// <param name="path"></param>
    /// <returns>
    ///<para>If the cache is unavailable, return null.</para>
    ///<para>如果缓存不可用返回null。</para>
    /// </returns>
    public CacheEntry? GetCacheIfAvailable(string cacheType,
        VirtualPath path)
    {
        if (VirtualFileSystem == null)
        {
            return null;
        }

        var cacheEntry = ReadCacheEntry(cacheType, path);
        if (cacheEntry == null)
        {
            return null;
        }

        var fileEntry = VirtualFileSystem.GetFileEntry(path);
        if (fileEntry == null || fileEntry.IsDirectory || !fileEntry.Exists)
        {
            return null;
        }

        // Fast path: timestamp and size are unchanged, so the content is treated as unchanged.
        // 快速路径：修改时间和大小都没变，认为内容未变化。
        if (cacheEntry.Size is not null &&
            cacheEntry.Size == fileEntry.Size &&
            cacheEntry.LastWriteTimeUtc == fileEntry.LastWriteTimeUtc)
        {
            return cacheEntry;
        }

        // Slow path: metadata changed, compare the content hash to avoid invalidating on touch/copy.
        // 慢速路径：元数据变了，再比对内容哈希，避免仅仅 touch 或复制文件就失效。
        var bytes = VirtualFileSystem.ReadAllBytes(path);
        if (bytes == null)
        {
            return null;
        }

        var hash = Hasher.Hash(bytes);
        if (hash.AsSpan().SequenceEqual(cacheEntry.Blake3))
        {
            return cacheEntry;
        }

        return null;
    }

    /// <summary>
    /// <para>MakeCache</para>
    /// <para>为某个文件建立缓存</para>
    /// </summary>
    /// <param name="cacheType"></param>
    /// <param name="path"></param>
    /// <param name="data"></param>
    /// <param name="assetsPackId"></param>
    /// <returns></returns>
    public void MakeCache(string cacheType,
        VirtualPath path, byte[] data, string assetsPackId)
    {
        if (VirtualFileSystem == null || _manifest.PathToId.ContainsKey(path.Path))
        {
            return;
        }

        var fileEntry = VirtualFileSystem.GetFileEntry(path);
        if (fileEntry == null || fileEntry.IsDirectory || !fileEntry.Exists)
        {
            return;
        }

        var bytes = VirtualFileSystem.ReadAllBytes(path);
        if (bytes == null)
        {
            return;
        }

        var hash = Hasher.Hash(bytes);
        var guid = Guid.NewGuid();
        var uuid = guid.ToString("N");
        var cacheEntry = new CacheEntry
        {
            LastWriteTimeUtc = fileEntry.LastWriteTimeUtc,
            Size = fileEntry.Size,
            Blake3 = [.. hash.AsSpan()],
            AssetsPackId = assetsPackId,
            Data = data
        };
        var virtualPath = GetCachePath(cacheType, uuid);
        if (virtualPath == null)
        {
            return;
        }

        var directoryName = virtualPath.GetDirectoryName();
        if (directoryName != null)
        {
            VirtualFileSystem.Mkdir(new VirtualPath(directoryName));
        }

        if (VirtualFileSystem.WriteMemoryPack(virtualPath, cacheEntry) && WriteCacheManifest())
        {
            _manifest.PathToId.Add(path.Path, uuid);
        }
    }

    /// <summary>
    /// <para>GetCachePath</para>
    /// <para>获取缓存路径</para>
    /// </summary>
    /// <param name="cacheType"></param>
    /// <param name="cacheKey"></param>
    /// <returns></returns>
    private VirtualPath? GetCachePath(string cacheType, string cacheKey)
    {
        if (string.IsNullOrEmpty(CachePath))
        {
            return null;
        }

        var typedCacheKey = $"{cacheKey}.cache";
        return new VirtualPath([
            .. CachePath.SplitPath(),
            cacheType, .. typedCacheKey.SplitPath()
        ]);
    }

    /// <summary>
    /// <para>WriteCacheManifest</para>
    /// <para>写入缓存清单文件</para>
    /// </summary>
    /// <returns></returns>
    private bool WriteCacheManifest()
    {
        var virtualPath = GetCacheManifestPath();
        if (virtualPath == null || VirtualFileSystem == null)
        {
            return false;
        }

        return VirtualFileSystem.WriteMemoryPack(virtualPath, _manifest);
    }

    /// <summary>
    /// <para>GetCacheManifestPath</para>
    /// <para>获取缓存的清单路径</para>
    /// </summary>
    /// <returns></returns>
    private VirtualPath? GetCacheManifestPath()
    {
        if (string.IsNullOrEmpty(CachePath))
        {
            return null;
        }

        return new VirtualPath([.. CachePath.SplitPath(), SharedConstant.CacheManifestFileName]);
    }

    /// <summary>
    /// <para>GetCacheEntry</para>
    /// <para>获取缓存实体</para>
    /// </summary>
    /// <param name="cacheType"></param>
    /// <param name="path"></param>
    /// <returns></returns>
    private CacheEntry? ReadCacheEntry(string cacheType,
        VirtualPath path)
    {
        if (VirtualFileSystem == null)
        {
            return null;
        }

        if (!_manifest.PathToId.TryGetValue(path.Path, out var uuid))
        {
            return null;
        }

        var virtualPath = GetCachePath(cacheType,
            uuid);
        return virtualPath == null ? null : VirtualFileSystem.ReadMemoryPack<CacheEntry>(virtualPath);
    }
}
using GlimmerWorks.Shared;
using GlimmerWorks.Shared.Mods.Packs;
using GlimmerWorks.Shared.Vfs;

namespace GlimmerWorks.Visual.Mods;

public class AssetsPack(
    VirtualFileSystem virtualFileSystem,
    DataRepository dataRepository,
    VirtualPath packRootPath,
    PackManifest manifest)
    : BasePack(virtualFileSystem, dataRepository, packRootPath, manifest)
{
    private readonly VirtualPath _packRootPath = packRootPath;

    protected override bool ShouldScanFiles()
    {
        return false;
    }

    /// <summary>
    /// <para>GetAssetsPath</para>
    /// <para>获取资产的路径</para>
    /// </summary>
    /// <param name="paths"></param>
    /// <returns></returns>
    public VirtualPath GetAssetsPath(params string[] paths)
    {
        return _packRootPath.Combine(paths);
    }
}
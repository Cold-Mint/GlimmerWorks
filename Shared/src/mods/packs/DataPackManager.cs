using GlimmerWorks.Shared.Vfs;

namespace GlimmerWorks.Shared.Mods.Packs;

/// <summary>
/// <para>DataPackManager</para>
/// <para>数据包管理器</para>
/// </summary>
/// <param name="virtualFileSystem"></param>
/// <param name="dataRepository"></param>
public class DataPackManager(
    VirtualFileSystem virtualFileSystem,
    DataRepository dataRepository) : PackManager<DataPack>(virtualFileSystem, dataRepository)
{
    private readonly VirtualFileSystem _virtualFileSystem = virtualFileSystem;
    private readonly DataRepository _dataRepository = dataRepository;

    protected override DataPack CreatePack(VirtualPath packRootPath, PackManifest manifest)
    {
        return new DataPack(_virtualFileSystem, _dataRepository, packRootPath, manifest);
    }
}
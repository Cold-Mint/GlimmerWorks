using GlimmerWorks.Shared.Vfs;
using AppContext = GlimmerWorks.Core.Contexts.AppContext;

namespace GlimmerWorks.Core.Mods.Packs;

/// <summary>
/// <para>DataPackManager</para>
/// <para>数据包管理器</para>
/// </summary>
/// <param name="appContext"></param>
public class DataPackManager(AppContext appContext) : PackManager<DataPack>(appContext)
{
    private readonly AppContext _appContext = appContext;

    protected override DataPack CreatePack(VirtualPath packRootPath, PackManifest manifest)
    {
        return new DataPack(_appContext, packRootPath, manifest);
    }
}
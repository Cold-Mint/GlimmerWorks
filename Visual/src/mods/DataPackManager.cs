using GlimmerWorks.Shared.Mods.Packs;
using GlimmerWorks.Shared.Vfs;

namespace GlimmerWorks.Visual.Mods;

/// <summary>
/// <para>DataPackLoader</para>
/// <para>数据包加载器</para>
/// </summary>
public class DataPackManager(GameContext gameContext)
    : PackManager<LocalDataPack>(gameContext.VirtualFileSystem, gameContext.DataRepository)
{
    // protected override bool ExtraCheckManifest(PackManifest packManifest, VirtualPath manifestPath,
    //     Action<PackMessage> onMessage)
    // {
    //     if (packManifest.ResPack)
    //     {
    //         onMessage.Invoke(new PackMessage(
    //             "Please set \"res_pack = false\" in the file. To solve this error.")
    //         {
    //             Path = manifestPath,
    //             Level = LogLevels.Error
    //         });
    //         return false;
    //     }
    //
    //     return true;
    // }
    protected override LocalDataPack CreatePack(VirtualPath packRootPath, PackManifest manifest)
    {
        return new LocalDataPack(gameContext, packRootPath, manifest);
    }
}
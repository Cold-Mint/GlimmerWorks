using GlimmerWorks.Core.Extensions;
using GlimmerWorks.Core.Vfs;

namespace GlimmerWorks.Core.Saves;

/// <summary>
/// <para>Saves</para>
/// <para>存档</para>
/// </summary>
/// <param name="appContext"></param>
/// <param name="saveManifest"></param>
public sealed class Saves(AppContext appContext, SaveManifest saveManifest)
{
    public const string SaveManifestFileName = "manifest.bin";

    public SaveManifest SaveManifest => saveManifest;

    /// <summary>
    /// <para>Save</para>
    /// <para>保存存档</para>
    /// </summary>
    public bool Save()
    {
        var virtualPath = new VirtualPath(appContext.Config.SavePath.SplitPath()).Combine(saveManifest.UUID);
        if (!appContext.VirtualFileSystem.Mkdir(virtualPath))
        {
            return false;
        }

        appContext.VirtualFileSystem.WriteMemoryPack(virtualPath.Combine(SaveManifestFileName), SaveManifest);
        return true;
    }
}
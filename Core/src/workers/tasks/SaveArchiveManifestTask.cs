using AppContext = GlimmerWorks.Core.Contexts.AppContext;

namespace GlimmerWorks.Core.Workers.Tasks;

/// <summary>
/// <para>SaveArchiveManifestTask</para>
/// <para>保存存档的清单文件</para>
/// </summary>
/// <param name="appContext"></param>
/// <param name="archive"></param>
public class SaveArchiveManifestTask(AppContext appContext, Archive.Archive archive) : BackgroundTask
{
    public override bool Execute()
    {
        var virtualPath = archive.Path;
        if (!appContext.VirtualFileSystem.Mkdir(virtualPath))
        {
            return false;
        }

        return appContext.VirtualFileSystem.WriteMemoryPack(virtualPath.Combine(Constant.ArchiveManifestFileName),
            archive.ArchiveManifest);
    }
}
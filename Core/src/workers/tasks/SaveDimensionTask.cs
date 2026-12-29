using AppContext = GlimmerWorks.Core.Contexts.AppContext;

namespace GlimmerWorks.Core.Workers.Tasks;

/// <summary>
/// <para>SaveDimensionTask</para>
/// <para>保存维度任务</para>
/// </summary>
public class SaveDimensionTask(AppContext appContext, Archive.Archive archive, string dimensionInstanceName)
    : BackgroundTask
{
    public override int GetScore()
    {
        return Constant.BackgroundTaskScoreHigh;
    }

    public override bool Execute()
    {
        var loadedDimension = archive.GetLoadedDimension(dimensionInstanceName);
        if (loadedDimension == null)
        {
            return false;
        }

        var dimensionFolder = archive.GetDimensionFolder(dimensionInstanceName);
        var dimensionManifestFile = dimensionFolder.Combine(Constant.DimensionManifestFileName);
        if (!appContext.VirtualFileSystem.Mkdir(dimensionFolder))
        {
            return false;
        }

        return appContext.VirtualFileSystem.WriteMemoryPack(dimensionManifestFile, loadedDimension.DimensionManifest);
    }
}
using AppContext = GlimmerWorks.Core.Contexts.AppContext;

namespace GlimmerWorks.Core.Workers.tasks;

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

    public override void Execute()
    {
        var loadedDimension = archive.GetLoadedDimension(dimensionInstanceName);
        if (loadedDimension == null)
        {
            return;
        }

        var dimensionFolder = archive.GetDimensionFolder(dimensionInstanceName);
        var dimensionManifestFile = dimensionFolder.Combine(Constant.DimensionManifestFileName);
        appContext.VirtualFileSystem.WriteMemoryPack(dimensionManifestFile, loadedDimension.DimensionManifest);
    }
}
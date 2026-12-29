using GlimmerWorks.Core.World;
using AppContext = GlimmerWorks.Core.Contexts.AppContext;

namespace GlimmerWorks.Core.Workers.Tasks;

/// <summary>
/// <para>SaveAllTask</para>
/// <para>把整个存档保存</para>
/// </summary>
/// <param name="appContext"></param>
/// <param name="archive"></param>
public class SaveAllTask(AppContext appContext, Archive.Archive archive) : BackgroundTask
{
    private readonly List<LoadedDimension> _loadedDimensions = [];

    public override int GetScore()
    {
        return Constant.BackgroundTaskScoreHigh;
    }

    public override bool Execute()
    {
        var saveArchiveManifestTask = new SaveArchiveManifestTask(appContext, archive);
        saveArchiveManifestTask.Execute();
        //Save all loaded dimensions.
        //保存所有已加载的维度。
        archive.ListLoadedDimensions(_loadedDimensions);
        foreach (var loadedDimension in _loadedDimensions)
        {
            var saveDimensionTask =
                new SaveDimensionTask(appContext, archive, loadedDimension.DimensionManifest.Uuid);
            saveDimensionTask.Execute();
        }

        return true;
    }
}
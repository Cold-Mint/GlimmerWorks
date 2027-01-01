using GlimmerWorks.Core;
using GlimmerWorks.Core.Archive;
using GlimmerWorks.Core.Contexts;
using GlimmerWorks.Core.Mods.Resources;
using GlimmerWorks.Core.Workers;
using GlimmerWorks.Core.World;
using GlimmerWorks.Shared.Extensions;
using GlimmerWorks.Shared.Vfs;
using Xunit;
using AppContext = GlimmerWorks.Core.Contexts.AppContext;

namespace GlimmerWorks.CoreTests.Units;

/// <summary>
/// <para>Loaded dimension tests</para>
/// <para>已加载维度测试</para>
/// </summary>
public class LoadedDimensionTest
{
    /// <summary>
    /// <para>Creating a dimension should return a loaded dimension registered in the archive</para>
    /// <para>创建维度应返回一个已注册到存档中的已加载维度</para>
    /// </summary>
    [Fact]
    public async Task CreateDimensionReturnsLoadedDimension()
    {
        var (_, archive, loadedDimension) = await CreateLoadedDimensionAsync();
        Assert.Same(loadedDimension, archive.GetLoadedDimension(loadedDimension.DimensionManifest.Uuid));
    }

    /// <summary>
    /// <para>Saving all should complete and create the archive and dimension manifest files</para>
    /// <para>保存全部应能完成，并生成存档清单文件和维度清单文件</para>
    /// </summary>
    [Fact]
    public async Task SaveAllTaskWritesManifestFiles()
    {
        var (appContext, archive, loadedDimension) = await CreateLoadedDimensionAsync();
        appContext.BackgroundTaskWorker.SetScheduler(new StandardBackgroundTaskScheduler());
        try
        {
            var saveDimensionTask = archive.PushSaveAllTask();
            Assert.NotNull(saveDimensionTask);
            var saveDimensionSource = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            saveDimensionTask.OnTaskStatusChanged += (_, args) =>
            {
                if (args == BackgroundTaskStatus.Completed)
                {
                    saveDimensionSource.TrySetResult(true);
                }
            };
            if (saveDimensionTask.TaskStatus == BackgroundTaskStatus.Completed)
            {
                saveDimensionSource.TrySetResult(true);
            }

            var result = await saveDimensionSource.Task.WaitAsync(TimeSpan.FromSeconds(3));
            Assert.True(result);
            //Check Manifest file
            //检查清单文件
            Assert.True(appContext.VirtualFileSystem.FileExists(
                new VirtualPath(appContext.Config.ArchivePath.SplitPath()).Combine(archive.ArchiveManifest.Uuid,
                    Constant.ArchiveManifestFileName)));
            //Checklist file for inspection dimensions
            //检查维度的清单文件
            Assert.True(appContext.VirtualFileSystem.FileExists(
                archive.GetDimensionFolder(loadedDimension.DimensionManifest.Uuid)
                    .Combine(Constant.DimensionManifestFileName)));
        }
        finally
        {
            appContext.BackgroundTaskWorker.Stop();
        }
    }

    /// <summary>
    /// <para>Create an application context, archive and loaded dimension for testing</para>
    /// <para>创建用于测试的应用上下文、存档和已加载维度</para>
    /// </summary>
    /// <returns></returns>
    private static async Task<(AppContext AppContext, Archive Archive, LoadedDimension LoadedDimension)>
        CreateLoadedDimensionAsync()
    {
        var appContext = new AppContext();
        await appContext.DataPackManager.ScanAndLoad(
            new VirtualPath(appContext.Config.DataPackPath.SplitPath()), readOnly: true);
        var dimensionResource =
            appContext.DataRepository.FirstOrDefaultResources<DimensionResource>(resource =>
                resource.AllowAsStarting);
        Assert.NotNull(dimensionResource);
        var archive = appContext.ArchiveManager.CreateArchive(new ArchiveManifest
        {
            WorldName = "test"
        });
        var worldContext = new WorldContext(appContext, archive);
        var loadedDimension = worldContext.Archive.CreateDimension(dimensionResource);
        Assert.NotNull(loadedDimension);
        return (appContext, archive, loadedDimension);
    }
}

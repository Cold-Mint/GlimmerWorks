using GlimmerWorks.Core;
using GlimmerWorks.Core.Archive;
using GlimmerWorks.Core.Workers;
using GlimmerWorks.Shared.Extensions;
using GlimmerWorks.Shared.Vfs;
using Xunit;
using AppContext = GlimmerWorks.Core.Contexts.AppContext;

namespace GlimmerWorks.CoreTests.Units;

public class ArchiveTests
{
    /// <summary>
    /// <para>The new archive list file should automatically be assigned a UUID.</para>
    /// <para>新的存档清单文件应该自动分配uuid。</para>
    /// </summary>
    [Fact]
    public void NewArchiveManifest_ShouldHaveUuid()
    {
        var manifest = new ArchiveManifest();
        Assert.False(string.IsNullOrWhiteSpace(manifest.Uuid));
    }

    /// <summary>
    /// <para>创建存档后，保存存档应该正确的生成文件</para>
    /// </summary>
    [Fact]
    public async Task LocalFileShouldAlsoBeCreated()
    {
        var appContext = new AppContext();
        var manifest = new ArchiveManifest
        {
            WorldName = "test"
        };
        appContext.BackgroundTaskWorker.SetScheduler(new StandardBackgroundTaskScheduler());
        var archive = appContext.ArchiveManager.CreateArchive(manifest);
        try
        {
            var backgroundTask = archive.PushSaveAllTask();
            Assert.NotNull(backgroundTask);
            var ticked = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            backgroundTask.OnTaskStatusChanged += (task, status) =>
            {
                if (status == BackgroundTaskStatus.Completed)
                {
                    ticked.TrySetResult(true);
                }
            };
            var result = await ticked.Task.WaitAsync(TimeSpan
                .FromSeconds(5));
            Assert.True(result);
            //Check Manifest file
            //检查清单文件
            Assert.True(appContext.VirtualFileSystem.FileExists(
                new VirtualPath(appContext.Config.ArchivePath.SplitPath()).Combine(archive.ArchiveManifest.Uuid,
                    Constant.ArchiveManifestFileName)));
        }
        finally
        {
            appContext.ArchiveManager.DeleteArchive(archive.ArchiveManifest.Uuid);
            appContext.BackgroundTaskWorker.Stop();
        }
    }
}
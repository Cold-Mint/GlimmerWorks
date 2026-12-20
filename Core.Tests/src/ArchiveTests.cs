using GlimmerWorks.Core.archive;
using GlimmerWorks.Core.Archive;
using GlimmerWorks.Core.Extensions;
using GlimmerWorks.Core.Vfs;
using Xunit;
using AppContext = GlimmerWorks.Core.Contexts.AppContext;

namespace GlimmerWorks.CoreTests;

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
    public void LocalFileShouldAlsoBeCreated()
    {
        var appContext = new AppContext();
        var manifest = new ArchiveManifest
        {
            Uuid = "test1",
            WorldName = "test"
        };
        var archive = appContext.ArchiveManager.CreateArchive(manifest);
        try
        {
            Assert.True(appContext.ArchiveManager.Save(archive.ArchiveManifest.Uuid));
            //Check Manifest file
            //检查清单文件
            Assert.True(appContext.VirtualFileSystem.FileExists(
                new VirtualPath(appContext.Config.ArchivePath.SplitPath()).Combine(archive.ArchiveManifest.Uuid,
                    ArchiveManager.ArchiveManifestFileName)));
        }
        finally
        {
            appContext.ArchiveManager.DeleteArchive(archive.ArchiveManifest.Uuid);
        }
    }
}
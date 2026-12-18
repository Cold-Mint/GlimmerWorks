using GlimmerWorks.Core.Extensions;
using GlimmerWorks.Core.Saves;
using GlimmerWorks.Core.Vfs;
using Xunit;

namespace GlimmerWorks.CoreTests.world.saves;

public class SavesTests
{
    /// <summary>
    /// <para>TestSave</para>
    /// <para>测试存档是否能生成</para>
    /// </summary>
    [Fact]
    public void TestSave()
    {
        var appContext = new Core.AppContext();
        var saveManifest = new SaveManifest
        {
            WorldName = "world",
            Version = 1
        };
        var atTicks = DateTime.UtcNow.Ticks;
        saveManifest.CreatedAtTicks = atTicks;
        saveManifest.UpdatedAtTicks = atTicks;
        var saves = appContext.SaveManager.CreateSaves(appContext, saveManifest);
        saves.Save();
        var saveDirectory = new VirtualPath(appContext.Config.SavePath.SplitPath()).Combine(saveManifest.UUID);
        var manifestPath = saveDirectory.Combine(Saves.SaveManifestFileName);
        try
        {
            Assert.True(saves.SaveManifest.UUID == saveManifest.UUID);
            Assert.True(appContext.VirtualFileSystem.FileExists(manifestPath));
            Assert.NotNull(appContext.VirtualFileSystem.ReadMemoryPack<SaveManifest>(manifestPath));
        }
        finally
        {
            appContext.VirtualFileSystem.Delete(saveDirectory);
        }
    }

    /// <summary>
    /// <para>After an save is created, is the quantity updated?</para>
    /// <para>当创建一个存档后，数量是否更新</para>
    /// </summary>
    [Fact]
    public void SaveCountUpdated()
    {
        var appContext = new Core.AppContext();
        var saveManifest = new SaveManifest
        {
            WorldName = "world",
            Version = 1
        };
        var atTicks = DateTime.UtcNow.Ticks;
        saveManifest.CreatedAtTicks = atTicks;
        saveManifest.UpdatedAtTicks = atTicks;
        appContext.SaveManager.CreateSaves(appContext, saveManifest);
        appContext.SaveManager.CreateSaves(appContext, saveManifest);
        Assert.Equal(2, appContext.SaveManager.Count);
    }
}
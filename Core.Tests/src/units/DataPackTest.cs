using GlimmerWorks.Core.Extensions;
using GlimmerWorks.Core.Mods.Resources;
using GlimmerWorks.Core.Vfs;
using Xunit;
using AppContext = GlimmerWorks.Core.Contexts.AppContext;

namespace GlimmerWorks.CoreTests.Units;

public class DataPackTest
{
    /// <summary>
    /// <para>ContainsAtLeastOneCoreDataPackage</para>
    /// <para>确保至少得有一个数据包</para>
    /// </summary>
    [Fact]
    public async Task ContainsAtLeastOneCoreDataPackage()
    {
        var appContext = new AppContext();
        var count = await appContext.DataPackManager.ScanAndLoad(
            new VirtualPath(appContext.Config.BuiltInDataPackPath.SplitPath()), readOnly: true);
        Assert.True(count > 0);
    }

    /// <summary>
    /// <para>All built-in data packages must be read-only</para>
    /// <para>所有的内置数据包都必须是只读的</para>
    /// </summary>
    [Fact]
    public async Task AllBuiltInDataPackagesMustBeReadOnly()
    {
        var appContext = new AppContext();
        await appContext.DataPackManager.ScanAndLoad(
            new VirtualPath(appContext.Config.BuiltInDataPackPath.SplitPath()), readOnly: true);
        var dataPacks = appContext.DataPackManager.GetPacks();
        foreach (var dataPack in dataPacks)
        {
            Assert.True(appContext.DataPackManager.IsReadOnlyPack(dataPack.Manifest.Id));
        }
    }

    /// <summary>
    /// <para>At least load an unbreakable tile from the built-in data package</para>
    /// <para>至少从内置数据包加载一个不可破坏的瓦片</para>
    /// </summary>
    [Fact]
    public async Task ContainsAtLeastOneTileResource()
    {
        var appContext = new AppContext();
        await appContext.DataPackManager.ScanAndLoad(
            new VirtualPath(appContext.Config.BuiltInDataPackPath.SplitPath()), readOnly: true);
        Assert.NotNull(
            appContext.DataRepository.FirstOrDefaultResources<TileResource>(resource =>
                resource.Hardness <= 0));
    }

    /// <summary>
    /// <para>ContainsAtLeastOneDataPackage</para>
    /// <para>至少包含一个数据包</para>
    /// </summary>
    [Fact]
    public async Task ContainsAtLeastOneDataPackage()
    {
        var appContext = new AppContext();
        var count = await appContext.DataPackManager.ScanAndLoad(
            new VirtualPath(appContext.Config.DataPackPath.SplitPath()));
        Assert.True(count > 0);
    }

    /// <summary>
    /// <para>ContainsAtLeastOneDimensionResource</para>
    /// <para>至少包含一个初始维度</para>
    /// </summary>
    [Fact]
    public async Task ContainsAtLeastOneDimensionResource()
    {
        var appContext = new AppContext();
        await appContext.DataPackManager.ScanAndLoad(
            new VirtualPath(appContext.Config.DataPackPath.SplitPath()));
        Assert.NotNull(
            appContext.DataRepository.FirstOrDefaultResources<DimensionResource>(resource =>
                resource.AllowAsStarting));
    }
    
    
}
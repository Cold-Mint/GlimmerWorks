using GlimmerWorks.Core.Mods.Resources;
using GlimmerWorks.Shared.Extensions;
using GlimmerWorks.Shared.Vfs;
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
        var (_, count) = await CreateLoadedAppContextAsync(builtIn: true, readOnly: true);
        Assert.True(count > 0);
    }

    /// <summary>
    /// <para>All built-in data packages must be read-only</para>
    /// <para>所有的内置数据包都必须是只读的</para>
    /// </summary>
    [Fact]
    public async Task AllBuiltInDataPackagesMustBeReadOnly()
    {
        var (appContext, _) = await CreateLoadedAppContextAsync(builtIn: true, readOnly: true);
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
        var (appContext, _) = await CreateLoadedAppContextAsync(builtIn: true, readOnly: true);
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
        var (_, count) = await CreateLoadedAppContextAsync(builtIn: false);
        Assert.True(count > 0);
    }

    /// <summary>
    /// <para>ContainsAtLeastOneDimensionResource</para>
    /// <para>至少包含一个初始维度</para>
    /// </summary>
    [Fact]
    public async Task ContainsAtLeastOneDimensionResource()
    {
        var (appContext, _) = await CreateLoadedAppContextAsync(builtIn: false);
        Assert.NotNull(
            appContext.DataRepository.FirstOrDefaultResources<DimensionResource>(resource =>
                resource.AllowAsStarting));
    }

    /// <summary>
    /// <para>Create an application context and load the specified data packs</para>
    /// <para>创建应用上下文并加载指定的数据包</para>
    /// </summary>
    /// <param name="builtIn"></param>
    /// <param name="readOnly"></param>
    /// <returns></returns>
    private static async Task<(AppContext AppContext, int Count)> CreateLoadedAppContextAsync(
        bool builtIn,
        bool readOnly = false)
    {
        var appContext = new AppContext();
        var dataPackPath = builtIn
            ? appContext.Config.BuiltInDataPackPath
            : appContext.Config.DataPackPath;
        var count = await appContext.DataPackManager.ScanAndLoad(
            new VirtualPath(dataPackPath.SplitPath()), readOnly: readOnly);
        return (appContext, count);
    }
}

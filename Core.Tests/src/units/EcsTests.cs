using GlimmerWorks.Core.Archive;
using GlimmerWorks.Core.Contexts;
using GlimmerWorks.Core.Mods.Resources;
using GlimmerWorks.Core.Tick;
using GlimmerWorks.Core.World;
using GlimmerWorks.Core.World.Ecs.components;
using GlimmerWorks.CoreTests.TestDoubles;
using GlimmerWorks.Shared.Extensions;
using GlimmerWorks.Shared.Vfs;
using Xunit;
using AppContext = GlimmerWorks.Core.Contexts.AppContext;

namespace GlimmerWorks.CoreTests.Units;

/// <summary>
/// <para>EcsTests</para>
/// <para>ECS测试</para>
/// </summary>
public class EcsTests
{
    /// <summary>
    /// <para>Adding and removing test components</para>
    /// <para>测试组件的增加和删除</para>
    /// </summary>
    [Fact]
    public async Task AddAndRemoveComponents()
    {
        var worldContext = await CreateWorldContextAsync();
        var loadedDimension = CreateLoadedDimension(worldContext);
        var entity = loadedDimension.EntityManager.CreateEntity();
        ref var positionComponent = ref loadedDimension.EntityManager.AddComponent<PositionComponent>(entity);
        positionComponent = new PositionComponent { Position = new(1, 2) };
        Assert.Equal(1, loadedDimension.EntityManager.CountComponents(typeof(PositionComponent)));
        var storedPosition = loadedDimension.EntityManager.GetComponent<PositionComponent>(entity);
        Assert.Equal(1, storedPosition.Position.X);
        Assert.Equal(2, storedPosition.Position.Y);
        Assert.Equal(1, loadedDimension.EntityManager.CountComponents(typeof(PositionComponent)));
        loadedDimension.EntityManager.RemoveComponent<PositionComponent>(entity);
        Assert.Equal(0, loadedDimension.EntityManager.CountComponents(typeof(PositionComponent)));
        loadedDimension.EntityManager.DestroyEntity(entity);
        Assert.Throws<InvalidOperationException>(() =>
            loadedDimension.EntityManager.AddComponent<PositionComponent>(entity));
        Assert.Throws<InvalidOperationException>(() =>
            loadedDimension.EntityManager.RemoveComponent<PositionComponent>(entity));
    }

    /// <summary>
    /// <para>When all test components are in place, does its Tick method work properly?</para>
    /// <para>测试组件齐全时，其Tick方法是否工作正常</para>
    /// </summary>
    [Fact]
    public async Task SystemCanRun()
    {
        var worldContext = await CreateWorldContextAsync();
        var ticked = StartGameTick(worldContext.AppContext);
        var loadedDimension = CreateLoadedDimension(worldContext);
        var entity = loadedDimension.EntityManager.CreateEntity();
        ref var positionComponent = ref loadedDimension.EntityManager.AddComponent<PositionComponent>(entity);
        positionComponent.Position = positionComponent.Position with { X = 10 };
        try
        {
            await ticked.WaitAsync(TimeSpan
                .FromSeconds(5));
            var positionComponent2 = loadedDimension.EntityManager.GetComponent<PositionComponent>(entity);
            Assert.True(worldContext.SystemScheduler.Activate<TestMoveSystem>());
            Assert.True(positionComponent2.Position.X > 10);
        }
        finally
        {
            worldContext.AppContext.GameTick.Stop();
        }
    }

    /// <summary>
    /// <para>When components are missing, the system cannot run.</para>
    /// <para>当缺少组件时，系统不能运行。</para>
    /// </summary>
    [Fact]
    public async Task ComponentMissingSystemCannotRun()
    {
        var worldContext = await CreateWorldContextAsync();
        var ticked = StartGameTick(worldContext.AppContext);
        CreateLoadedDimension(worldContext);
        try
        {
            await ticked.WaitAsync(TimeSpan
                .FromSeconds(5));
            Assert.False(worldContext.SystemScheduler.Activate<TestMoveSystem>());
        }
        finally
        {
            worldContext.AppContext.GameTick.Stop();
        }
    }

    /// <summary>
    /// <para>Test whether the system can be activated when two components are met</para>
    /// <para>测试当满足两个组件，系统是否能激活</para>
    /// </summary>
    [Fact]
    public async Task ComponentMissingTwoSystemCannotRun()
    {
        var worldContext = await CreateWorldContextAsync();
        var ticked = StartGameTick(worldContext.AppContext);
        var loadedDimension = CreateLoadedDimension(worldContext);
        var entity = loadedDimension.EntityManager.CreateEntity();
        ref var positionComponent = ref loadedDimension.EntityManager.AddComponent<PositionComponent>(entity);
        loadedDimension.EntityManager.AddComponent<ChunkKeepAliveComponent>(entity);
        positionComponent.Position = positionComponent.Position with { X = 10 };
        try
        {
            await ticked.WaitAsync(TimeSpan
                .FromSeconds(5));
            Assert.True(worldContext.SystemScheduler.Activate<TestTwoComponentSystem>());
        }
        finally
        {
            worldContext.AppContext.GameTick.Stop();
        }
    }

    /// <summary>
    /// <para>Check the two dimensions; when one dimension successfully meets the conditions, the system should be activated</para>
    /// <para>检查两个维度，当有一个维度成功满足条件系统应该激活</para>
    /// </summary>
    [Fact]
    public async Task ComponentMissingTwoSystemCannotRunDimension()
    {
        var worldContext = await CreateWorldContextAsync();
        var ticked = StartGameTick(worldContext.AppContext);
        var primitiveDimension = CreateLoadedDimension(worldContext);
        var entity = primitiveDimension.EntityManager.CreateEntity();
        primitiveDimension.EntityManager.AddComponent<ChunkKeepAliveComponent>(entity);
        //Create a new dimension for a test
        //创建一个测试的新维度
        var primitiveDimension2 = CreateLoadedDimension(worldContext);
        var testEntity = primitiveDimension2.EntityManager.CreateEntity();
        primitiveDimension2.EntityManager.AddComponent<PositionComponent>(testEntity);
        primitiveDimension2.EntityManager.AddComponent<ChunkKeepAliveComponent>(testEntity);
        Assert.Throws<InvalidOperationException>(() =>
            primitiveDimension2.EntityManager.GetComponent<ChunkKeepAliveComponent>(entity));
        try
        {
            await ticked.WaitAsync(TimeSpan
                .FromSeconds(5));
            //After verifying that the test dimensions meet the system operating conditions, check whether the system is activated correctly.
            //检查测试维度满足系统运行条件后，系统是否正确激活。
            Assert.True(worldContext.SystemScheduler.Activate<TestTwoComponentSystem>());
            primitiveDimension2.EntityManager.RemoveComponent<PositionComponent>(testEntity);
        }
        finally
        {
            worldContext.AppContext.GameTick.Stop();
        }
    }

    /// <summary>
    /// <para>Create a world context with the data pack loaded</para>
    /// <para>创建已加载数据包的世界上下文</para>
    /// </summary>
    /// <returns></returns>
    private static async Task<WorldContext> CreateWorldContextAsync()
    {
        var appContext = new AppContext();
        await appContext.DataPackManager.ScanAndLoad(
            new VirtualPath(appContext.Config.DataPackPath.SplitPath()));
        var archiveManifest = new ArchiveManifest
        {
            WorldName = "test"
        };
        var archive = appContext.ArchiveManager.CreateArchive(archiveManifest);
        return new WorldContext(appContext, archive);
    }

    /// <summary>
    /// <para>Create a dimension from the first available dimension resource</para>
    /// <para>使用第一个可用维度资源创建维度</para>
    /// </summary>
    /// <param name="worldContext"></param>
    /// <returns></returns>
    private static LoadedDimension CreateLoadedDimension(WorldContext worldContext)
    {
        var dimensionResource =
            worldContext.AppContext.DataRepository.FirstOrDefaultResources<DimensionResource>();
        Assert.NotNull(dimensionResource);
        var loadedDimension = worldContext.Archive.CreateDimension(dimensionResource);
        Assert.NotNull(loadedDimension);
        return loadedDimension;
    }

    /// <summary>
    /// <para>Start the game tick and return a task that completes after more than three ticks</para>
    /// <para>启动游戏 Tick，并返回一个在超过三个 Tick 后完成的任务</para>
    /// </summary>
    /// <param name="appContext"></param>
    /// <returns></returns>
    private static Task<long> StartGameTick(AppContext appContext)
    {
        var ticked = new TaskCompletionSource<long>(TaskCreationOptions.RunContinuationsAsynchronously);
        appContext.GameTick.SetTickScheduler(new StandardTickScheduler());
        appContext.GameTick.OnTick += (_, currentTick) =>
        {
            if (currentTick > 3)
            {
                ticked.TrySetResult(currentTick);
            }
        };
        appContext.GameTick.Start();
        return ticked.Task;
    }
}
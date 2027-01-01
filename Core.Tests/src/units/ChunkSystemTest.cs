using GlimmerWorks.Core;
using GlimmerWorks.Core.Archive;
using GlimmerWorks.Core.Contexts;
using GlimmerWorks.Core.Math;
using GlimmerWorks.Core.Mods.Resources;
using GlimmerWorks.Core.World;
using GlimmerWorks.Core.World.Ecs.components;
using GlimmerWorks.CoreTests.TestDoubles;
using GlimmerWorks.Shared.Extensions;
using GlimmerWorks.Shared.Vfs;
using Xunit;
using AppContext = GlimmerWorks.Core.Contexts.AppContext;

namespace GlimmerWorks.CoreTests.Units;

/// <summary>
/// <para>Chunk system tests</para>
/// <para>区块系统测试</para>
/// </summary>
public class ChunkSystemTest
{
    /// <summary>
    /// <para>Chunk system should load chunks covered by the keep-alive rect offset by the entity position</para>
    /// <para>区块系统应加载由实体位置偏移后的保活矩形所覆盖的区块</para>
    /// </summary>
    [Fact]
    public async Task TickLoadsChunksCoveredByKeepAliveEntity()
    {
        var (appContext, loadedDimension) = await CreateLoadedDimensionAsync();
        var entity = loadedDimension.EntityManager.CreateEntity();
        ref var positionComponent = ref loadedDimension.EntityManager.AddComponent<PositionComponent>(entity);
        positionComponent.Position = new TileVector(Constant.ChunkEdgeTiles + 10, 10);
        ref var chunkKeepAliveComponent =
            ref loadedDimension.EntityManager.AddComponent<ChunkKeepAliveComponent>(entity);
        chunkKeepAliveComponent.Rect = new Rect(0, 0, 1, 1);

        await TickOnceAsync(appContext);

        var expectedChunk = new ChunkVertexVector(Constant.ChunkEdgeTiles, 0);
        var uncoveredChunk = new ChunkVertexVector(0, 0);
        Assert.True(loadedDimension.ChunkManager.ContainsChunk(expectedChunk));
        Assert.False(loadedDimension.ChunkManager.ContainsChunk(uncoveredChunk));
    }

    /// <summary>
    /// <para>Chunk system should cover all chunks overlapped by a keep-alive rect</para>
    /// <para>区块系统应覆盖保活矩形重叠的所有区块</para>
    /// </summary>
    [Fact]
    public async Task TickLoadsAllChunksOverlappedByKeepAliveRect()
    {
        var (appContext, loadedDimension) = await CreateLoadedDimensionAsync();
        var entity = loadedDimension.EntityManager.CreateEntity();
        loadedDimension.EntityManager.AddComponent<PositionComponent>(entity);
        ref var chunkKeepAliveComponent =
            ref loadedDimension.EntityManager.AddComponent<ChunkKeepAliveComponent>(entity);
        //The rect spans across the boundary between two horizontal chunks.
        //该矩形横跨两个水平相邻区块的边界。
        chunkKeepAliveComponent.Rect = new Rect(Constant.ChunkEdgeTiles - 1, 0, 2, 1);

        await TickOnceAsync(appContext);

        Assert.True(loadedDimension.ChunkManager.ContainsChunk(new ChunkVertexVector(0, 0)));
        Assert.True(loadedDimension.ChunkManager.ContainsChunk(new ChunkVertexVector(Constant.ChunkEdgeTiles, 0)));
        Assert.False(loadedDimension.ChunkManager.ContainsChunk(
            new ChunkVertexVector(Constant.ChunkEdgeTiles * 2, 0)));
    }

    /// <summary>
    /// <para>Chunk system should unload chunks that are no longer covered and load newly covered chunks</para>
    /// <para>区块系统应卸载不再覆盖的区块并加载新覆盖的区块</para>
    /// </summary>
    [Fact]
    public async Task TickReplacesChunksWhenEntityMoves()
    {
        var (appContext, loadedDimension) = await CreateLoadedDimensionAsync();
        var entity = loadedDimension.EntityManager.CreateEntity();
        ref var positionComponent = ref loadedDimension.EntityManager.AddComponent<PositionComponent>(entity);
        positionComponent.Position = new TileVector(10, 10);
        ref var chunkKeepAliveComponent =
            ref loadedDimension.EntityManager.AddComponent<ChunkKeepAliveComponent>(entity);
        chunkKeepAliveComponent.Rect = new Rect(0, 0, 1, 1);

        await TickOnceAsync(appContext);
        var oldChunk = new ChunkVertexVector(0, 0);
        var newChunk = new ChunkVertexVector(Constant.ChunkEdgeTiles, 0);
        Assert.True(loadedDimension.ChunkManager.ContainsChunk(oldChunk));
        Assert.False(loadedDimension.ChunkManager.ContainsChunk(newChunk));

        loadedDimension.EntityManager.GetComponent<PositionComponent>(entity).Position =
            new TileVector(Constant.ChunkEdgeTiles + 10, 10);

        await TickOnceAsync(appContext);
        Assert.False(loadedDimension.ChunkManager.ContainsChunk(oldChunk));
        Assert.True(loadedDimension.ChunkManager.ContainsChunk(newChunk));
    }

    /// <summary>
    /// <para>Chunk system should unload all chunks when no keep-alive entity remains</para>
    /// <para>当没有保活实体时区块系统应卸载所有区块</para>
    /// </summary>
    [Fact]
    public async Task TickUnloadsChunksWhenEntityIsDestroyed()
    {
        var (appContext, loadedDimension) = await CreateLoadedDimensionAsync();
        var entity = loadedDimension.EntityManager.CreateEntity();
        loadedDimension.EntityManager.AddComponent<PositionComponent>(entity);
        ref var chunkKeepAliveComponent =
            ref loadedDimension.EntityManager.AddComponent<ChunkKeepAliveComponent>(entity);
        chunkKeepAliveComponent.Rect = new Rect(0, 0, 1, 1);

        await TickOnceAsync(appContext);
        var chunk = new ChunkVertexVector(0, 0);
        Assert.True(loadedDimension.ChunkManager.ContainsChunk(chunk));

        loadedDimension.EntityManager.DestroyEntity(entity);

        await TickOnceAsync(appContext);
        Assert.False(loadedDimension.ChunkManager.ContainsChunk(chunk));
    }

    /// <summary>
    /// <para>Create an application context and a loaded dimension for chunk system tests</para>
    /// <para>创建用于区块系统测试的应用上下文和已加载维度</para>
    /// </summary>
    /// <returns></returns>
    private static async Task<(AppContext AppContext, LoadedDimension LoadedDimension)>
        CreateLoadedDimensionAsync()
    {
        var appContext = new AppContext();
        var count = await appContext.DataPackManager.ScanAndLoad(
            new VirtualPath(appContext.Config.DataPackPath.SplitPath()));
        Assert.True(count > 0);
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
        return (appContext, loadedDimension);
    }

    /// <summary>
    /// <para>Run the game tick once and wait until the tick has been processed</para>
    /// <para>运行一次游戏 Tick 并等待直到该 Tick 处理完成</para>
    /// </summary>
    /// <param name="appContext"></param>
    private static async Task TickOnceAsync(AppContext appContext)
    {
        var ticked = new TaskCompletionSource<long>(TaskCreationOptions.RunContinuationsAsynchronously);
        var originalOnTick = appContext.GameTick.OnTick;
        appContext.GameTick.OnTick = (deltaMs, globalTick) =>
        {
            originalOnTick?.Invoke(deltaMs, globalTick);
            ticked.TrySetResult(globalTick);
        };
        appContext.GameTick.SetTickScheduler(new SingleTickScheduler());
        try
        {
            appContext.GameTick.Start();
            await ticked.Task.WaitAsync(TimeSpan.FromSeconds(15));
        }
        finally
        {
            appContext.GameTick.Stop();
            appContext.GameTick.OnTick = originalOnTick;
        }
    }
}
using GlimmerWorks.Core.Archive;
using GlimmerWorks.Core.Contexts;
using GlimmerWorks.Core.Tick;
using GlimmerWorks.Core.World.Ecs.components;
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
    public void AddAndRemoveComponents()
    {
        var appContext = new AppContext();
        var archiveManifest = new ArchiveManifest()
        {
            WorldName = "test"
        };
        var archive = appContext.ArchiveManager.CreateArchive(archiveManifest);
        var worldContext = new WorldContext(appContext, archive);
        var entity = worldContext.EntityManager.CreateEntity();
        ref var positionComponent = ref worldContext.EntityManager.AddComponent<PositionComponent>(entity);
        positionComponent = new PositionComponent { Position = new(1, 2) };
        Assert.Equal(1, worldContext.EntityManager.CountComponents(typeof(PositionComponent)));
        var storedPosition = worldContext.EntityManager.GetComponent<PositionComponent>(entity);
        Assert.Equal(1, storedPosition.Position.X);
        Assert.Equal(2, storedPosition.Position.Y);
        Assert.Equal(1, worldContext.EntityManager.CountComponents(typeof(PositionComponent)));
        worldContext.EntityManager.RemoveComponent<PositionComponent>(entity);
        Assert.Equal(0, worldContext.EntityManager.CountComponents(typeof(PositionComponent)));
        worldContext.EntityManager.DestroyEntity(entity);
        Assert.Throws<InvalidOperationException>(() =>
            worldContext.EntityManager.AddComponent<PositionComponent>(entity));
        Assert.Throws<InvalidOperationException>(() =>
            worldContext.EntityManager.RemoveComponent<PositionComponent>(entity));
    }

    [Fact]
    public async Task SystemCanRun()
    {
        var appContext = new AppContext();
        var ticked = new TaskCompletionSource<long>(TaskCreationOptions.RunContinuationsAsynchronously);
        appContext.GameTick.SetTickScheduler(new StandardTickScheduler(appContext.Config.TicksPerSecond));
        appContext.GameTick.OnTick += (_, currentTick) =>
        {
            if (currentTick >= 2)
            {
                ticked.TrySetResult(currentTick);
            }
        };
        appContext.GameTick.Start();
        var archiveManifest = new ArchiveManifest
        {
            WorldName = "test"
        };
        var archive = appContext.ArchiveManager.CreateArchive(archiveManifest);
        var worldContext = new WorldContext(appContext, archive);
        worldContext.SystemScheduler.Attach(worldContext);
        var entity = worldContext.EntityManager.CreateEntity();
        ref var positionComponent = ref worldContext.EntityManager.AddComponent<PositionComponent>(entity);
        positionComponent.Position = positionComponent.Position with { X = 10 };
        try
        {
            await ticked.Task.WaitAsync(TimeSpan
                .FromSeconds(2));
            var positionComponent2 = worldContext.EntityManager.GetComponent<PositionComponent>(entity);
            Assert.True(positionComponent2.Position.X > 10);
        }
        finally
        {
            appContext.GameTick.Stop();
        }
    }
}
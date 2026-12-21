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
    public Task SystemCanRun()
    {
        var appContext = new AppContext();
        appContext.GameTick.SetTickScheduler(new StandardTickScheduler(appContext.Config.TicksPerSecond));
        appContext.GameTick.Start();
        var archiveManifest = new ArchiveManifest
        {
            WorldName = "test"
        };
        var archive = appContext.ArchiveManager.CreateArchive(archiveManifest);
        var worldContext = new WorldContext(appContext, archive);
        worldContext.SystemScheduler.Attach(worldContext);
        var entity = worldContext.EntityManager.CreateEntity();
        var ticked = new TaskCompletionSource<long>(TaskCreationOptions.RunContinuationsAsynchronously);
        ref var positionComponent = ref worldContext.EntityManager.AddComponent<PositionComponent>(entity);
        positionComponent.Position = positionComponent.Position with { X = 10 };
        ticked.Task.WaitAsync(TimeSpan.FromSeconds(2));
        Assert.True(positionComponent.Position.X > 10);
        return ticked.Task;
    }
}
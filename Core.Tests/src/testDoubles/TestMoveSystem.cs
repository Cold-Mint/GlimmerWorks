using GlimmerWorks.Core.World;
using GlimmerWorks.Core.World.Ecs.components;
using JetBrains.Annotations;

namespace GlimmerWorks.CoreTests.TestDoubles;

/// <summary>
/// <para>TestMoveSystem</para>
/// <para>测试修改位置组件的值</para>
/// </summary>
[UsedImplicitly]
public class TestMoveSystem : Core.World.Ecs.System
{
    private readonly List<LoadedDimension> _loadedDimensions = [];

    public TestMoveSystem()
    {
        DependentComponents.Add(typeof(PositionComponent));
    }

    public override void OnTick(long deltaMs, long globalTick)
    {
        if (WorldContext == null)
        {
            return;
        }

        WorldContext.Archive.ListLoadedDimensions(_loadedDimensions);
        foreach (var loadedDimension in _loadedDimensions)
        {
            var entities = loadedDimension.EntityManager.GetEntitiesWithComponent<PositionComponent>();
            foreach (var entity in entities)
            {
                ref var positionComponent = ref loadedDimension.EntityManager.GetComponent<PositionComponent>(entity);
                positionComponent.Position = positionComponent.Position with { X = positionComponent.Position.X + 1 };
            }
        }
    }
}
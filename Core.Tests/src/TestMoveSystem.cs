using GlimmerWorks.Core.World.Ecs.components;
using JetBrains.Annotations;

namespace GlimmerWorks.CoreTests;

/// <summary>
/// <para>TestMoveSystem</para>
/// <para>测试修改位置组件的值</para>
/// </summary>
[UsedImplicitly]
public class TestMoveSystem : Core.World.Ecs.System
{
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

        foreach (var loadedDimension in WorldContext.GetLoadedDimensions())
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
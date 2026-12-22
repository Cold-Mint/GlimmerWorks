using GlimmerWorks.Core.World.Ecs.components;
using JetBrains.Annotations;

namespace GlimmerWorks.CoreTests;

/// <summary>
/// <para>Test the system of the two components</para>
/// <para>测试两个组件的系统</para>
/// </summary>
[UsedImplicitly]
public class TestTwoComponentSystem : Core.World.Ecs.System
{
    public TestTwoComponentSystem()
    {
        DependentComponents.Add(typeof(PositionComponent));
        DependentComponents.Add(typeof(ChunkKeepAliveComponent));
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
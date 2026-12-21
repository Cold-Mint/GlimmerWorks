using GlimmerWorks.Core.World.Ecs.components;

namespace GlimmerWorks.CoreTests;

/// <summary>
/// <para>TestMoveSystem</para>
/// <para>测试修改位置组件的值</para>
/// </summary>
public class TestMoveSystem : Core.World.Ecs.System
{
    private readonly Type[] _types = [typeof(PositionComponent)];

    public override IReadOnlyList<Type>? GetDependentComponents()
    {
        return _types;
    }

    public override void OnTick(long deltaMs, long globalTick)
    {
        if (WorldContext == null)
        {
            return;
        }
        var entities = WorldContext.EntityManager.GetEntitiesWithComponent<PositionComponent>();
        foreach (var entity in entities)
        {
            var positionComponent = WorldContext.EntityManager.GetComponent<PositionComponent>(entity);
            positionComponent.Position = positionComponent.Position with { X = positionComponent.Position.X + 1 };
        }
    }
}
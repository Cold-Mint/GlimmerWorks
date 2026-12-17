using GlimmerWorks.Core.World.Ecs;
using GlimmerWorks.Visual.Ecs.Components;
using JetBrains.Annotations;

namespace GlimmerWorks.Visual.Ecs.systems;

/// <summary>
/// <para>Activates delayed projectiles after their spawn interval has elapsed.</para>
/// <para>在生成间隔结束后激活延迟生成的抛射体。</para>
/// </summary>
[UsedImplicitly]
public class DelayedProjectileSystem : GameSystem
{
    private readonly List<Entity> _pending = [];

    public override int Order => 190;

    public override IReadOnlyList<Type> DependentComponents { get; } =
        [typeof(Transform2D), typeof(DelayedProjectileSpawnComponent)];

    public override void OnTick(long deltaMs, long globalTick)
    {
        Entities.Query<Transform2D, DelayedProjectileSpawnComponent>(_pending);
        foreach (var entity in _pending)
        {
            if (!Entities.IsAlive(entity) ||
                !Entities.TryGetComponent<DelayedProjectileSpawnComponent>(entity,
                    out var pending))
            {
                continue;
            }

            pending.RemainingTicks--;
            if (pending.RemainingTicks > 0)
            {
                Entities.SetComponent(entity, pending);
                continue;
            }

            Entities.AddComponent(entity, new VelocityComponent
            {
                Value = pending.Velocity
            });
            Entities.AddComponent(entity, pending.Projectile);
            Entities.AddComponent(entity, pending.Sprite);
            Entities.RemoveComponent<DelayedProjectileSpawnComponent>(entity);
        }
    }
}

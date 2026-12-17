using System.Numerics;
using GlimmerWorks.Core.Items.Abilities;
using GlimmerWorks.Core.World;
using GlimmerWorks.Core.World.Ecs;
using GlimmerWorks.Visual.Ecs.Components;
using GlimmerWorks.Visual.World;

namespace GlimmerWorks.Visual.Items;

/// <summary>
/// <para>Shared projectile detonation resolution for automatic and triggered explosions.</para>
/// <para>自动爆炸与主动引爆共用的抛射体引爆处理。</para>
/// </summary>
public sealed class ProjectileDetonationService : IProjectileDetonationService
{
    private readonly List<Entity> _projectileEntities = [];

    public void QueryProjectiles(WorldContext world, List<DetonatableProjectile> result)
    {
        result.Clear();
        if (world is not GameWorldContext gameWorld)
        {
            return;
        }

        var entities = gameWorld.EntityManager;
        entities.Query<Transform2D, ProjectileComponent>(_projectileEntities);
        foreach (var entity in _projectileEntities)
        {
            if (!entities.IsAlive(entity) ||
                !entities.TryGetComponent<Transform2D>(entity, out var transform) ||
                !entities.TryGetComponent<ProjectileComponent>(entity, out var projectile))
            {
                continue;
            }

            result.Add(new DetonatableProjectile(entity, transform.Position,
                projectile.Owner, projectile.Stuck));
        }
    }

    public void Detonate(WorldContext world, DetonatableProjectile projectile)
    {
        if (world is not GameWorldContext gameWorld ||
            !gameWorld.EntityManager.TryGetComponent<ProjectileComponent>(projectile.Entity,
                out var component))
        {
            return;
        }

        Detonate(gameWorld, component, projectile.Position);
    }

    public void Detonate(GameWorldContext world, ProjectileComponent projectile,
        Vector2 position)
    {
        world.Particles.Emit(projectile.ImpactEffect, position, Vector2.Zero);
        if (projectile.ExplosionRadius <= 0.0F)
        {
            return;
        }

        ExplosionService.Explode(world, position, projectile.ExplosionRadius,
            projectile.ExplosionDamage, projectile.ExplosionDamageType,
            projectile.ExplosionTileDamage, projectile.Owner,
            projectile.OwnerFactions, projectile.FriendlyFire, projectile.CanDamageSelf,
            projectile.ExplosionSound);
    }
}
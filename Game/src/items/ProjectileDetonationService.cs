using System.Numerics;
using GlimmerWorks.Game.Ecs.Components;
using GlimmerWorks.Game.World;

namespace GlimmerWorks.Game.Items;

/// <summary>
/// <para>Shared projectile detonation resolution for automatic and triggered explosions.</para>
/// <para>自动爆炸与主动引爆共用的抛射体引爆处理。</para>
/// </summary>
public static class ProjectileDetonationService
{
    public static void Detonate(GameWorldContext world, ProjectileComponent projectile,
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

using System.Numerics;
using GlimmerWorks.Engine;
using GlimmerWorks.Engine.Items;
using GlimmerWorks.Engine.Items.Abilities;
using GlimmerWorks.Engine.Mods.Resources.Projectile;
using GlimmerWorks.Engine.World.Ecs;
using GlimmerWorks.Game.Ecs.Components;
using GlimmerWorks.Game.World;
using AppContext = GlimmerWorks.Engine.AppContext;

namespace GlimmerWorks.Game.Items;

/// <summary>
/// <para>
/// Runtime ability item that detonates stuck projectiles owned by the user.
/// </para>
/// <para>
/// 引爆属于使用者的已黏附抛射体的运行时能力物品。
/// </para>
/// </summary>
public class DetonateProjectileAbilityItem(
    DetonateProjectileAbilityResource resource,
    ItemStatus itemStatus)
    : AbilityItem<DetonateProjectileAbilityResource>(resource, itemStatus)
{
    private readonly List<Entity> _projectiles = [];

    protected override ItemActions GetFocusedItemActions()
    {
        return Resource.Action;
    }

    protected override bool DoAbilityUse(AppContext appContext, ItemUseContext context)
    {
        if (context.World is not GameWorldContext world)
        {
            return false;
        }

        var entities = world.EntityManager;
        entities.Query<Transform2D, ProjectileComponent>(_projectiles);
        var detonatedAny = false;
        foreach (var entity in _projectiles)
        {
            if (!entities.IsAlive(entity) ||
                !entities.TryGetComponent<Transform2D>(entity, out var transform) ||
                !entities.TryGetComponent<ProjectileComponent>(entity, out var projectile))
            {
                continue;
            }

            if (Resource.RequireStuck && !projectile.Stuck)
            {
                continue;
            }

            if (Resource.OnlyOwner &&
                (context.User is not { } user || projectile.Owner != user))
            {
                continue;
            }

            if (Resource.MaxRangeTiles > 0.0F &&
                Vector2.Distance(transform.Position, context.UserCollider.Center) >
                Resource.MaxRangeTiles * EngineConstant.TilePixelSize)
            {
                continue;
            }

            ProjectileDetonationService.Detonate(world, projectile, transform.Position);
            entities.DestroyEntity(entity);
            detonatedAny = true;
        }

        return detonatedAny;
    }
}

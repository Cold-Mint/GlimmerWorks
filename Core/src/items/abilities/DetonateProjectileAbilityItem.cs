using System.Numerics;
using GlimmerWorks.Core.Mods.Resources.Projectile;
using GlimmerWorks.Core.World.Entities;

namespace GlimmerWorks.Core.Items.Abilities;

/// <summary>
/// <para>
/// Runtime ability item that detonates stuck projectiles owned by the user.
/// </para>
/// <para>
/// 引爆属于使用者的已黏附抛射体的运行时能力物品。
/// </para>
/// </summary>
internal class DetonateProjectileAbilityItem(
    DetonateProjectileAbilityResource resource,
    ItemStatus itemStatus)
    : AbilityItem<DetonateProjectileAbilityResource>(resource, itemStatus)
{
    private readonly List<DetonatableProjectile> _detonatableProjectiles = [];

    protected override bool DoAbilityUse(AppContext appContext, ItemUseContext context)
    {
        throw new NotImplementedException();
        // var detonationService = appContext.ProjectileDetonationService;
        // if (detonationService == null)
        // {
        //     return false;
        // }
        //
        // var entities = context.World.EntityManager;
        // detonationService.QueryProjectiles(context.World,_detonatableProjectiles);
        // var detonatedAny = false;
        // foreach (var projectile in _detonatableProjectiles)
        // {
        //     if (!entities.IsAlive(projectile.Entity))
        //     {
        //         continue;
        //     }
        //
        //     if (Resource.RequireStuck && !projectile.IsStuck)
        //     {
        //         continue;
        //     }
        //
        //     if (Resource.OnlyOwner &&
        //         (context.User is not { } user || projectile.Owner != user))
        //     {
        //         continue;
        //     }
        //
        //     if (Resource.MaxRangeTiles > 0.0F &&
        //         Vector2.Distance(projectile.Position, context.UserCollider.Center) >
        //         Resource.MaxRangeTiles * EngineConstant.TilePixelSize)
        //     {
        //         continue;
        //     }
        //
        //     detonationService.Detonate(context.World, projectile);
        //     entities.DestroyEntity(projectile.Entity);
        //     detonatedAny = true;
        // }
        //
        // return detonatedAny;
    }
}
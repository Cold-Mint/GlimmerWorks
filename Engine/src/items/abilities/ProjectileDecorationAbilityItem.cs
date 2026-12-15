using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Engine.Mods.Resources.Projectile;

namespace GlimmerWorks.Engine.Items.Abilities;

public class ProjectileDecorationAbilityItem(ProjectileDecorationAbilityResource resource, ItemStatus itemStatus)
    : DecorationAbilityItem<ProjectileDecorationAbilityResource>(resource, itemStatus)
{
    public override bool Decoration(Resource resource)
    {
        if (resource is LauncherAbilityItemResource launcherResource)
        {
            launcherResource.ProjectileCount = System.Math.Max(
                1, launcherResource.ProjectileCount + Resource.ProjectileCountBonus);
            launcherResource.SpreadAngleDegrees += Resource.SpreadAngleBonusDegrees;
            return true;
        }

        if (resource is not ProjectileResource projectileResource)
        {
            return false;
        }

        var projectileDecoration = Resource;
        if (projectileDecoration.FriendlyFire is { } friendlyFire)
        {
            projectileResource.FriendlyFire = friendlyFire;
        }

        if (projectileDecoration.CanDamageSelf is { } canDamageSelf)
        {
            projectileResource.CanDamageSelf = canDamageSelf;
        }

        projectileResource.Damage *=
            MathF.Max(0.0F, projectileDecoration.DamageMultiplier);
        if (projectileDecoration.DamageDelta != 0.0F)
        {
            projectileResource.Damage += projectileDecoration.DamageDelta;
        }

        if (projectileDecoration.DamageType is { } damageType)
        {
            projectileResource.DamageType = damageType;
        }

        projectileResource.ProjectileSpeed *= MathF.Max(0.0F,
            projectileDecoration.ProjectileSpeedMultiplier);
        projectileResource.LifetimeTicks = System.Math.Max(0,
            projectileResource.LifetimeTicks + projectileDecoration.LifetimeTicksDelta);

        if (projectileDecoration.Sticky is { } sticky)
        {
            projectileResource.Sticky |= sticky;
        }

        if (projectileDecoration.FuseDelayTicks is { } fuseDelayTicks)
        {
            projectileResource.FuseDelayTicks = System.Math.Max(0, fuseDelayTicks);
        }

        projectileResource.ExplosionRadiusTiles *= MathF.Max(0.0F,
            projectileDecoration.ExplosionRadiusMultiplier);
        projectileResource.ExplosionDamage *= MathF.Max(0.0F,
            projectileDecoration.ExplosionDamageMultiplier);
        if (projectileDecoration.ExplosionDamageType is { } explosionDamageType)
        {
            projectileResource.ExplosionDamageType = explosionDamageType;
        }

        projectileResource.ExplosionTileDamage *= MathF.Max(0.0F,
            projectileDecoration.ExplosionTileDamageMultiplier);

        if (!string.IsNullOrEmpty(projectileDecoration.ExplosionSound.ResourceType) ||
            !string.IsNullOrEmpty(projectileDecoration.ExplosionSound.ResourceId))
        {
            projectileResource.ExplosionSound = projectileDecoration.ExplosionSound.Clone();
        }

        return true;
    }
}

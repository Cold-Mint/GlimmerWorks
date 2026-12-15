using System.Numerics;
using GlimmerWorks.Engine;
using GlimmerWorks.Engine.Items;
using GlimmerWorks.Engine.Items.Abilities;
using GlimmerWorks.Engine.Log;
using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Engine.Mods.Resources.Projectile;
using GlimmerWorks.Game.Ecs.Components;
using GlimmerWorks.Game.World;
using AppContext = GlimmerWorks.Engine.AppContext;

namespace GlimmerWorks.Game.Items;

/// <summary>
/// <para>A runtime projectile ability item, such as a pistol.</para>
/// <para>运行时远程能力物品，例如手枪。</para>
/// </summary>
public class LauncherAbilityItem(LauncherAbilityItemResource resource, ItemStatus itemStatus)
    : AbilityItem<LauncherAbilityItemResource>(resource, itemStatus)
{
    protected override ItemActions GetFocusedItemActions()
    {
        return ItemActions.Main;
    }

    protected override bool DoAbilityUse(AppContext appContext, ItemUseContext context)
    {
        var baseProjectileResource =
            appContext.DataRepository.Get<ProjectileResource>(Resource.Projectile);
        if (baseProjectileResource == null)
        {
            return false;
        }

        var launcherAbilityItemResource = new LauncherAbilityItemResource
        {
            Projectile = Resource.Projectile,
            ProjectileCount = Resource.ProjectileCount,
            SpreadAngleDegrees = Resource.SpreadAngleDegrees
        };
        var projectileResource = CloneProjectileResource(baseProjectileResource);
        foreach (var decorationAbilityItem in context.DecorationAbilityItem)
        {
            decorationAbilityItem.Decoration(launcherAbilityItemResource);
            decorationAbilityItem.Decoration(projectileResource);
        }

        if (projectileResource.ProjectileSpeed <= 0.0F ||
            projectileResource.LifetimeTicks <= 0 ||
            context.User is not { } userEntity)
        {
            return false;
        }

        var appearance = ProjectileAppearance.Resolve(
            (GameAppContext)appContext, projectileResource);
        if (appearance.Size <= 0.0F)
        {
            LogCat.Warn(
                $"[ItemUse] projectile has no valid material layers item={Resource.ResourceId} " +
                $"projectile={launcherAbilityItemResource.Projectile.ResourceId}");
            return false;
        }

        var world = (GameWorldContext)context.World;
        var origin = context.UserCollider.Center;
        var targetPosition = new Vector2(
            (context.TargetTile.X + 0.5F) * EngineConstant.TilePixelSize,
            (context.TargetTile.Y + 0.5F) * EngineConstant.TilePixelSize);
        var direction = targetPosition - origin;
        if (direction.LengthSquared() <= 0.0001F)
        {
            return false;
        }

        direction = Vector2.Normalize(direction);
        var entities = world.EntityManager;
        var projectileCount = Math.Clamp(launcherAbilityItemResource.ProjectileCount, 1, 32);
        var spreadAngleDegrees = Math.Clamp(
            launcherAbilityItemResource.SpreadAngleDegrees, 0.0F, 360.0F);
        var projectileSpeed = projectileResource.ProjectileSpeed *
                              EngineConstant.TilePixelSize;
        var damage = projectileResource.Damage;
        DamageAmount[] damages = damage != 0.0F
            ? [new DamageAmount(projectileResource.DamageType, damage)]
            : [];
        var ownerFactions = entities.TryGetComponent<CreatureComponent>(
            userEntity, out var ownerCreature)
            ? ownerCreature.Factions
            : [];
        var projectileSpriteSize = new Size(
            Math.Max(1, (int)MathF.Round(appearance.Size)),
            Math.Max(1, (int)MathF.Round(appearance.Size)));
        var fuseDelayTicks = Math.Max(0, projectileResource.FuseDelayTicks);
        var explosionRadius = MathF.Max(0.0F, projectileResource.ExplosionRadiusTiles) *
                              EngineConstant.TilePixelSize;

        for (var index = 0; index < projectileCount; index++)
        {
            var angleOffset = projectileCount <= 1
                ? 0.0F
                : -spreadAngleDegrees * 0.5F +
                  spreadAngleDegrees * index / (projectileCount - 1);
            var shotDirection = RotateDirection(direction, angleOffset);
            var projectileEntity = entities.CreateEntity(new Transform2D
            {
                Position = origin,
                PreviousPosition = origin
            });
            entities.AddComponent(projectileEntity, new VelocityComponent
            {
                Value = shotDirection * projectileSpeed
            });
            entities.AddComponent(projectileEntity, new ProjectileComponent
            {
                Owner = userEntity,
                FriendlyFire = projectileResource.FriendlyFire,
                CanDamageSelf = projectileResource.CanDamageSelf,
                OwnerFactions = ownerFactions,
                Damages = damages,
                RemainingTicks = projectileResource.LifetimeTicks,
                ExplosionRadius = explosionRadius,
                ExplosionDamage = projectileResource.ExplosionDamage,
                ExplosionDamageType = projectileResource.ExplosionDamageType,
                ExplosionTileDamage = MathF.Max(0.0F, projectileResource.ExplosionTileDamage),
                ExplosionSound = projectileResource.ExplosionSound.Clone(),
                Light = appearance.Light,
                Sticky = projectileResource.Sticky,
                FuseDelayTicks = fuseDelayTicks,
                FuseRemainingTicks = fuseDelayTicks,
                FuseStarted = fuseDelayTicks > 0,
                Stuck = false
            });
            entities.AddComponent(projectileEntity, new SpriteComponent
            {
                MaterialLayers = appearance.MaterialLayers,
                MaterialScale = 1.0F,
                Size = projectileSpriteSize,
                Tint = new Color(255, 255, 255),
                ZOrder = 11
            });
        }

        LogCat.Debug(
            $"[ItemUse] shoot item={Resource.ResourceId} damage={damage:F1} " +
            $"speed={projectileSpeed:F1} lifetime={projectileResource.LifetimeTicks} " +
            $"count={projectileCount} spread={spreadAngleDegrees:F1}");
        return true;
    }

    private static ProjectileResource CloneProjectileResource(ProjectileResource source)
    {
        return new ProjectileResource
        {
            ResourceId = source.ResourceId,
            PackId = source.PackId,
            VirtualPath = source.VirtualPath,
            DisplayName = source.DisplayName.Clone(),
            ProjectileSpeed = source.ProjectileSpeed,
            LifetimeTicks = source.LifetimeTicks,
            FriendlyFire = source.FriendlyFire,
            CanDamageSelf = source.CanDamageSelf,
            Damage = source.Damage,
            DamageType = source.DamageType,
            Sticky = source.Sticky,
            FuseDelayTicks = source.FuseDelayTicks,
            ExplosionRadiusTiles = source.ExplosionRadiusTiles,
            ExplosionDamage = source.ExplosionDamage,
            ExplosionDamageType = source.ExplosionDamageType,
            ExplosionTileDamage = source.ExplosionTileDamage,
            ExplosionSound = source.ExplosionSound.Clone(),
            MaterialLayerList = source.MaterialLayerList
                .Select(static layer => new MaterialLayer
                {
                    Material = layer.Material.Clone(),
                    OffsetPixels = new Vector2DResource
                    {
                        X = layer.OffsetPixels.X,
                        Y = layer.OffsetPixels.Y
                    }
                })
                .ToList()
        };
    }

    private static Vector2 RotateDirection(Vector2 direction, float degrees)
    {
        if (MathF.Abs(degrees) < 0.0001F)
        {
            return direction;
        }

        var radians = degrees * (MathF.PI / 180.0F);
        var cosine = MathF.Cos(radians);
        var sine = MathF.Sin(radians);
        return new Vector2(
            direction.X * cosine - direction.Y * sine,
            direction.X * sine + direction.Y * cosine);
    }
}
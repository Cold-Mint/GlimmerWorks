using System.Numerics;
using GlimmerWorks.Engine;
using GlimmerWorks.Engine.Items;
using GlimmerWorks.Engine.Log;
using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Game.Ecs.Components;
using GlimmerWorks.Game.World;
using AppContext = GlimmerWorks.Engine.AppContext;

namespace GlimmerWorks.Game.Items;

/// <summary>
/// <para>A runtime projectile ability item, such as a pistol.</para>
/// <para>运行时远程能力物品，例如手枪。</para>
/// </summary>
public class ProjectileAbilityItem(ProjectileAbilityItemResource resource, ItemStatus itemStatus)
    : AbilityItem<ProjectileAbilityItemResource>(resource, itemStatus)
{
    protected override ItemActions GetFocusedItemActions()
    {
        return ItemActions.Main;
    }

    protected override bool DoAbilityUse(AppContext appContext, ItemUseContext context)
    {
        var damageModules = context.ComposedAbilities
            .OfType<DamageModuleItem>()
            .ToArray();
        var explosionModule = context.ComposedAbilities
            .OfType<ExplosionModuleItem>()
            .FirstOrDefault();
        var spreadAngleModule = context.ComposedAbilities
            .OfType<SpreadAngleModuleItem>()
            .FirstOrDefault();
        var projectileCountModule = context.ComposedAbilities
            .OfType<ProjectileCountModuleItem>()
            .FirstOrDefault();
        var stickyModule = context.ComposedAbilities
            .OfType<StickyModuleItem>()
            .FirstOrDefault();
        var timedExplosionModule = context.ComposedAbilities
            .OfType<TimedExplosionModuleItem>()
            .FirstOrDefault();

        var baseProjectile = appContext.DataRepository.Get<ProjectileResource>(
            Resource.Projectile);
        if (baseProjectile == null)
        {
            LogCat.Warn(
                $"[ItemUse] missing projectile resource item={Resource.ResourceId} " +
                $"projectile={Resource.Projectile.ResourceId}");
            return false;
        }

        // Start from the base projectile resource and apply every installed projectile
        // module's multipliers. Projectile abilities without modules have no modifiers.
        // 从基础抛射体资源开始，并应用所有已安装抛射体模块的倍率。没有模块的抛射体能力没有修改。
        var projectileSpeed = baseProjectile.ProjectileSpeed;
        var range = baseProjectile.Range;
        var sizeScale = 1.0F;
        foreach (var projectileModule in context.ComposedAbilities.OfType<ProjectileModuleItem>())
        {
            projectileSpeed *= MathF.Max(0.0F,
                projectileModule.Resource.ProjectileSpeedMultiplier);
            range *= MathF.Max(0.0F, projectileModule.Resource.RangeMultiplier);
            sizeScale *= MathF.Max(0.0F,
                projectileModule.Resource.ProjectileSizeMultiplier);
        }

        var appearance = ProjectileAppearance.Resolve((GameAppContext)appContext, baseProjectile);
        if (appearance.Size <= 0.0F)
        {
            LogCat.Warn(
                $"[ItemUse] projectile has no valid material layers item={Resource.ResourceId} " +
                $"projectile={Resource.Projectile.ResourceId}");
            return false;
        }

        var projectileSize = MathF.Max(1.0F, appearance.Size * sizeScale);
        var materialScale = projectileSize / appearance.Size;

        var damages = damageModules
            .Where(static module => module.Resource.Damage > 0.0F)
            .GroupBy(static module => module.Resource.DamageType)
            .Select(static group => new DamageAmount(
                group.Key,
                group.Sum(static module => MathF.Max(0.0F, module.Resource.Damage))))
            .ToArray();
        var damage = damages.Sum(static entry => entry.Amount);
        var explosionRadiusTiles = explosionModule?.Resource.ExplosionRadiusTiles ?? 0.0F;
        var explosionDamage = explosionModule?.Resource.ExplosionDamage ?? 0.0F;
        var explosionDamageType = explosionModule?.Resource.DamageType ??
                                  DamageType.Physical;
        var explosionTileDamage = explosionModule?.Resource.ExplosionTileDamage ?? 0.0F;
        var explosionSound = explosionModule?.Resource.ExplosionSound ?? new ResourceRef();
        var projectileCount = Math.Clamp(projectileCountModule?.Resource.ProjectileCount ?? 1, 1, 32);
        var spreadAngleDegrees = Math.Clamp(
            spreadAngleModule?.Resource.SpreadAngleDegrees ?? 0.0F, 0.0F, 360.0F);
        var sticky = stickyModule != null;
        var fuseDelaySeconds = timedExplosionModule != null && explosionRadiusTiles > 0.0F
            ? Math.Max(0, timedExplosionModule.Resource.FuseDelayTicks) /
              (float)EngineConstant.TicksPerSecond
            : 0.0F;

        if ((damage <= 0.0F && explosionDamage <= 0.0F) || projectileSpeed <= 0.0F)
        {
            return false;
        }

        if (context.User is not { } userEntity)
        {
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
        var entities = context.World.EntityManager;
        var ownerFactions = entities.TryGetComponent<CreatureComponent>(userEntity, out var ownerCreature)
            ? ownerCreature.Factions
            : [];
        var projectileSpriteSize = new Size(
            Math.Max(1, (int)MathF.Round(projectileSize)),
            Math.Max(1, (int)MathF.Round(projectileSize)));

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
                FriendlyFire = baseProjectile.FriendlyFire,
                OwnerFactions = ownerFactions,
                Damages = damages,
                RemainingSeconds = MathF.Max(0.05F,
                    range * EngineConstant.TilePixelSize / projectileSpeed),
                Radius = projectileSize * 0.5F,
                ExplosionRadius = MathF.Max(0.0F, explosionRadiusTiles) *
                                  EngineConstant.TilePixelSize,
                ExplosionDamage = MathF.Max(0.0F, explosionDamage),
                ExplosionDamageType = explosionDamageType,
                ExplosionTileDamage = MathF.Max(0.0F, explosionTileDamage),
                ExplosionSound = explosionSound.Clone(),
                Light = appearance.Light,
                Sticky = sticky,
                FuseDelaySeconds = fuseDelaySeconds,
                FuseRemainingSeconds = fuseDelaySeconds,
                FuseStarted = fuseDelaySeconds > 0.0F,
                Stuck = false
            });
            entities.AddComponent(projectileEntity, new SpriteComponent
            {
                MaterialLayers = appearance.MaterialLayers,
                MaterialScale = materialScale,
                Size = projectileSpriteSize,
                Tint = new Color(255, 255, 255),
                ZOrder = 11
            });
        }

        LogCat.Debug(
            $"[ItemUse] shoot item={Resource.ResourceId} damage={damage:F1} " +
            $"speed={projectileSpeed:F1} range={range:F1} count={projectileCount} " +
            $"spread={spreadAngleDegrees:F1}");
        ItemUseSoundService.Play(world, context);
        return true;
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
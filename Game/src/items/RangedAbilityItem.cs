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
/// <para>A runtime ranged ability item, such as a pistol.</para>
/// <para>运行时远程能力物品，例如手枪。</para>
/// </summary>
public class RangedAbilityItem(RangedAbilityItemResource resource, ItemStatus itemStatus)
    : AbilityItem<RangedAbilityItemResource>(resource, itemStatus)
{
    protected override ItemActions GetFocusedItemActions()
    {
        return ItemActions.Main;
    }

    protected override bool DoAbilityUse(AppContext appContext, ItemUseContext context)
    {
        var projectileModule = context.ComposedAbilities
            .OfType<ProjectileModuleItem>()
            .FirstOrDefault();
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

        // Passive modules override the trigger's legacy inline stats. Standalone ranged
        // abilities with no passive modules still fall back to their own fields.
        // 被动模块会覆盖触发器中的旧版内联参数。没有被动模块的独立远程能力仍回退到自身字段。
        var projectileSpeed = projectileModule?.Resource.ProjectileSpeed ??
                              Resource.ProjectileSpeed;
        var range = projectileModule?.Resource.Range ?? Resource.Range;
        var projectileSize = projectileModule?.Resource.ProjectileSize ??
                             Resource.ProjectileSize;
        var projectileColor = projectileModule?.Resource.ProjectileColor ??
                              Resource.ProjectileColor;
        var projectileLight = projectileModule?.Resource.ProjectileLight ??
                              Resource.ProjectileLight;
        var damage = damageModules.Length > 0
            ? damageModules.Sum(static module => MathF.Max(0.0F, module.Resource.Damage))
            : Resource.Damage;
        var explosionRadiusTiles = explosionModule?.Resource.ExplosionRadiusTiles ??
                                   Resource.ExplosionRadiusTiles;
        var explosionDamage = explosionModule?.Resource.ExplosionDamage ??
                              Resource.ExplosionDamage;
        var explosionTileDamage = explosionModule?.Resource.ExplosionTileDamage ??
                                  Resource.ExplosionTileDamage;
        var explosionSound = explosionModule?.Resource.ExplosionSound ??
                             Resource.ExplosionSound;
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
        projectileSize = MathF.Max(2.0F, projectileSize);
        var entities = context.World.EntityManager;
        var ownerFactions = entities.TryGetComponent<CreatureComponent>(userEntity, out var ownerCreature)
            ? ownerCreature.Factions
            : [];
        var projectileLightEmission = projectileLight.Resolve();
        var projectileTint = ParseColor(projectileColor, new Color(255, 224, 102));
        var projectileSpriteSize = new Size(
            (int)MathF.Round(projectileSize),
            (int)MathF.Round(projectileSize));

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
                FriendlyFire = Resource.FriendlyFire,
                OwnerFactions = ownerFactions,
                Damage = damage,
                RemainingSeconds = MathF.Max(0.05F,
                    range * EngineConstant.TilePixelSize / projectileSpeed),
                Radius = projectileSize * 0.5F,
                ExplosionRadius = MathF.Max(0.0F, explosionRadiusTiles) *
                                  EngineConstant.TilePixelSize,
                ExplosionDamage = MathF.Max(0.0F, explosionDamage),
                ExplosionTileDamage = MathF.Max(0.0F, explosionTileDamage),
                ExplosionSound = explosionSound.Clone(),
                Light = projectileLightEmission,
                Sticky = sticky,
                FuseDelaySeconds = fuseDelaySeconds,
                FuseRemainingSeconds = fuseDelaySeconds,
                FuseStarted = fuseDelaySeconds > 0.0F,
                Stuck = false
            });
            entities.AddComponent(projectileEntity, new SpriteComponent
            {
                Size = projectileSpriteSize,
                Tint = projectileTint,
                ZOrder = 11
            });
        }

        LogCat.Debug(
            $"[ItemUse] shoot item={Resource.ResourceId} damage={damage:F1} " +
            $"speed={projectileSpeed:F1} range={range:F1} count={projectileCount} " +
            $"spread={spreadAngleDegrees:F1}");
        world.Audio.PlaySound2D(Resource.ShootSound);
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

    private static Color ParseColor(string? value, Color fallback)
    {
        var text = value?.Trim().TrimStart('#');
        if (string.IsNullOrEmpty(text) || text.Length is not (6 or 8) ||
            !uint.TryParse(text, System.Globalization.NumberStyles.HexNumber, null, out var packed))
        {
            return fallback;
        }

        if (text.Length == 6)
        {
            return new Color(
                (int)((packed >> 16) & 0xFF),
                (int)((packed >> 8) & 0xFF),
                (int)(packed & 0xFF));
        }

        return new Color(
            (int)((packed >> 24) & 0xFF),
            (int)((packed >> 16) & 0xFF),
            (int)((packed >> 8) & 0xFF),
            (int)(packed & 0xFF));
    }
}
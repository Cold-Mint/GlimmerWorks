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
            ProjectileCountMin = Resource.ProjectileCountMin,
            ProjectileCountMax = Resource.ProjectileCountMax,
            SpreadAngleDegrees = Resource.SpreadAngleDegrees,
            EmissionRectSize = new Vector2DResource
            {
                X = Resource.EmissionRectSize.X,
                Y = Resource.EmissionRectSize.Y
            },
            EmissionRectOffset = new Vector2DResource
            {
                X = Resource.EmissionRectOffset.X,
                Y = Resource.EmissionRectOffset.Y
            },
            RandomEmissionPoint = Resource.RandomEmissionPoint,
            ParallelEmission = Resource.ParallelEmission,
            ProjectileAngleJitterDegrees = Resource.ProjectileAngleJitterDegrees,
            ProjectileSpeedMultiplierMin = Resource.ProjectileSpeedMultiplierMin,
            ProjectileSpeedMultiplierMax = Resource.ProjectileSpeedMultiplierMax,
            ProjectileScaleMin = Resource.ProjectileScaleMin,
            ProjectileScaleMax = Resource.ProjectileScaleMax,
            SpawnIntervalTicks = Resource.SpawnIntervalTicks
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
        var userCenter = context.UserCollider.Center;
        var targetPosition = new Vector2(
            (context.TargetTile.X + 0.5F) * EngineConstant.TilePixelSize,
            (context.TargetTile.Y + 0.5F) * EngineConstant.TilePixelSize);
        var emissionCenter = GetEmissionCenter(launcherAbilityItemResource, userCenter);
        var baseDirection = targetPosition - emissionCenter;
        if (baseDirection.LengthSquared() <= 0.0001F)
        {
            return false;
        }

        baseDirection = Vector2.Normalize(baseDirection);
        var entities = world.EntityManager;
        var projectileCount = RollProjectileCount(launcherAbilityItemResource);
        var spreadAngleDegrees = Math.Clamp(
            launcherAbilityItemResource.SpreadAngleDegrees, 0.0F, 360.0F);
        var projectileSpeed = projectileResource.ProjectileSpeed *
                              EngineConstant.TilePixelSize;
        var damage = projectileResource.Damage;
        DamageAmount[] damages = damage != 0.0F
            ? [new DamageAmount(projectileResource.DamageType, damage)]
            : [];
        var tileDamage = projectileResource.TileDamage ?? MathF.Max(0.0F, damage);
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
        var trailColor = GetTrailColor(appearance.Light, projectileResource.DamageType);
        var spawnIntervalTicks = Math.Max(0, launcherAbilityItemResource.SpawnIntervalTicks);

        for (var index = 0; index < projectileCount; index++)
        {
            var origin = GetEmissionOrigin(launcherAbilityItemResource, userCenter);
            var direction = launcherAbilityItemResource.ParallelEmission
                ? baseDirection
                : targetPosition - origin;
            if (!launcherAbilityItemResource.ParallelEmission &&
                direction.LengthSquared() <= 0.0001F)
            {
                direction = baseDirection;
            }
            else if (!launcherAbilityItemResource.ParallelEmission)
            {
                direction = Vector2.Normalize(direction);
            }

            var angleOffset = projectileCount <= 1
                ? 0.0F
                : -spreadAngleDegrees * 0.5F +
                  spreadAngleDegrees * index / (projectileCount - 1);
            var angleJitter = RandomRange(
                -MathF.Abs(launcherAbilityItemResource.ProjectileAngleJitterDegrees),
                MathF.Abs(launcherAbilityItemResource.ProjectileAngleJitterDegrees), 0.0F);
            var shotDirection = RotateDirection(direction, angleOffset + angleJitter);
            var speedMultiplier = MathF.Max(0.0F, RandomRange(
                launcherAbilityItemResource.ProjectileSpeedMultiplierMin,
                launcherAbilityItemResource.ProjectileSpeedMultiplierMax, 1.0F));
            var scale = MathF.Max(0.05F, RandomRange(
                launcherAbilityItemResource.ProjectileScaleMin,
                launcherAbilityItemResource.ProjectileScaleMax, 1.0F));
            var velocity = new VelocityComponent
            {
                Value = shotDirection * projectileSpeed * speedMultiplier
            };
            var projectileComponent = new ProjectileComponent
            {
                Owner = userEntity,
                FriendlyFire = projectileResource.FriendlyFire,
                CanDamageSelf = projectileResource.CanDamageSelf,
                OwnerFactions = ownerFactions,
                Damages = damages,
                TileDamage = tileDamage,
                AutoDetonate = projectileResource.AutoDetonate,
                RemainingTicks = projectileResource.LifetimeTicks,
                ExplosionRadius = explosionRadius,
                ExplosionDamage = projectileResource.ExplosionDamage,
                ExplosionDamageType = projectileResource.ExplosionDamageType,
                ExplosionTileDamage = MathF.Max(0.0F, projectileResource.ExplosionTileDamage),
                ExplosionSound = projectileResource.ExplosionSound.Clone(),
                ImpactEffect = projectileResource.ImpactEffect.Clone(),
                Light = appearance.Light,
                Sticky = projectileResource.Sticky,
                RotateMaterialToVelocity = projectileResource.RotateMaterialToVelocity,
                FuseDelayTicks = fuseDelayTicks,
                FuseRemainingTicks = fuseDelayTicks,
                FuseStarted = fuseDelayTicks > 0,
                Stuck = false
            };
            var spriteComponent = new SpriteComponent
            {
                MaterialLayers = appearance.MaterialLayers,
                MaterialScale = scale,
                Size = projectileSpriteSize,
                Tint = new Color(255, 255, 255),
                ZOrder = 11,
                RotationDegrees = projectileResource.RotateMaterialToVelocity
                    ? GetMaterialRotationDegrees(shotDirection)
                    : 0.0F,
                TrailLength = projectileResource.TrailLengthPixels,
                TrailColor = trailColor
            };
            var projectileEntity = entities.CreateEntity(new Transform2D
            {
                Position = origin,
                PreviousPosition = origin
            });
            var spawnDelay = spawnIntervalTicks * index;
            if (spawnDelay > 0)
            {
                entities.AddComponent(projectileEntity, new DelayedProjectileSpawnComponent
                {
                    RemainingTicks = spawnDelay,
                    Velocity = velocity.Value,
                    Projectile = projectileComponent,
                    Sprite = spriteComponent
                });
                continue;
            }

            entities.AddComponent(projectileEntity, velocity);
            entities.AddComponent(projectileEntity, projectileComponent);
            entities.AddComponent(projectileEntity, spriteComponent);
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
            RotateMaterialToVelocity = source.RotateMaterialToVelocity,
            TrailLengthPixels = source.TrailLengthPixels,
            ImpactEffect = source.ImpactEffect.Clone(),
            Damage = source.Damage,
            TileDamage = source.TileDamage,
            AutoDetonate = source.AutoDetonate,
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

    private static float RandomRange(float min, float max, float fallback)
    {
        if (float.IsNaN(min) || float.IsInfinity(min))
        {
            min = fallback;
        }

        if (float.IsNaN(max) || float.IsInfinity(max))
        {
            max = fallback;
        }

        if (min > max)
        {
            (min, max) = (max, min);
        }

        return min + Random.Shared.NextSingle() * (max - min);
    }

    private static Color GetTrailColor(ResolvedLightEmission light, DamageType damageType)
    {
        if (light.IsEmitting)
        {
            var max = MathF.Max(light.Red, MathF.Max(light.Green, light.Blue));
            if (max > 0.001F)
            {
                return new Color(
                    (byte)Math.Clamp((int)MathF.Round(light.Red / max * 255.0F), 0, 255),
                    (byte)Math.Clamp((int)MathF.Round(light.Green / max * 255.0F), 0, 255),
                    (byte)Math.Clamp((int)MathF.Round(light.Blue / max * 255.0F), 0, 255),
                    170);
            }
        }

        return damageType == DamageType.Magical
            ? new Color(150, 220, 255, 170)
            : new Color(255, 225, 170, 150);
    }

    private static int RollProjectileCount(LauncherAbilityItemResource launcher)
    {
        var fallback = System.Math.Clamp(launcher.ProjectileCount, 1, 32);
        var min = launcher.ProjectileCountMin ?? fallback;
        var max = launcher.ProjectileCountMax ?? min;
        if (min > max)
        {
            (min, max) = (max, min);
        }

        min = System.Math.Clamp(min, 1, 32);
        max = System.Math.Clamp(max, min, 32);
        return Random.Shared.Next(min, max + 1);
    }

    private static Vector2 GetEmissionCenter(LauncherAbilityItemResource launcher,
        Vector2 userCenter)
    {
        var offset = launcher.EmissionRectOffset;
        return userCenter + new Vector2(offset.X, offset.Y);
    }

    private static Vector2 GetEmissionOrigin(LauncherAbilityItemResource launcher,
        Vector2 userCenter)
    {
        var size = launcher.EmissionRectSize;
        var width = MathF.Max(0.0F, size.X);
        var height = MathF.Max(0.0F, size.Y);
        var center = GetEmissionCenter(launcher, userCenter);
        if (!launcher.RandomEmissionPoint || (width <= 0.0F && height <= 0.0F))
        {
            return center;
        }

        var randomX = width > 0.0F
            ? (Random.Shared.NextSingle() - 0.5F) * width
            : 0.0F;
        var randomY = height > 0.0F
            ? (Random.Shared.NextSingle() - 0.5F) * height
            : 0.0F;
        return center + new Vector2(randomX, randomY);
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

    private static float GetMaterialRotationDegrees(Vector2 direction)
    {
        // Texture top is +Y, so rotate from +Y toward the velocity direction.
        // 纹理上方为 +Y，因此从 +Y 旋转到速度方向。
        return MathF.Atan2(direction.Y, direction.X) * (180.0F / MathF.PI) - 90.0F;
    }
}
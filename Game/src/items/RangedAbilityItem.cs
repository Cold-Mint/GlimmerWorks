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
        if ((Resource.Damage <= 0.0F && Resource.ExplosionDamage <= 0.0F) ||
            Resource.ProjectileSpeed <= 0.0F)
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
        var projectileSize = MathF.Max(2.0F, Resource.ProjectileSize);
        var entities = context.World.EntityManager;
        var ownerFactions = entities.TryGetComponent<CreatureComponent>(userEntity, out var ownerCreature)
            ? ownerCreature.Factions
            : [];
        var projectileEntity = entities.CreateEntity(new Transform2D
        {
            Position = origin,
            PreviousPosition = origin
        });
        entities.AddComponent(projectileEntity, new VelocityComponent
        {
            Value = direction * Resource.ProjectileSpeed
        });
        entities.AddComponent(projectileEntity, new ProjectileComponent
        {
            Owner = userEntity,
            FriendlyFire = Resource.FriendlyFire,
            OwnerFactions = ownerFactions,
            Damage = Resource.Damage,
            RemainingSeconds = MathF.Max(0.05F,
                Resource.Range * EngineConstant.TilePixelSize / Resource.ProjectileSpeed),
            Radius = projectileSize * 0.5F,
            ExplosionRadius = MathF.Max(0.0F, Resource.ExplosionRadiusTiles) *
                              EngineConstant.TilePixelSize,
            ExplosionDamage = MathF.Max(0.0F, Resource.ExplosionDamage),
            ExplosionTileDamage = MathF.Max(0.0F, Resource.ExplosionTileDamage),
            ExplosionSound = Resource.ExplosionSound.Clone(),
            Light = Resource.ProjectileLight.Resolve()
        });
        entities.AddComponent(projectileEntity, new SpriteComponent
        {
            Size = new Size(
                (int)MathF.Round(projectileSize),
                (int)MathF.Round(projectileSize)),
            Tint = ParseColor(Resource.ProjectileColor, new Color(255, 224, 102)),
            ZOrder = 11
        });

        LogCat.Debug(
            $"[ItemUse] shoot item={Resource.ResourceId} damage={Resource.Damage:F1}");
        world.Audio.PlaySound2D(Resource.ShootSound);
        return true;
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
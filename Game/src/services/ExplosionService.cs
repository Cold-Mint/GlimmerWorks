using System.Numerics;
using GlimmerWorks.Engine;
using GlimmerWorks.Engine.Factions;
using GlimmerWorks.Engine.Log;
using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.World;
using GlimmerWorks.Engine.World.Ecs;
using GlimmerWorks.Engine.World.Terrain;
using GlimmerWorks.Game.Ecs.Components;
using GlimmerWorks.Game.Feedback;
using GlimmerWorks.Game.World;

namespace GlimmerWorks.Game.Items;

/// <summary>
/// <para>
/// Shared explosion resolution for creatures and tiles.
/// </para>
/// <para>
/// 生物与瓦片共用的爆炸结算。
/// </para>
/// </summary>
public static class ExplosionService
{
    public static void Explode(GameWorldContext world, Vector2 center, float radius,
        float creatureDamage, DamageType creatureDamageType, float tileDamage, Entity owner,
        IReadOnlyList<ResourceRef>? ownerFactions, bool friendlyFire, bool canDamageSelf,
        ResourceRef? sound)
    {
        if (radius <= 0.0F)
        {
            return;
        }

        if (sound is { } soundReference)
        {
            world.Audio.PlaySound(soundReference, center);
        }

        CombatFeedbackService.ReportShake(6.0F);

        if (creatureDamage != 0.0F)
        {
            DamageCreatures(world, center, radius, creatureDamage, creatureDamageType, owner,
                ownerFactions, friendlyFire, canDamageSelf);
        }

        if (tileDamage > 0.0F)
        {
            DamageTiles(world, center, radius, tileDamage);
        }

        LogCat.Info(
            $"[Explosion] center=({center.X:F0},{center.Y:F0}) radius={radius:F0} " +
            $"creatureDamage={creatureDamage:F1} tileDamage={tileDamage:F1}");
    }

    private static void DamageCreatures(GameWorldContext world, Vector2 center, float radius,
        float damage, DamageType damageType, Entity owner,
        IReadOnlyList<ResourceRef>? ownerFactions, bool friendlyFire, bool canDamageSelf)
    {
        var creatures = new List<Entity>();
        world.EntityManager.Query<Transform2D, CreatureComponent>(creatures);
        foreach (var entity in creatures)
        {
            if (!world.EntityManager.IsAlive(entity) ||
                !world.EntityManager.TryGetComponent<Transform2D>(entity, out var transform) ||
                !world.EntityManager.TryGetComponent<CreatureComponent>(entity, out var creature) ||
                creature.IsDead)
            {
                continue;
            }

            var isOwner = entity == owner;
            if (isOwner && !canDamageSelf)
            {
                continue;
            }

            var distance = Vector2.Distance(center, transform.Position);
            if (distance > radius)
            {
                continue;
            }

            if (!isOwner && !friendlyFire &&
                FactionService.IsFriendly(world.AppContext.DataRepository, ownerFactions,
                    creature.Factions))
            {
                continue;
            }

            var applied = creature.TakeDamage(damage, damageType);
            if (applied <= 0.0F)
            {
                continue;
            }

            world.EntityManager.SetComponent(entity, creature);
            var isPlayer = world.EntityManager.TryGetComponent<PlayerComponent>(entity, out _);
            if (damage > 0.0F)
            {
                world.Audio.PlaySound(creature.HurtSound, transform.Position);
                CombatFeedbackService.ReportDamage(transform.Position, applied,
                    isPlayer ? DamageFeedbackKind.PlayerHurt : DamageFeedbackKind.Explosion,
                    damageType);
                LogCat.Debug(
                    $"[Explosion] hit creature={creature.Definition.ResourceId} damage={applied:F1} " +
                    $"type={damageType} health={creature.Health:F1}/{creature.MaxHealth:F1}");
            }
            else
            {
                CombatFeedbackService.ReportDamage(transform.Position, -applied,
                    DamageFeedbackKind.Heal, damageType);
                LogCat.Debug(
                    $"[Explosion] heal creature={creature.Definition.ResourceId} heal={applied:F1} " +
                    $"type={damageType} health={creature.Health:F1}/{creature.MaxHealth:F1}");
            }
        }
    }

    private static void DamageTiles(GameWorldContext world, Vector2 center, float radius,
        float damage)
    {
        var minTileX = FloorToInt((center.X - radius) / EngineConstant.TilePixelSize);
        var maxTileX = FloorToInt((center.X + radius) / EngineConstant.TilePixelSize);
        var minTileY = FloorToInt((center.Y - radius) / EngineConstant.TilePixelSize);
        var maxTileY = FloorToInt((center.Y + radius) / EngineConstant.TilePixelSize);

        for (var tileY = minTileY; tileY <= maxTileY; tileY++)
        {
            for (var tileX = minTileX; tileX <= maxTileX; tileX++)
            {
                if (world.GetTileCollisionBox(new TileVector(tileX, tileY)) == null)
                {
                    continue;
                }

                var tileCenter = new Vector2(
                    (tileX + 0.5F) * EngineConstant.TilePixelSize,
                    (tileY + 0.5F) * EngineConstant.TilePixelSize);
                if (Vector2.Distance(center, tileCenter) > radius)
                {
                    continue;
                }

                TileDamageService.ApplyDamage(world, new TileVector(tileX, tileY),
                    TileLayerTypes.Ground, damage, "explosion", 80);
            }
        }
    }

    private static int FloorToInt(float value)
    {
        return (int)MathF.Floor(value);
    }
}

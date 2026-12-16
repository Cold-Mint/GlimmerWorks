using System.Numerics;
using GlimmerWorks.Engine;
using GlimmerWorks.Engine.Factions;
using GlimmerWorks.Engine.Items;
using GlimmerWorks.Engine.Log;
using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.World;
using GlimmerWorks.Engine.World.Ecs;
using GlimmerWorks.Game.Ecs.Components;
using GlimmerWorks.Game.Feedback;
using GlimmerWorks.Game.World;

namespace GlimmerWorks.Game.Items;

/// <summary>
/// <para>
/// Shared melee hit resolution. It damages every creature whose body overlaps an offset
/// rectangle in front of the user.
/// </para>
/// <para>
/// 共用的近战命中处理。对使用者前方偏移矩形范围内的所有生物造成伤害。
/// </para>
/// </summary>
public static class MeleeAttackService
{
    /// <summary>
    /// <para>
    /// Perform one melee attack. Returns true when the attack was valid and executed,
    /// even if it hit no creature.
    /// </para>
    /// <para>
    /// 执行一次近战攻击。攻击有效并已执行时返回 true，即使没有命中任何生物。
    /// </para>
    /// </summary>
    public static bool TryAttack(GameWorldContext world, ItemUseContext context,
        float damage, DamageType damageType, Vector2 hitboxSize, Vector2 hitboxOffset,
        bool rotateToCursor = false, bool friendlyFire = true)
    {
        if (damage == 0.0F || hitboxSize.X <= 0.0F || hitboxSize.Y <= 0.0F)
        {
            return false;
        }

        var hasUser = context.User is { };
        var userFactions = hasUser &&
                           world.EntityManager.TryGetComponent<CreatureComponent>(
                               context.User!.Value, out var userCreature)
            ? userCreature.Factions
            : [];
        var userCenter = context.UserCollider.Center;
        var targetCenter = new Vector2(
            (context.TargetTile.X + 0.5F) * EngineConstant.TilePixelSize,
            (context.TargetTile.Y + 0.5F) * EngineConstant.TilePixelSize);
        var hitbox = ComputeHitbox(userCenter, targetCenter, hitboxSize, hitboxOffset, rotateToCursor);

        var creatures = new List<Entity>();
        world.EntityManager.Query<Transform2D, CreatureComponent>(creatures);
        foreach (var entity in creatures)
        {
            if (context.User is { } user && user == entity)
            {
                continue;
            }

            if (!world.EntityManager.IsAlive(entity) ||
                !world.EntityManager.TryGetComponent<Transform2D>(entity, out var transform) ||
                !world.EntityManager.TryGetComponent<CreatureComponent>(entity, out var creature) ||
                creature.IsDead)
            {
                continue;
            }

            if (!friendlyFire && hasUser &&
                FactionService.IsFriendly(world.AppContext.DataRepository, userFactions,
                    creature.Factions))
            {
                continue;
            }

            if (!hitbox.OverlapsBody(transform.Position,
                    creature.BodySize.X * 0.5F, creature.BodySize.Y * 0.5F))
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
                    isPlayer ? DamageFeedbackKind.PlayerHurt : DamageFeedbackKind.Normal,
                    damageType);
                LogCat.Debug(
                    $"[Melee] hit creature={creature.Definition.ResourceId} damage={applied:F1} " +
                    $"type={damageType} health={creature.Health:F1}/{creature.MaxHealth:F1}");
            }
            else
            {
                CombatFeedbackService.ReportDamage(transform.Position, -applied,
                    DamageFeedbackKind.Heal, damageType);
                LogCat.Debug(
                    $"[Melee] heal creature={creature.Definition.ResourceId} heal={applied:F1} " +
                    $"type={damageType} health={creature.Health:F1}/{creature.MaxHealth:F1}");
            }
        }

        return true;
    }

    /// <summary>
    /// <para>Build the world-space melee hitbox for drawing or hit testing.</para>
    /// <para>构建用于绘制或命中检测的世界空间近战矩形。</para>
    /// </summary>
    public static MeleeHitbox ComputeHitbox(Vector2 userCenter, Vector2 targetCenter,
        Vector2 hitboxSize, Vector2 hitboxOffset, bool rotateToCursor)
    {
        return MeleeHitbox.Compute(userCenter, targetCenter, hitboxSize, hitboxOffset,
            rotateToCursor);
    }
}

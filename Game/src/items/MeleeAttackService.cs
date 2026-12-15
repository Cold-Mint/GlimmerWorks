using System.Numerics;
using GlimmerWorks.Engine;
using GlimmerWorks.Engine.Factions;
using GlimmerWorks.Engine.Items;
using GlimmerWorks.Engine.Log;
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

            var bodyHalfWidth = creature.BodySize.X * 0.5F;
            var bodyHalfHeight = creature.BodySize.Y * 0.5F;
            var delta = transform.Position - hitbox.Center;

            // SAT: hitbox axes and world axes must all overlap.
            // SAT：命中矩形的两条轴与世界 X/Y 轴都必须重叠。
            var distanceX = MathF.Abs(Vector2.Dot(delta, hitbox.AxisX));
            var distanceY = MathF.Abs(Vector2.Dot(delta, hitbox.AxisY));
            var bodyExtentX = MathF.Abs(hitbox.AxisX.X) * bodyHalfWidth +
                              MathF.Abs(hitbox.AxisX.Y) * bodyHalfHeight;
            var bodyExtentY = MathF.Abs(hitbox.AxisY.X) * bodyHalfWidth +
                              MathF.Abs(hitbox.AxisY.Y) * bodyHalfHeight;
            if (distanceX > hitbox.HalfWidth + bodyExtentX ||
                distanceY > hitbox.HalfHeight + bodyExtentY)
            {
                continue;
            }

            var hitboxExtentX = MathF.Abs(hitbox.AxisX.X) * hitbox.HalfWidth +
                                MathF.Abs(hitbox.AxisY.X) * hitbox.HalfHeight;
            var hitboxExtentY = MathF.Abs(hitbox.AxisX.Y) * hitbox.HalfWidth +
                                MathF.Abs(hitbox.AxisY.Y) * hitbox.HalfHeight;
            if (MathF.Abs(delta.X) > hitboxExtentX + bodyHalfWidth ||
                MathF.Abs(delta.Y) > hitboxExtentY + bodyHalfHeight)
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
        var toTarget = targetCenter - userCenter;
        float cosine;
        float sine;
        Vector2 offset;
        if (rotateToCursor && toTarget.LengthSquared() > 0.0001F)
        {
            var angle = MathF.Atan2(toTarget.Y, toTarget.X);
            cosine = MathF.Cos(angle);
            sine = MathF.Sin(angle);
            offset = new Vector2(
                hitboxOffset.X * cosine - hitboxOffset.Y * sine,
                hitboxOffset.X * sine + hitboxOffset.Y * cosine);
        }
        else
        {
            cosine = 1.0F;
            sine = 0.0F;
            var facing = targetCenter.X < userCenter.X ? -1.0F : 1.0F;
            offset = new Vector2(hitboxOffset.X * facing, hitboxOffset.Y);
        }

        return new MeleeHitbox(
            userCenter + offset,
            new Vector2(cosine, sine),
            new Vector2(-sine, cosine),
            hitboxSize.X * 0.5F,
            hitboxSize.Y * 0.5F);
    }
}

/// <summary>
/// <para>A world-space melee hitbox with a center, two orthonormal axes and half extents.</para>
/// <para>带中心、两条正交轴和半宽半高的世界空间近战命中矩形。</para>
/// </summary>
public readonly record struct MeleeHitbox(
    Vector2 Center,
    Vector2 AxisX,
    Vector2 AxisY,
    float HalfWidth,
    float HalfHeight)
{
    /// <summary>
    /// <para>Get the four corners in world space, clockwise starting from the top-left of local space.</para>
    /// <para>获取世界空间的四个角点，从局部空间的左上角开始顺时针排列。</para>
    /// </summary>
    public Vector2[] GetCorners()
    {
        var x = AxisX * HalfWidth;
        var y = AxisY * HalfHeight;
        return
        [
            Center + x + y,
            Center + x - y,
            Center - x - y,
            Center - x + y
        ];
    }
}

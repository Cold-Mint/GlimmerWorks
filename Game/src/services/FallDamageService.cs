using System.Numerics;
using GlimmerWorks.Engine;
using GlimmerWorks.Engine.Combat;
using GlimmerWorks.Engine.Log;
using GlimmerWorks.Engine.World.Ecs;
using GlimmerWorks.Game.Ecs.Components;
using GlimmerWorks.Game.Feedback;

namespace GlimmerWorks.Game.World;

/// <summary>
/// <para>
/// Shared fall-damage resolution for the player and data-driven creatures. Damage starts
/// above a safe landing speed and scales with the impact speed and the creature's
/// <see cref="CreatureComponent.FallDamageMultiplier"/>.
/// </para>
/// <para>
/// 玩家与数据驱动生物共用的坠落伤害结算。超过安全落地速度后开始受伤，伤害随撞击速度
/// 与生物的 <see cref="CreatureComponent.FallDamageMultiplier"/> 缩放。
/// </para>
/// </summary>
public static class FallDamageService
{
    /// <summary>
    /// <para>Landing speed below which no fall damage is applied, in pixels per second.</para>
    /// <para>低于该落地速度时不受坠落伤害，单位为像素/秒。</para>
    /// </summary>
    public const float SafeLandingSpeed = FallDamageCalculator.SafeLandingSpeed;

    /// <summary>
    /// <para>Damage per pixel/second above the safe landing speed, before the multiplier.</para>
    /// <para>超过安全落地速度后，每像素/秒造成的伤害，应用倍率前。</para>
    /// </summary>
    public const float DamagePerSpeed = FallDamageCalculator.DamagePerSpeed;

    /// <summary>
    /// <para>
    /// Apply fall damage when a creature lands. <paramref name="impactSpeed"/> is the
    /// downward speed captured before collision resolution, in pixels per second.
    /// </para>
    /// <para>
    /// 生物落地时结算坠落伤害。<paramref name="impactSpeed"/> 是碰撞解算前捕获的向下
    /// 速度，单位为像素/秒。
    /// </para>
    /// </summary>
    public static void ApplyImpact(GameWorldContext world, Entity entity,
        ref CreatureComponent creature, Vector2 position, float impactSpeed)
    {
        if (creature.IsDead)
        {
            return;
        }

        var damage = FallDamageCalculator.ComputeDamage(impactSpeed,
            creature.FallDamageMultiplier);
        if (damage <= 0.0F)
        {
            return;
        }

        var applied = creature.TakeDamage(damage, DamageType.Physical);
        if (applied <= 0.0F)
        {
            return;
        }

        world.EntityManager.SetComponent(entity, creature);
        world.Audio.PlaySound(creature.HurtSound, position);
        var isPlayer = world.EntityManager.TryGetComponent<PlayerComponent>(entity, out _);
        CombatFeedbackService.ReportDamage(position, applied,
            isPlayer ? DamageFeedbackKind.PlayerHurt : DamageFeedbackKind.Normal,
            DamageType.Physical);
        LogCat.Debug(
            $"[FallDamage] entity={creature.Definition.ResourceId} speed={impactSpeed:F1} " +
            $"multiplier={creature.FallDamageMultiplier:F2} damage={applied:F1} " +
            $"health={creature.Health:F1}/{creature.MaxHealth:F1}");
    }
}

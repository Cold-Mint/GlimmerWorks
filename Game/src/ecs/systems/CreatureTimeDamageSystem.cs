using GlimmerWorks.Engine;
using GlimmerWorks.Engine.Log;
using GlimmerWorks.Engine.World.Ecs;
using GlimmerWorks.Game.Ecs.Components;
using GlimmerWorks.Game.Feedback;
using GlimmerWorks.Game.World;
using JetBrains.Annotations;

namespace GlimmerWorks.Game.Ecs.systems;

/// <summary>
/// <para>
/// Applies data-driven time-of-day damage. Creatures with a configured damage window lose
/// health while the world clock is inside that window, which lets night creatures die at
/// sunrise or daytime creatures burn at night.
/// </para>
/// <para>
/// 应用数据驱动的时间段伤害。配置了伤害窗口的生物在世界时间位于窗口内时持续损失生命值，
/// 因此夜行生物会在日出后死亡，白昼生物也会在夜晚受到伤害。
/// </para>
/// </summary>
[UsedImplicitly]
public class CreatureTimeDamageSystem : GameSystem
{
    private readonly List<Entity> _creatures = [];

    public override int Order => -320;

    public override IReadOnlyList<Type> DependentComponents { get; } =
        [typeof(CreatureComponent)];

    public override void OnTick(long deltaMs, long globalTick)
    {
        if (globalTick % EngineConstant.TicksPerSecond != 0)
        {
            return;
        }

        var timeOfDay = GameWorld.TimeOfDay;
        if (timeOfDay < 0.0F)
        {
            timeOfDay = World.Dimension.Lighting.StartTime;
        }

        Entities.Query<CreatureComponent>(_creatures);
        foreach (var entity in _creatures)
        {
            if (!Entities.TryGetComponent<CreatureComponent>(entity, out var creature) ||
                creature.IsDead ||
                creature.TimeDamagePerSecond <= 0.0F ||
                !TimeOfDayWindow.Contains(timeOfDay, creature.TimeDamageStartTime,
                    creature.TimeDamageEndTime))
            {
                continue;
            }

            var applied = creature.TakeDamage(creature.TimeDamagePerSecond,
                creature.TimeDamageType);
            if (applied <= 0.0F)
            {
                continue;
            }

            Entities.SetComponent(entity, creature);
            if (!Entities.TryGetComponent<Transform2D>(entity, out var transform))
            {
                continue;
            }

            GameWorld.Audio.PlaySound(creature.HurtSound, transform.Position);
            var isPlayer = Entities.TryGetComponent<PlayerComponent>(entity, out _);
            CombatFeedbackService.ReportDamage(transform.Position, applied,
                isPlayer ? DamageFeedbackKind.PlayerHurt : DamageFeedbackKind.Normal,
                creature.TimeDamageType);
            LogCat.Debug(
                $"[TimeDamage] entity={creature.Definition.ResourceId} time={timeOfDay:F3} " +
                $"damage={applied:F1} type={creature.TimeDamageType} " +
                $"health={creature.Health:F1}/{creature.MaxHealth:F1}");
        }
    }
}

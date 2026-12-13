using GlimmerWorks.Engine.World.Ecs;
using GlimmerWorks.Game.Ecs.Components;
using GlimmerWorks.Game.World;
using JetBrains.Annotations;

namespace GlimmerWorks.Game.Ecs.systems;

/// <summary>
/// <para>
/// Drains creature hunger over time and applies starvation damage once hunger reaches zero.
/// It runs before <see cref="CreatureHealthSystem"/> so a creature that starves to death can
/// be removed in the same tick.
/// </para>
/// <para>
/// 随时间消耗生物饥饿度，并在饥饿度归零后造成饥饿伤害。它在
/// <see cref="CreatureHealthSystem"/> 之前运行，因此饿死的生物可以在同一 Tick 内被移除。
/// </para>
/// </summary>
[UsedImplicitly]
public class CreatureHungerSystem : GameSystem
{
    private readonly List<Entity> _creatures = [];

    public override int Order => -350;

    public override IReadOnlyList<Type> DependentComponents { get; } =
        [typeof(CreatureComponent)];

    public override void OnTick(long deltaMs, long globalTick)
    {
        var deltaSeconds = MathF.Min(deltaMs / 1000.0F, 0.1F);
        if (deltaSeconds <= 0.0F)
        {
            return;
        }

        Entities.Query<CreatureComponent>(_creatures);
        foreach (var entity in _creatures)
        {
            if (!Entities.TryGetComponent<CreatureComponent>(entity, out var creature) ||
                creature.IsDead)
            {
                continue;
            }

            var maxHunger = MathF.Max(0.0F, creature.MaxHunger);
            if (maxHunger <= 0.0F)
            {
                // A zero maximum disables hunger for this creature.
                // 最大饥饿度为零表示该生物不启用饥饿。
                continue;
            }

            var hunger = Math.Clamp(creature.Hunger, 0.0F, maxHunger);
            var changed = hunger != creature.Hunger;
            if (hunger > 0.0F)
            {
                var drain = MathF.Max(0.0F, creature.HungerDrainPerSecond) * deltaSeconds;
                if (drain > 0.0F)
                {
                    hunger = MathF.Max(0.0F, hunger - drain);
                    changed = true;
                }
            }

            if (hunger <= 0.0F)
            {
                var starvationDamage = MathF.Max(0.0F, creature.StarvationDamagePerSecond) * deltaSeconds;
                if (starvationDamage > 0.0F)
                {
                    creature.TakeDamage(starvationDamage);
                    changed = true;
                }
            }

            if (!changed)
            {
                continue;
            }

            creature.Hunger = hunger;
            Entities.SetComponent(entity, creature);
        }
    }
}

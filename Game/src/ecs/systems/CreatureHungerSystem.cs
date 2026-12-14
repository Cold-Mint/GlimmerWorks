using System.Numerics;
using GlimmerWorks.Engine;
using GlimmerWorks.Engine.World.Ecs;
using GlimmerWorks.Game.Ecs.Components;
using JetBrains.Annotations;

namespace GlimmerWorks.Game.Ecs.systems;

/// <summary>
/// <para>
/// Drains creature hunger while it is actually moving and applies starvation damage once
/// hunger reaches zero. It runs after movement so it can measure the position change made
/// this tick.
/// </para>
/// <para>
/// 在生物实际移动时消耗饥饿度，并在饥饿度归零后造成饥饿伤害。它在移动系统之后运行，
/// 因此可以读取本 Tick 的实际位移。
/// </para>
/// </summary>
[UsedImplicitly]
public class CreatureHungerSystem : GameSystem
{
    private const float MovementEpsilonSquared = 0.0001F;

    private readonly List<Entity> _creatures = [];

    public override int Order => -150;

    public override IReadOnlyList<Type> DependentComponents { get; } =
        [typeof(CreatureComponent), typeof(Transform2D)];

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

            var moved = Entities.TryGetComponent<Transform2D>(entity, out var transform) &&
                        Vector2.DistanceSquared(transform.Position, transform.PreviousPosition) >
                        MovementEpsilonSquared;

            var hunger = Math.Clamp(creature.Hunger, 0.0F, maxHunger);
            var changed = hunger != creature.Hunger;
            if (hunger > 0.0F && moved)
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
                    creature.TakeDamage(starvationDamage, DamageType.Physical);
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

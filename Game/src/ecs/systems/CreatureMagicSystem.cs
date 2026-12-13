using GlimmerWorks.Engine.World.Ecs;
using GlimmerWorks.Game.Ecs.Components;
using GlimmerWorks.Game.World;
using JetBrains.Annotations;

namespace GlimmerWorks.Game.Ecs.systems;

/// <summary>
/// <para>
/// Regenerates creature magic over time. Unlike hunger, magic recovers automatically until
/// it reaches the creature's maximum.
/// </para>
/// <para>
/// 随时间恢复生物法术值。与饥饿不同，法术值会自动恢复到生物的最大值。
/// </para>
/// </summary>
[UsedImplicitly]
public class CreatureMagicSystem : GameSystem
{
    private readonly List<Entity> _creatures = [];

    public override int Order => -340;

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

            var maxMagic = MathF.Max(0.0F, creature.MaxMagic);
            if (maxMagic <= 0.0F)
            {
                // A zero maximum disables magic for this creature.
                // 最大法术值为零表示该生物不启用法术。
                continue;
            }

            var magic = Math.Clamp(creature.Magic, 0.0F, maxMagic);
            var regen = MathF.Max(0.0F, creature.MagicRegenPerSecond) * deltaSeconds;
            if (magic < maxMagic && regen > 0.0F)
            {
                magic = MathF.Min(maxMagic, magic + regen);
            }

            if (magic == creature.Magic)
            {
                continue;
            }

            creature.Magic = magic;
            Entities.SetComponent(entity, creature);
        }
    }
}

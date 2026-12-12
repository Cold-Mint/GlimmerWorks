using GlimmerWorks.Engine.World.Ecs;
using GlimmerWorks.Game.Ecs.Components;
using GlimmerWorks.Game.Items;
using GlimmerWorks.Game.World;
using JetBrains.Annotations;
using GlimmerWorks.Engine.Items;

namespace GlimmerWorks.Game.Ecs.systems;

/// <summary>
/// <para>
/// Keeps creature health within valid bounds and removes dead non-player creatures.
/// Player death is intentionally left to the game/UI layer.
/// </para>
/// <para>
/// 保证生物生命值合法，并移除死亡的非玩家生物。玩家死亡交由游戏/界面层处理。
/// </para>
/// </summary>
[UsedImplicitly]
public class CreatureHealthSystem : GameSystem
{
    private readonly List<Entity> _creatures = [];

    public override int Order => -300;

    public override IReadOnlyList<Type> DependentComponents { get; } =
        [typeof(CreatureComponent)];

    public override void OnTick(long deltaMs, long globalTick)
    {
        Entities.Query<CreatureComponent>(_creatures);
        foreach (var entity in _creatures)
        {
            if (!Entities.TryGetComponent<CreatureComponent>(entity, out var creature))
            {
                continue;
            }

            var parts = creature.Parts;
            var changed = false;
            foreach (var part in parts)
            {
                var maxHealth = MathF.Max(0.0F, part.MaxHealth);
                var health = Math.Clamp(part.Health, 0.0F, maxHealth);
                if (maxHealth == part.MaxHealth && health == part.Health)
                {
                    continue;
                }

                part.MaxHealth = maxHealth;
                part.Health = health;
                changed = true;
            }

            if (changed)
            {
                Entities.SetComponent(entity, creature);
            }

            if (!creature.IsDead || Entities.TryGetComponent<PlayerComponent>(entity, out _))
            {
                continue;
            }

            DropParts(entity, creature);
            if (Entities.TryGetComponent<Transform2D>(entity, out var deathTransform))
            {
                GameWorld.Audio.PlaySound(creature.DeathSound, deathTransform.Position);
            }

            Entities.DestroyEntity(entity);
        }
    }

    private void DropParts(Entity entity, CreatureComponent creature)
    {
        if (!Entities.TryGetComponent<Transform2D>(entity, out var transform))
        {
            return;
        }

        foreach (var part in creature.Parts)
        {
            if (!part.Item.IsValid)
            {
                continue;
            }

            var item = ItemFactory.Create(AppContext, part.Item);
            if (item == null)
            {
                continue;
            }

            ItemDropFactory.Spawn(GameWorld, transform.Position, item);
        }
    }
}

using GlimmerWorks.Engine.World.Ecs;
using GlimmerWorks.Game.Ecs.Components;
using GlimmerWorks.Game.Items;
using GlimmerWorks.Game.World;
using JetBrains.Annotations;

namespace GlimmerWorks.Game.Ecs.systems;

/// <summary>
/// <para>
/// Keeps creature health within valid bounds and removes dead non-player creatures.
/// Player death is left to the game/UI layer.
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

            var maxHealth = MathF.Max(0.0F, creature.MaxHealth);
            var health = Math.Clamp(creature.Health, 0.0F, maxHealth);
            if (maxHealth != creature.MaxHealth || health != creature.Health)
            {
                creature.MaxHealth = maxHealth;
                creature.Health = health;
                Entities.SetComponent(entity, creature);
            }

            if (!creature.IsDead || Entities.TryGetComponent<PlayerComponent>(entity, out _))
            {
                continue;
            }

            if (Entities.TryGetComponent<Transform2D>(entity, out var deathTransform))
            {
                GameWorld.Audio.PlaySound(creature.DeathSound, deathTransform.Position);

                if (creature.LootTable.IsValid)
                {
                    var drops = LootTableService.Roll(AppContext, creature.LootTable);
                    foreach (var drop in drops)
                    {
                        ItemDropFactory.Spawn(GameWorld, deathTransform.Position, drop);
                    }
                }
            }

            Entities.DestroyEntity(entity);
        }
    }
}

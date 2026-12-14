using System.Numerics;
using GlimmerWorks.Engine.Log;
using GlimmerWorks.Engine.World.Ecs;
using GlimmerWorks.Game.Ecs.Components;
using GlimmerWorks.Game.Items;
using GlimmerWorks.Game.World;
using JetBrains.Annotations;

namespace GlimmerWorks.Game.Ecs.systems;

/// <summary>
/// <para>
/// Keeps creature health within valid bounds, removes dead non-player creatures, and
/// respawns the player at the last spawn point when health reaches zero.
/// </para>
/// <para>
/// 保证生物生命值合法，移除死亡的非玩家生物，并在玩家生命值归零时把玩家送回出生点。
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
        var deltaSeconds = MathF.Min(deltaMs / 1000.0F, 0.1F);
        Entities.Query<CreatureComponent>(_creatures);
        foreach (var entity in _creatures)
        {
            if (!Entities.TryGetComponent<CreatureComponent>(entity, out var creature))
            {
                continue;
            }

            var maxHealth = MathF.Max(0.0F, creature.MaxHealth);
            var health = Math.Clamp(creature.Health, 0.0F, maxHealth);
            var flash = MathF.Max(0.0F, creature.HitFlashSeconds - deltaSeconds);
            if (maxHealth != creature.MaxHealth || health != creature.Health ||
                flash != creature.HitFlashSeconds)
            {
                creature.MaxHealth = maxHealth;
                creature.Health = health;
                creature.HitFlashSeconds = flash;
                Entities.SetComponent(entity, creature);
            }

            if (!creature.IsDead)
            {
                continue;
            }

            if (Entities.TryGetComponent<PlayerComponent>(entity, out _))
            {
                RespawnPlayer(entity, creature);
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

    private void RespawnPlayer(Entity entity, CreatureComponent creature)
    {
        if (!Entities.TryGetComponent<Transform2D>(entity, out var transform))
        {
            return;
        }

        var deathPosition = transform.Position;
        var spawnPosition = GameWorld.PlayerSpawnPosition;
        GameWorld.Audio.PlaySound(creature.DeathSound, deathPosition);
        DropPlayerInventory(deathPosition);

        transform.Position = spawnPosition;
        transform.PreviousPosition = spawnPosition;
        creature.Health = MathF.Max(1.0F, creature.MaxHealth);
        // Give the player enough food to avoid an immediate starvation death loop.
        // 给玩家留出足够的饥饿度，避免重生后立刻再次饿死。
        if (creature.MaxHunger > 0.0F)
        {
            creature.Hunger = MathF.Max(creature.Hunger, creature.MaxHunger * 0.5F);
        }

        creature.Grounded = false;
        creature.HitFlashSeconds = 0.0F;
        Entities.SetComponent(entity, transform);
        Entities.SetComponent(entity, creature);

        if (Entities.TryGetComponent<VelocityComponent>(entity, out var velocity))
        {
            velocity.Value = Vector2.Zero;
            Entities.SetComponent(entity, velocity);
        }

        LogCat.Info(
            $"[Player] respawn health={creature.Health:F1}/{creature.MaxHealth:F1} " +
            $"at=({spawnPosition.X:F0},{spawnPosition.Y:F0})");
    }

    private void DropPlayerInventory(Vector2 position)
    {
        var inventory = GameWorld.Inventory;
        var stacks = inventory.GetStacks();
        foreach (var stack in stacks)
        {
            if (stack.Count <= 0)
            {
                continue;
            }

            var scatter = new Vector2(
                Random.Shared.NextSingle() * 10.0F - 5.0F,
                Random.Shared.NextSingle() * 6.0F);
            ItemDropFactory.Spawn(GameWorld, position + scatter, stack);
        }

        inventory.Clear();
        LogCat.Info($"[Player] dropped {stacks.Count} item stacks on death");
    }
}

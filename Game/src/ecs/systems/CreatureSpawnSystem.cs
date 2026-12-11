using System.Numerics;
using GlimmerWorks.Engine;
using GlimmerWorks.Engine.Log;
using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Engine.World;
using GlimmerWorks.Engine.World.Ecs;
using GlimmerWorks.Game.Ecs.Components;
using JetBrains.Annotations;

namespace GlimmerWorks.Game.Ecs.systems;

/// <summary>
/// <para>
/// Test-stage creature spawner. It spawns data-driven creatures near the player on a timer.
/// Replace or extend this with proper spawn rules later.
/// </para>
/// <para>
/// 测试阶段的生物生成器。它会定时在玩家附近生成数据驱动的生物，后续可以替换为正式生成规则。
/// </para>
/// </summary>
[UsedImplicitly]
public class CreatureSpawnSystem : GameSystem
{
    private const int SpawnIntervalMs = 5000;
    private const int MaxCreatures = 6;
    private const int SpawnHorizontalRadiusTiles = 12;
    private const int SpawnVerticalSearchTiles = 32;

    private readonly List<EntityResource> _spawnable = [];
    private readonly List<Entity> _creatures = [];
    private long _elapsedMs = SpawnIntervalMs;

    public override int Order => 400;

    public override void OnAttach(WorldContext worldContext)
    {
        base.OnAttach(worldContext);
        _spawnable.Clear();
        _spawnable.AddRange(AppContext.DataRepository.GetResourceList<EntityResource>()
            .Where(entity => entity.Spawnable && !entity.IsPlayerController)
            .OrderBy(entity => entity.ResourceId, StringComparer.Ordinal));
        if (_spawnable.Count == 0)
        {
            LogCat.Warn("[CreatureSpawn] no spawnable entity definitions found.");
        }
    }

    public override void OnTick(long deltaMs, long globalTick)
    {
        if (_spawnable.Count == 0)
        {
            return;
        }

        _elapsedMs += deltaMs;
        if (_elapsedMs < SpawnIntervalMs)
        {
            return;
        }

        _elapsedMs = 0;
        var playerEntity = GameWorld.PlayerEntity.GetValueOrDefault();
        if (!GameWorld.PlayerEntity.HasValue ||
            !Entities.IsAlive(playerEntity) ||
            !Entities.TryGetComponent<Transform2D>(playerEntity, out var playerTransform))
        {
            return;
        }

        _creatures.Clear();
        Entities.Query<CreatureComponent>(_creatures);
        var creatureCount = 0;
        foreach (var entity in _creatures)
        {
            if (Entities.IsAlive(entity) &&
                !Entities.TryGetComponent<PlayerComponent>(entity, out _))
            {
                creatureCount++;
            }
        }

        if (creatureCount >= MaxCreatures)
        {
            return;
        }

        var definition = _spawnable[Random.Shared.Next(_spawnable.Count)];
        var creature = CreatureComponent.From(definition, AppContext.DataRepository);
        var spawnPosition = FindSpawnPosition(playerTransform.Position, creature.BodySize);
        if (spawnPosition == null)
        {
            return;
        }

        var spawned = Entities.CreateEntity(new Transform2D
        {
            Position = spawnPosition.Value,
            PreviousPosition = spawnPosition.Value
        });
        Entities.AddComponent(spawned, new VelocityComponent());
        Entities.AddComponent(spawned, creature);
        Entities.AddComponent(spawned, new SpriteComponent
        {
            Size = creature.SpriteSize,
            Tint = creature.SpriteColor,
            ZOrder = creature.SpriteZOrder
        });
        LogCat.Info(
            $"[CreatureSpawn] spawn={definition.PackId}:{definition.ResourceId} " +
            $"health={creature.Health:F0} at=({spawnPosition.Value.X:F0},{spawnPosition.Value.Y:F0})");
    }

    private Vector2? FindSpawnPosition(Vector2 playerPosition, Size bodySize)
    {
        var playerTileX = FloorToInt(playerPosition.X / EngineConstant.TilePixelSize);
        var playerTileY = FloorToInt(playerPosition.Y / EngineConstant.TilePixelSize);
        for (var attempt = 0; attempt < 10; attempt++)
        {
            var tileX = playerTileX + Random.Shared.Next(-SpawnHorizontalRadiusTiles,
                SpawnHorizontalRadiusTiles + 1);
            for (var tileY = playerTileY + 4;
                 tileY >= playerTileY - SpawnVerticalSearchTiles;
                 tileY--)
            {
                var box = World.GetTileCollisionBox(new TileVector(tileX, tileY));
                if (box is not { } collisionBox ||
                    (collisionBox.Mask & TileCollisionMask.Top) == 0)
                {
                    continue;
                }

                return new Vector2(
                    (tileX + 0.5F) * EngineConstant.TilePixelSize,
                    collisionBox.Top + bodySize.Y * 0.5F + 1.0F);
            }
        }

        return null;
    }

    private static int FloorToInt(float value)
    {
        return (int)MathF.Floor(value);
    }
}

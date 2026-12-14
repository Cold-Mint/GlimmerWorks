using System.Numerics;
using GlimmerWorks.Engine;
using GlimmerWorks.Engine.Log;
using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Engine.World;
using GlimmerWorks.Engine.World.Ecs;
using GlimmerWorks.Game.Ecs.Components;
using GlimmerWorks.Game.World;
using JetBrains.Annotations;

namespace GlimmerWorks.Game.Ecs.systems;

/// <summary>
/// <para>
/// Spawns monsters from data-pack <see cref="SpawnRuleResource"/> entries. Each rule declares
/// the entity, population limit, spawn interval, group size, light range, biomes and the area
/// around the player where it may appear.
/// </para>
/// <para>
/// 根据数据包中的 <see cref="SpawnRuleResource"/> 生成怪物。每条规则声明实体、数量上限、
/// 生成间隔、群体数量、亮度范围、生物群系，以及玩家周围允许生成的区域。
/// </para>
/// </summary>
[UsedImplicitly]
public class MonsterSpawnSystem : GameSystem
{
    private readonly List<RuleRuntime> _rules = [];
    private readonly List<Entity> _creatures = [];
    private readonly Dictionary<string, int> _aliveCounts = [];

    private sealed class RuleRuntime(SpawnRuleResource rule, EntityResource entity)
    {
        public SpawnRuleResource Rule { get; } = rule;
        public EntityResource Entity { get; } = entity;
        public double ElapsedMs { get; set; }
    }

    public override int Order => 400;

    public override void OnAttach(WorldContext worldContext)
    {
        base.OnAttach(worldContext);
        _rules.Clear();

        foreach (var rule in AppContext.DataRepository.GetResourceList<SpawnRuleResource>()
                     .OrderBy(static rule => rule.ResourceId, StringComparer.Ordinal))
        {
            if (!rule.Entity.IsValid)
            {
                LogCat.Warn($"[MonsterSpawn] rule {rule.PackId}:{rule.ResourceId} has no entity.");
                continue;
            }

            var entity = AppContext.DataRepository.Get<EntityResource>(rule.Entity);
            if (entity == null ||
                entity.IsPlayerController ||
                !entity.Spawnable ||
                string.IsNullOrEmpty(entity.ResourceId))
            {
                LogCat.Warn(
                    $"[MonsterSpawn] rule {rule.PackId}:{rule.ResourceId} has no valid spawnable entity.");
                continue;
            }

            _rules.Add(new RuleRuntime(rule, entity));
        }

        if (_rules.Count == 0)
        {
            LogCat.Warn("[MonsterSpawn] no valid spawn rules found.");
        }
    }

    public override void OnTick(long deltaMs, long globalTick)
    {
        if (_rules.Count == 0 || deltaMs <= 0)
        {
            return;
        }

        var playerEntity = GameWorld.PlayerEntity.GetValueOrDefault();
        if (!GameWorld.PlayerEntity.HasValue ||
            !Entities.IsAlive(playerEntity) ||
            !Entities.TryGetComponent<Transform2D>(playerEntity, out var playerTransform) ||
            !Entities.TryGetComponent<CreatureComponent>(playerEntity, out var playerCreature) ||
            playerCreature.IsDead)
        {
            return;
        }

        UpdateAliveCounts();

        var timeOfDay = GameWorld.TimeOfDay;
        if (timeOfDay < 0.0F)
        {
            timeOfDay = World.Dimension.Lighting.StartTime;
        }

        foreach (var runtime in _rules)
        {
            runtime.ElapsedMs += deltaMs;
            if (!MatchesTime(runtime.Rule, timeOfDay))
            {
                continue;
            }

            var intervalMs = Math.Max(1, runtime.Rule.SpawnIntervalTicks) *
                             1000.0 / EngineConstant.TicksPerSecond;
            if (runtime.ElapsedMs < intervalMs)
            {
                continue;
            }

            runtime.ElapsedMs = 0.0;

            var key = EntityKey(runtime.Entity);
            var alive = _aliveCounts.GetValueOrDefault(key);
            var maxAlive = Math.Max(0, runtime.Rule.MaxAlive);
            if (alive >= maxAlive)
            {
                continue;
            }

            var groupMin = Math.Max(1, runtime.Rule.GroupMin);
            var groupMax = Math.Max(groupMin, runtime.Rule.GroupMax);
            var group = Random.Shared.Next(groupMin, groupMax + 1);
            for (var index = 0; index < group && alive < maxAlive; index++)
            {
                var spawnPosition = FindSpawnPosition(runtime.Rule, runtime.Entity,
                    playerTransform.Position);
                if (spawnPosition == null)
                {
                    break;
                }

                SpawnCreature(runtime.Entity, spawnPosition.Value);
                _aliveCounts[key] = ++alive;
                LogCat.Debug(
                    $"[MonsterSpawn] rule={runtime.Rule.ResourceId} " +
                    $"entity={runtime.Entity.ResourceId} " +
                    $"at=({spawnPosition.Value.X:F0},{spawnPosition.Value.Y:F0})");
            }
        }
    }

    private void UpdateAliveCounts()
    {
        _aliveCounts.Clear();
        _creatures.Clear();
        Entities.Query<CreatureComponent>(_creatures);
        foreach (var entity in _creatures)
        {
            if (!Entities.IsAlive(entity) ||
                Entities.TryGetComponent<PlayerComponent>(entity, out _) ||
                !Entities.TryGetComponent<CreatureComponent>(entity, out var creature) ||
                creature.IsDead)
            {
                continue;
            }

            var key = EntityKey(creature.Definition);
            _aliveCounts[key] = _aliveCounts.GetValueOrDefault(key) + 1;
        }
    }

    private Vector2? FindSpawnPosition(SpawnRuleResource rule, EntityResource definition,
        Vector2 playerPosition)
    {
        var bodySize = new Size(
            Math.Max(1, (int)MathF.Round(definition.BodySize.X)),
            Math.Max(1, (int)MathF.Round(definition.BodySize.Y)));
        var playerTileX = FloorToInt(playerPosition.X / EngineConstant.TilePixelSize);
        var playerTileY = FloorToInt(playerPosition.Y / EngineConstant.TilePixelSize);
        var minDistance = MathF.Max(0.0F, rule.MinPlayerDistanceTiles);
        var maxDistance = MathF.Max(minDistance, rule.MaxPlayerDistanceTiles);
        var maxRadius = Math.Clamp((int)MathF.Ceiling(maxDistance), 1, 64);
        var verticalRange = Math.Clamp(rule.VerticalRangeTiles, 0, 32);
        var attempts = Math.Max(16, maxRadius * 2);

        for (var attempt = 0; attempt < attempts; attempt++)
        {
            var dx = Random.Shared.Next(-maxRadius, maxRadius + 1);
            var dy = Random.Shared.Next(-verticalRange, verticalRange + 1);
            var distance = MathF.Sqrt(dx * dx + dy * dy);
            if (distance < minDistance || distance > maxDistance)
            {
                continue;
            }

            var spawnTile = new TileVector(playerTileX + dx, playerTileY + dy);
            if (!World.IsTileInsideWorld(spawnTile) ||
                World.GetChunk(spawnTile.ToChunkVertex()) == null ||
                spawnTile.Y <= 0)
            {
                continue;
            }

            var groundTile = new TileVector(spawnTile.X, spawnTile.Y - 1);
            if (World.GetTileCollisionBox(groundTile) is not { } groundBox ||
                (groundBox.Mask & TileCollisionMask.Top) == 0)
            {
                continue;
            }

            if (!HasBodySpace(spawnTile, bodySize, groundBox) ||
                !MatchesBiome(rule, groundTile) ||
                !MatchesLight(rule, spawnTile))
            {
                continue;
            }

            return new Vector2(
                (spawnTile.X + 0.5F) * EngineConstant.TilePixelSize,
                groundBox.Top + bodySize.Y * 0.5F + 1.0F);
        }

        return null;
    }

    private bool HasBodySpace(TileVector spawnTile, Size bodySize, TileCollisionBox groundBox)
    {
        var centerX = (spawnTile.X + 0.5F) * EngineConstant.TilePixelSize;
        var left = centerX - bodySize.X * 0.5F;
        var right = centerX + bodySize.X * 0.5F;
        var bottom = groundBox.Top + 1.0F;
        var top = bottom + bodySize.Y;
        var minTileX = FloorToInt(left / EngineConstant.TilePixelSize);
        var maxTileX = FloorToInt(right / EngineConstant.TilePixelSize);
        var minTileY = FloorToInt(bottom / EngineConstant.TilePixelSize);
        var maxTileY = FloorToInt(top / EngineConstant.TilePixelSize);

        for (var tileY = minTileY; tileY <= maxTileY; tileY++)
        {
            for (var tileX = minTileX; tileX <= maxTileX; tileX++)
            {
                if (World.GetTileCollisionBox(new TileVector(tileX, tileY)) is not { } box)
                {
                    continue;
                }

                if (box.Left < right && box.Right > left &&
                    box.Bottom < top && box.Top > bottom)
                {
                    return false;
                }
            }
        }

        return true;
    }

    private static bool MatchesTime(SpawnRuleResource rule, float timeOfDay)
    {
        return TimeOfDayWindow.Contains(timeOfDay, rule.MinTime, rule.MaxTime);
    }

    private bool MatchesBiome(SpawnRuleResource rule, TileVector groundTile)
    {
        if (rule.Biomes.Count == 0)
        {
            return true;
        }

        var biome = World.GetTileStatus(groundTile, TileLayerTypes.Ground)?.BiomeResource;
        if (biome == null)
        {
            return false;
        }

        foreach (var allowed in rule.Biomes)
        {
            if (string.Equals(allowed.TargetPackId, biome.PackId, StringComparison.Ordinal) &&
                string.Equals(allowed.ResourceId, biome.ResourceId, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private bool MatchesLight(SpawnRuleResource rule, TileVector tile)
    {
        if (!AppContext.GameConfig.Lighting.Enabled || !World.Dimension.Lighting.Enabled)
        {
            return true;
        }

        var frame = GameWorld.Lighting.Current;
        if (frame.IsEmpty)
        {
            return false;
        }

        var x = tile.X - frame.OriginTileX;
        var yFromBottom = tile.Y - frame.OriginTileY;
        if (x < 0 || x >= frame.WidthTiles || yFromBottom < 0 || yFromBottom >= frame.HeightTiles)
        {
            return false;
        }

        // Texture rows run from the top world row down to the bottom row.
        // 纹理行从世界顶行向下排列到底行。
        var pixelRow = frame.HeightTiles - 1 - yFromBottom;
        var offset = (pixelRow * frame.WidthTiles + x) * 4;
        var pixels = frame.GameplayPixels;
        if (offset < 0 || offset + 3 >= pixels.Length)
        {
            return false;
        }

        var maxChannel = Math.Max(pixels[offset],
            Math.Max(pixels[offset + 1], pixels[offset + 2]));
        var level = (int)MathF.Round(maxChannel / 255.0F * LightEmissionDefinition.MaxLevel);
        var minLight = Math.Clamp(Math.Min(rule.MinLight, rule.MaxLight), 0,
            LightEmissionDefinition.MaxLevel);
        var maxLight = Math.Clamp(Math.Max(rule.MinLight, rule.MaxLight), 0,
            LightEmissionDefinition.MaxLevel);
        return level >= minLight && level <= maxLight;
    }

    private void SpawnCreature(EntityResource definition, Vector2 position)
    {
        var creature = CreatureComponent.From(definition, AppContext.DataRepository);
        var ai = CreatureAiComponent.From(definition);
        var heldItem = CreatureHeldItemComponent.TryCreate(AppContext, definition);

        var spawned = Entities.CreateEntity(new Transform2D
        {
            Position = position,
            PreviousPosition = position
        });
        Entities.AddComponent(spawned, new VelocityComponent());
        Entities.AddComponent(spawned, creature);
        Entities.AddComponent(spawned, new SpriteComponent
        {
            Size = creature.SpriteSize,
            Tint = creature.SpriteColor,
            ZOrder = creature.SpriteZOrder
        });

        if (ai.Enabled)
        {
            Entities.AddComponent(spawned, ai);
        }

        if (heldItem is { } held)
        {
            Entities.AddComponent(spawned, held);
        }
    }

    private static string EntityKey(ResourceRef reference)
    {
        return $"{reference.TargetPackId}:{reference.ResourceId}";
    }

    private static string EntityKey(EntityResource entity)
    {
        return $"{entity.PackId}:{entity.ResourceId}";
    }

    private static int FloorToInt(float value)
    {
        return (int)MathF.Floor(value);
    }
}

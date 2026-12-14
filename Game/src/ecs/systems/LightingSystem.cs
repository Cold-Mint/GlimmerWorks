using System.Diagnostics;
using System.Numerics;
using GlimmerWorks.Engine;
using GlimmerWorks.Engine.Items;
using GlimmerWorks.Engine.Log;
using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Engine.World;
using GlimmerWorks.Engine.World.Ecs;
using GlimmerWorks.Game.Ecs.Components;
using GlimmerWorks.Game.Graphics;
using GlimmerWorks.Game.Graphics.Rendering;
using GlimmerWorks.Game.Graphics.Uniform;
using GlimmerWorks.Game.World;
using GlimmerWorks.Game.World.Lighting;
using JetBrains.Annotations;

namespace GlimmerWorks.Game.Ecs.systems;

/// <summary>
/// <para>
/// Builds the tile light map on the tick thread and draws the multiply composite on
/// the render thread. The render thread only reads immutable snapshots.
/// </para>
/// <para>
/// 在 Tick 线程构建瓦片光照图，并在渲染线程绘制 Multiply 合成。渲染线程只读取不可变快照。
/// </para>
/// </summary>
[UsedImplicitly]
public class LightingSystem : GameSystem
{
    private const int MarginTiles = LightEmissionDefinition.MaxLevel;
    private const int RebuildIntervalTicks = 2;

    private readonly List<LightSource> _dynamicSources = [];
    private readonly List<Entity> _droppedItemEntities = [];
    private readonly List<Entity> _creatureEntities = [];
    private readonly List<Entity> _projectileEntities = [];
    private readonly Dictionary<ItemResource, ResolvedLightEmission> _itemLightCache = [];
    private readonly Dictionary<EntityResource, ResolvedLightEmission> _entityLightCache = [];

    private TileLightResolver? _tileResolver;
    private LightGridBuilder? _gridBuilder;
    private TerrainSurfaceSampler? _surfaceSampler;
    private bool _loggedFirstFrame;
    private bool _prewarmedTileLights;
    private long _rebuildCount;
    private double _rebuildTotalMilliseconds;
    private int _rebuildIntervalTicks = RebuildIntervalTicks;

    public override int Order => 700;

    public override IReadOnlyList<Type> DependentComponents { get; } =
        [typeof(CameraComponent), typeof(Transform2D)];

    public override void OnTick(long deltaMs, long globalTick)
    {
        if (!AppContext.GameConfig.Lighting.Enabled || !World.Dimension.Lighting.Enabled)
        {
            return;
        }

        EnsureInitialized();

        AdvanceClock(deltaMs);
        if (globalTick % _rebuildIntervalTicks != 0)
        {
            return;
        }

        var cameraEntity = GameWorld.CameraEntity.GetValueOrDefault();
        if (!GameWorld.CameraEntity.HasValue ||
            !Entities.IsAlive(cameraEntity) ||
            !Entities.TryGetComponent<Transform2D>(cameraEntity, out var cameraTransform) ||
            !Entities.TryGetComponent<CameraComponent>(cameraEntity, out var camera))
        {
            return;
        }

        var zoom = camera.Zoom > 0.0001F ? camera.Zoom : 1.0F;
        var viewSize = RuntimeUniformState.ViewSize;
        var viewWidth = viewSize.X > 0.0F ? viewSize.X : AppContext.GameConfig.Window.Width;
        var viewHeight = viewSize.Y > 0.0F ? viewSize.Y : AppContext.GameConfig.Window.Height;
        if (viewWidth <= 0.0F || viewHeight <= 0.0F)
        {
            return;
        }

        var halfWidth = viewWidth * 0.5F / zoom;
        var halfHeight = viewHeight * 0.5F / zoom;
        var cameraPosition = cameraTransform.Position;

        var minTileX = System.Math.Max(World.WorldMinTileX,
            FloorToInt((cameraPosition.X - halfWidth) / EngineConstant.TilePixelSize) - MarginTiles);
        var maxTileX = System.Math.Min(World.WorldMaxTileX,
            FloorToInt((cameraPosition.X + halfWidth - 0.001F) / EngineConstant.TilePixelSize) + MarginTiles);
        var minTileY = System.Math.Max(0,
            FloorToInt((cameraPosition.Y - halfHeight) / EngineConstant.TilePixelSize) - MarginTiles);
        var maxTileY = System.Math.Min(World.WorldSettings.Height - 1,
            FloorToInt((cameraPosition.Y + halfHeight - 0.001F) / EngineConstant.TilePixelSize) + MarginTiles);

        // Align the light grid to chunk boundaries so its texture size is stable
        // while the camera moves inside a chunk.
        minTileX = System.Math.Max(World.WorldMinTileX, FloorToChunk(minTileX));
        maxTileX = System.Math.Min(World.WorldMaxTileX, CeilToChunk(maxTileX));
        minTileY = System.Math.Max(0, FloorToChunk(minTileY));
        maxTileY = System.Math.Min(World.WorldSettings.Height - 1, CeilToChunk(maxTileY));
        if (minTileX > maxTileX || minTileY > maxTileY)
        {
            return;
        }

        GatherDynamicSources();

        var start = Stopwatch.GetTimestamp();
        var frame = _gridBuilder!.Build(
            World,
            _surfaceSampler!,
            World.Dimension.Lighting,
            GameWorld.TimeOfDay,
            (float)(start / (double)Stopwatch.Frequency),
            _dynamicSources,
            GameWorld.Lighting.Current,
            AppContext.GameConfig.Lighting.Brightness,
            minTileX,
            minTileY,
            maxTileX - minTileX + 1,
            maxTileY - minTileY + 1);

        var elapsed = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        var cellCount = frame.WidthTiles * frame.HeightTiles;
        GameWorld.Lighting.LastRebuildMilliseconds = elapsed;
        GameWorld.Lighting.LastCellCount = cellCount;
        GameWorld.Lighting.TimeOfDay = GameWorld.TimeOfDay;
        GameWorld.Lighting.Publish(frame);

        // Degrade gracefully on very large windows or when zoomed far out.
        // 在超大窗口或远距离缩放时降低刷新频率。
        _rebuildIntervalTicks = cellCount switch
        {
            > 60000 => RebuildIntervalTicks * 4,
            > 30000 => RebuildIntervalTicks * 2,
            _ => RebuildIntervalTicks
        };

        _rebuildCount++;
        _rebuildTotalMilliseconds += elapsed;
        GameWorld.Lighting.AverageRebuildMilliseconds =
            _rebuildTotalMilliseconds / System.Math.Max(1, _rebuildCount);

        if (!_loggedFirstFrame)
        {
            _loggedFirstFrame = true;
            LogCat.Debug(
                $"[Lighting] grid={frame.WidthTiles}x{frame.HeightTiles} " +
                $"origin=({frame.OriginTileX},{frame.OriginTileY}) " +
                $"cells={GameWorld.Lighting.LastCellCount} " +
                $"rebuild={elapsed:F2}ms time={GameWorld.TimeOfDay:F3}");
        }
        else if (_rebuildCount % 100 == 0)
        {
            LogCat.Debug(
                $"[Lighting] rebuild avg={GameWorld.Lighting.AverageRebuildMilliseconds:F2}ms " +
                $"last={elapsed:F2}ms cells={frame.WidthTiles * frame.HeightTiles} " +
                $"fill={_gridBuilder!.LastFillMilliseconds:F2} " +
                $"sky={_gridBuilder.LastSkyMilliseconds:F2} " +
                $"propagate={_gridBuilder.LastPropagateMilliseconds:F2} " +
                $"write={_gridBuilder.LastWriteMilliseconds:F2} time={GameWorld.TimeOfDay:F3}");
        }
    }

    public override void OnDraw(Renderer2D renderer)
    {
        if (!AppContext.GameConfig.Lighting.Enabled || !World.Dimension.Lighting.Enabled)
        {
            return;
        }

        renderer.DrawLightMap(GameWorld.Lighting.Current);
    }

    private void EnsureInitialized()
    {
        _tileResolver ??= new TileLightResolver(AppContext);
        _gridBuilder ??= new LightGridBuilder(_tileResolver);
        _surfaceSampler ??= new TerrainSurfaceSampler(AppContext, World.Dimension, World.WorldSettings);

        if (_prewarmedTileLights)
        {
            return;
        }

        _prewarmedTileLights = true;
        foreach (var tile in AppContext.DataRepository.GetResourceList<TileResource>())
        {
            var info = _tileResolver.GetInfo(tile);
            if (info.Light.IsEmitting || info.Opacity > 0)
            {
                LogCat.Debug(
                    $"[Lighting] tile {tile.PackId}:{tile.ResourceId} " +
                    $"light={info.Light.Level} opacity={info.Opacity}");
            }
        }
    }

    private void AdvanceClock(long deltaMs)
    {
        var lighting = World.Dimension.Lighting;
        var time = GameWorld.TimeOfDay;
        if (time < 0.0F)
        {
            time = lighting.StartTime;
        }

        if (lighting.DayLengthSeconds > 0.0001F && deltaMs > 0)
        {
            time += deltaMs / 1000.0F / lighting.DayLengthSeconds;
        }

        time %= 1.0F;
        if (time < 0.0F)
        {
            time += 1.0F;
        }

        GameWorld.TimeOfDay = time;
    }

    private void GatherDynamicSources()
    {
        _dynamicSources.Clear();

        var playerEntity = GameWorld.PlayerEntity.GetValueOrDefault();
        var playerTransform = default(Transform2D);
        var hasPlayer = GameWorld.PlayerEntity.HasValue &&
                        Entities.IsAlive(playerEntity) &&
                        Entities.TryGetComponent<Transform2D>(playerEntity, out playerTransform);
        if (hasPlayer)
        {
            AddSource(playerTransform, ResolveItemLight(GameWorld.Inventory.SelectedItem), playerEntity.Id);
            if (Entities.TryGetComponent<CreatureComponent>(playerEntity, out var playerCreature))
            {
                AddSource(playerTransform, ResolveEntityLight(playerCreature), playerEntity.Id + 17);
            }
        }

        _droppedItemEntities.Clear();
        Entities.Query<Transform2D, DroppedItemComponent>(_droppedItemEntities);
        foreach (var entity in _droppedItemEntities)
        {
            if (!Entities.TryGetComponent<Transform2D>(entity, out var transform) ||
                !Entities.TryGetComponent<DroppedItemComponent>(entity, out var drop))
            {
                continue;
            }

            AddSource(transform, ResolveItemLight(drop.Stack), entity.Id);
        }

        _creatureEntities.Clear();
        Entities.Query<Transform2D, CreatureComponent>(_creatureEntities);
        foreach (var entity in _creatureEntities)
        {
            if (entity == playerEntity ||
                !Entities.TryGetComponent<Transform2D>(entity, out var transform) ||
                !Entities.TryGetComponent<CreatureComponent>(entity, out var creature))
            {
                continue;
            }

            AddSource(transform, ResolveEntityLight(creature), entity.Id);
        }

        _projectileEntities.Clear();
        Entities.Query<Transform2D, ProjectileComponent>(_projectileEntities);
        foreach (var entity in _projectileEntities)
        {
            if (!Entities.TryGetComponent<Transform2D>(entity, out var transform) ||
                !Entities.TryGetComponent<ProjectileComponent>(entity, out var projectile) ||
                !projectile.Light.IsEmitting)
            {
                continue;
            }

            AddSource(transform, projectile.Light, entity.Id);
        }
    }

    private void AddSource(Transform2D transform, ResolvedLightEmission light, int phaseSeed)
    {
        if (!light.IsEmitting)
        {
            return;
        }

        var tileX = FloorToInt(transform.Position.X / EngineConstant.TilePixelSize);
        var tileY = FloorToInt(transform.Position.Y / EngineConstant.TilePixelSize);
        _dynamicSources.Add(new LightSource(tileX, tileY, light,
            PhaseFromSeed(phaseSeed)));
    }

    private ResolvedLightEmission ResolveItemLight(BaseItem? item)
    {
        if (item == null)
        {
            return ResolvedLightEmission.None;
        }

        var definition = item.Definition;
        if (_itemLightCache.TryGetValue(definition, out var cached))
        {
            return cached;
        }

        ResolvedLightEmission light;
        if (!string.IsNullOrWhiteSpace(definition.LightRef.ResourceId) || definition.Light.IsEmitting)
        {
            light = LightDefinitionResolver.Resolve(AppContext, definition.Light, definition.LightRef,
                definition.PackId, $"Item '{definition.PackId}:{definition.ResourceId}'");
        }
        else if (definition.Light.IsDisabled)
        {
            light = ResolvedLightEmission.None;
        }
        else
        {
            light = ResolvedLightEmission.None;
            foreach (var layer in item.GetMaterialLayers())
            {
                var result = AppContext.AssetsPackManager.FindAsset<Material>(AppContext, layer.Material);
                if (result.Exist && result.Result != null)
                {
                    ConsiderLight(result.Result.Light, ref light);
                }
            }
        }

        _itemLightCache[definition] = light;
        return light;
    }

    private ResolvedLightEmission ResolveEntityLight(CreatureComponent creature)
    {
        var resource = AppContext.DataRepository.Get<EntityResource>(creature.Definition);
        if (resource == null)
        {
            return ResolvedLightEmission.None;
        }

        if (_entityLightCache.TryGetValue(resource, out var cached))
        {
            return cached;
        }

        ResolvedLightEmission light;
        if (!string.IsNullOrWhiteSpace(resource.LightRef.ResourceId) || resource.Light.IsEmitting)
        {
            light = LightDefinitionResolver.Resolve(AppContext, resource.Light, resource.LightRef,
                resource.PackId, $"Entity '{resource.PackId}:{resource.ResourceId}'");
        }
        else if (resource.Light.IsDisabled || !creature.Material.IsValid)
        {
            light = ResolvedLightEmission.None;
        }
        else
        {
            var result = AppContext.AssetsPackManager.FindAsset<Material>(AppContext, creature.Material);
            light = result.Exist && result.Result != null
                ? result.Result.Light
                : ResolvedLightEmission.None;
        }

        _entityLightCache[resource] = light;
        return light;
    }

    private static void ConsiderLight(ResolvedLightEmission candidate, ref ResolvedLightEmission best)
    {
        if (!candidate.IsEmitting)
        {
            return;
        }

        if (candidate.Level > best.Level ||
            (candidate.Level == best.Level && candidate.Brightness > best.Brightness))
        {
            best = candidate;
        }
    }

    private static float PhaseFromSeed(int seed)
    {
        var hash = (uint)seed * 2654435761u;
        return (hash & 0xFFFF) / 65535.0F * System.MathF.Tau;
    }

    private static int FloorToInt(float value)
    {
        return (int)System.MathF.Floor(value);
    }

    private static int FloorToChunk(int tile)
    {
        return (int)System.MathF.Floor(tile / (float)EngineConstant.ChunkEdgeTiles) *
               EngineConstant.ChunkEdgeTiles;
    }

    private static int CeilToChunk(int tile)
    {
        return ((int)System.MathF.Floor(tile / (float)EngineConstant.ChunkEdgeTiles) + 1) *
               EngineConstant.ChunkEdgeTiles - 1;
    }
}

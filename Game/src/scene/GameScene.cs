using System.Numerics;
using GlimmerWorks.Engine;
using GlimmerWorks.Engine.Log;
using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Engine.World;
using GlimmerWorks.Engine.World.Ecs;
using GlimmerWorks.Game.Ecs;
using GlimmerWorks.Game.Ecs.Components;
using GlimmerWorks.Game.Ecs.systems;
using GlimmerWorks.Game.Graphics.Rendering;
using GlimmerWorks.Game.Items;
using GlimmerWorks.Game.Save;
using GlimmerWorks.Game.Widgets;
using GlimmerWorks.Game.World;
using Myra.Graphics2D.UI;
using SDL3;

namespace GlimmerWorks.Game.Scene;

public class GameScene(GameAppContext appContext, DimensionResource startingDimension, WorldSettings settings,
    SaveLoadResult? save = null)
    : BaseScene(appContext)
{
    private readonly GameWorldContext _worldContext = new(settings, appContext, startingDimension);
    private readonly SaveLoadResult? _save = save;
    private readonly string _saveSlotId = save?.SlotId ?? Guid.NewGuid().ToString("N");
    private readonly long _saveCreatedAtUtcTicks =
        save is { Manifest.CreatedAtUtcTicks: > 0 }
            ? save.Manifest.CreatedAtUtcTicks
            : DateTime.UtcNow.Ticks;
    private int _saveRequested;
    private int _exitAfterSave;
    private bool _created;

    /// <summary>
    /// <para>The world is centered on X = 0, so the player starts at tile X = 0.</para>
    /// <para>世界以 X = 0 为中心，因此玩家从瓦片 X = 0 开始。</para>
    /// </summary>
    private const int SpawnTileX = 0;

    protected override Color ClearColor => new(92, 148, 196);

    public override void OnCreate()
    {
        base.OnCreate();
        if (_created)
        {
            LogCat.Warn("[GameScene] OnCreate called more than once; skipping duplicate initialization.");
            return;
        }

        _created = true;
        if (AppContext.Ui != null)
        {
            AppContext.Ui.LetSceneHandleWheel = true;
        }

        LogCat.Debug("[GameScene] OnCreate");

        var playerDefinition = FindPlayerEntityDefinition();
        var playerBodyHeight = MathF.Max(1.0F, playerDefinition.BodySize.Y);
        Vector2 spawnPosition;
        if (_save == null)
        {
            // Generate the terrain around the spawn point before the player is placed.
            // 在放置玩家之前生成出生点附近的地形。
            _worldContext.DimensionRuntime.GenerateTerrain(AppContext, startingDimension,
                new TerrainVertexVector(0, 0), settings);
            spawnPosition = FindSpawnPosition(playerBodyHeight);
        }
        else
        {
            spawnPosition = new Vector2(_save.Player.X, _save.Player.Y);
        }

        _worldContext.PlayerSpawnPosition = spawnPosition;
        var playerEntity = CreatePlayer(spawnPosition, playerDefinition);
        AppContext.Audio.PlayMusic(startingDimension.Music);
        if (_save == null)
        {
            CreateStartingInventory();
        }
        else
        {
            SaveGameMapper.RestorePlayer(AppContext, _worldContext, _save.Player);
            if (_save.Dimension != null)
            {
                SaveGameMapper.RestoreDimension(AppContext, _worldContext, _save.Dimension);
            }
        }

        CreateCamera(playerEntity, spawnPosition);
        CreateTileLayers();

        // Activate systems immediately so the first frame has input and rendering.
        // 立即激活系统，保证第一帧就有输入与渲染。
        _worldContext.SystemScheduler.NeedActivate(_worldContext);

        // Compose the debug panel, tool window, hotbar and drag layer under one UI root.
        // 把调试面板、工具窗口、快捷栏和拖拽层组合到同一个 UI 根节点下。
        var activatedSystems = _worldContext.SystemScheduler.GetActivatedSystemList();
        var debugPanel = activatedSystems.OfType<DebugPanelSystem>().FirstOrDefault();
        var hotbar = activatedSystems.OfType<HotbarSystem>().FirstOrDefault();
        var toolWindow = activatedSystems.OfType<ToolWindowSystem>().FirstOrDefault();
        var vitalHud = activatedSystems.OfType<VitalHudSystem>().FirstOrDefault();
        var damageFeedback = activatedSystems.OfType<CombatFeedbackSystem>().FirstOrDefault();
        var uiRoot = new PassthroughPanel
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch
        };
        if (debugPanel?.Overlay != null)
        {
            uiRoot.Widgets.Add(debugPanel.Overlay);
        }

        if (toolWindow?.Overlay != null)
        {
            uiRoot.Widgets.Add(toolWindow.Overlay);
        }

        if (hotbar?.Overlay != null)
        {
            uiRoot.Widgets.Add(hotbar.Overlay);
        }

        if (vitalHud?.Overlay != null)
        {
            uiRoot.Widgets.Add(vitalHud.Overlay);
        }

        if (damageFeedback?.Overlay != null)
        {
            uiRoot.Widgets.Add(damageFeedback.Overlay);
        }

        uiRoot.Widgets.Add(_worldContext.DragController.Layer);

        SetWidget(uiRoot);

        var spawnTile = new TileVector(
            (int)(spawnPosition.X / EngineConstant.TilePixelSize),
            (int)(spawnPosition.Y / EngineConstant.TilePixelSize));
        _worldContext.EnsureChunk(spawnTile.ToChunkVertex());

        // The spawn point is an air tile above the surface. The chunk containing
        // the ground can be a different chunk, so load it (and its immediate
        // neighbors) before the first frame to avoid a blue-screen start.
        // 出生点是地面上方的空气格，地面可能在另一个区块里。第一帧前预加载
        // 脚下及左右相邻的区块，避免启动时只有蓝屏。
        var groundTile = new TileVector(spawnTile.X, Math.Max(0, spawnTile.Y - 1));
        var groundChunk = groundTile.ToChunkVertex();
        for (var offset = -1; offset <= 1; offset++)
        {
            _worldContext.EnsureChunk(new ChunkVertexVector(
                groundChunk.X + offset * EngineConstant.ChunkEdgeTiles,
                groundChunk.Y));
        }

        if (_worldContext.TimeOfDay < 0.0F)
        {
            _worldContext.TimeOfDay = startingDimension.Lighting.StartTime;
        }
    }

    public override bool OnBackRequested()
    {
        var systems = _worldContext.SystemScheduler.GetActivatedSystemList();
        var toolWindow = systems.OfType<ToolWindowSystem>().FirstOrDefault();
        if (toolWindow is { IsOpen: true })
        {
            toolWindow.Close();
            return true;
        }

        // Save on the tick thread first, then pop the scene from that thread.
        // 先在 Tick 线程保存，再由 Tick 线程请求退出场景。
        Interlocked.Exchange(ref _exitAfterSave, 1);
        Interlocked.Exchange(ref _saveRequested, 1);
        return true;
    }

    public override void OnTick(long deltaMs, long globalTick)
    {
        _worldContext.SystemScheduler.NeedActivate(_worldContext);
        foreach (var system in _worldContext.SystemScheduler.GetActivatedSystemList())
        {
            system.OnTick(deltaMs, globalTick);
        }

        if (Interlocked.Exchange(ref _saveRequested, 0) != 0)
        {
            SaveNow();
            if (Interlocked.Exchange(ref _exitAfterSave, 0) != 0)
            {
                AppContext.SceneStack.AddTask(new SceneStackTask { Type = StackType.Pop });
            }
        }
    }

    protected override void OnDraw(Renderer2D renderer)
    {
        foreach (var system in _worldContext.SystemScheduler.GetActivatedSystemList())
        {
            if (system is not GameSystem gameSystem)
            {
                continue;
            }

            gameSystem.OnDraw(renderer);
        }
    }

    public override bool Input(SDL.Event sdlEvent)
    {
        if ((SDL.EventType)sdlEvent.Type == SDL.EventType.KeyDown &&
            sdlEvent.Key.Scancode == SDL.Scancode.F5 &&
            !sdlEvent.Key.Repeat)
        {
            Interlocked.Exchange(ref _saveRequested, 1);
            LogCat.Info("[Save] save requested");
            return true;
        }

        if ((SDL.EventType)sdlEvent.Type == SDL.EventType.KeyDown &&
            sdlEvent.Key.Scancode == SDL.Scancode.F6 &&
            !sdlEvent.Key.Repeat)
        {
            AddCircuitTestKit();
            LogCat.Info("[Debug] circuit test kit added to backpack");
            return true;
        }

        foreach (var system in _worldContext.SystemScheduler.GetActivatedSystemList())
        {
            if (system is not GameSystem gameSystem)
            {
                continue;
            }

            if (gameSystem.Input(sdlEvent))
            {
                return true;
            }
        }

        return false;
    }

    private void SaveNow()
    {
        try
        {
            var playerEntity = _worldContext.PlayerEntity.GetValueOrDefault();
            if (!_worldContext.PlayerEntity.HasValue ||
                !_worldContext.EntityManager.IsAlive(playerEntity) ||
                !_worldContext.EntityManager.TryGetComponent<Transform2D>(playerEntity, out var transform))
            {
                LogCat.Warn("[Save] skipped: player entity is missing");
                return;
            }

            var player = SaveGameMapper.CapturePlayer(_worldContext, transform.Position);
            var dimension = SaveGameMapper.CaptureDimension(_worldContext, startingDimension);
            var manifest = new SaveManifest
            {
                SlotId = _saveSlotId,
                WorldName = settings.WorldName,
                Seed = settings.Seed,
                Width = settings.Width,
                Height = settings.Height,
                ActiveDimensionPackId = startingDimension.PackId,
                ActiveDimensionResourceId = startingDimension.ResourceId,
                CreatedAtUtcTicks = _saveCreatedAtUtcTicks
            };
            SaveGameService.Save(AppContext, manifest, player, dimension);
        }
        catch (Exception exception)
        {
            LogCat.Error($"[Save] failed to build save data: {exception}");
        }
    }

    public override void OnDestroy()
    {
        // The tick thread may still be inside OnTick here. Dispose the world only
        // after the tick thread has stopped.
        // Tick 线程可能仍在执行 OnTick，等 Tick 线程停止后再释放世界。
        if (AppContext.Ui != null)
        {
            AppContext.Ui.LetSceneHandleWheel = false;
        }

        AppContext.Audio.StopMusic();
        _worldContext.DragController.Dispose();
        AppContext.DeferDispose(_worldContext);
        base.OnDestroy();
    }

    /// <summary>
    /// <para>Find the topmost solid tile at the spawn column and place the player above it.</para>
    /// <para>在出生点所在列找到最高的实心瓦片，并把玩家放在其上方。</para>
    /// </summary>
    private Vector2 FindSpawnPosition(float playerBodyHeight)
    {
        var maxTileY = Math.Max(0, settings.Height - 1);
        var minTileY = 0;
        if (startingDimension.MaxPeakRatio > 0.0F &&
            startingDimension.MaxPeakRatio >= startingDimension.MinPeakRatio)
        {
            // The terrain surface is generated from these ratios, so scanning the
            // whole world height would generate unnecessary terrain sets.
            // 地表高度由这两个比例决定，扫描整个世界高度会生成不必要的地形集合。
            maxTileY = Math.Min(maxTileY,
                (int)MathF.Ceiling(settings.Height * startingDimension.MaxPeakRatio) + 1);
            minTileY = Math.Max(minTileY,
                (int)MathF.Floor(settings.Height * startingDimension.MinPeakRatio) - 1);
        }

        for (var tileY = maxTileY; tileY >= minTileY; tileY--)
        {
            var tile = new TileVector(SpawnTileX, tileY);
            var collisionBox = _worldContext.GetTileCollisionBox(tile);
            if (collisionBox is not { } box || (box.Mask & TileCollisionMask.Top) == 0)
            {
                continue;
            }

            var surfaceTop = box.Top;
            return new Vector2(SpawnTileX * (float)EngineConstant.TilePixelSize,
                surfaceTop + playerBodyHeight * 0.5F + 0.01F);
        }

        return new Vector2(SpawnTileX * (float)EngineConstant.TilePixelSize,
            maxTileY * (float)EngineConstant.TilePixelSize * 0.5F);
    }

    private void CreateStartingInventory()
    {
        // New games start with an empty hotbar and a backpack containing a small
        // circuit/rotation test kit. The player can still fall back to bare-handed mining.
        // 新游戏使用空的快捷栏，背包中放入一小套电路/旋转测试物品。玩家仍可徒手挖掘。
        var inventory = _worldContext.Inventory;
        inventory.Clear();
        inventory.SelectedIndex = 0;

        AddCircuitTestKit();
    }

    /// <summary>
    /// <para>Add the circuit/rotation test kit to the backpack. Also bound to F6 for existing saves.</para>
    /// <para>把电路/旋转测试套件放入背包。旧存档可用 F6 再次添加。</para>
    /// </summary>
    private void AddCircuitTestKit()
    {
        var inventory = _worldContext.Inventory;
        AddTestItem(inventory, "circuits", "tile_item", "wire_item", 64);
        AddTestItem(inventory, "circuits", "tile_item", "power_wire_item", 64);
        AddTestItem(inventory, "circuits", "tile_item", "and_gate_item", 16);
        AddTestItem(inventory, "circuits", "tile_item", "or_gate_item", 16);
        AddTestItem(inventory, "circuits", "tile_item", "not_gate_item", 16);
        AddTestItem(inventory, "circuits", "tile_item", "switch_item", 16);
        AddTestItem(inventory, "circuits", "tile_item", "lamp_item", 16);
        AddTestItem(inventory, "circuits", "wire_cutter", "signal_pliers", 1);
        AddTestItem(inventory, "circuits", "wire_cutter", "electrician_pliers", 1);
        AddTestItem(inventory, "glimmerworks", "material_item", "copper_ingot", 64);
        AddTestItem(inventory, "glimmerworks", "tile_item", "large_block_item", 4);
    }

    private void AddTestItem(PlayerInventory inventory, string packId, string resourceType,
        string resourceId, int count)
    {
        var reference = new ResourceRef
        {
            RequesterPackId = packId,
            TargetPackId = packId,
            ResourceType = resourceType,
            ResourceId = resourceId
        };
        var item = ItemFactory.Create(AppContext, reference, count);
        if (item == null)
        {
            LogCat.Warn($"[GameScene] test item not found: {packId}:{resourceType}:{resourceId}");
            return;
        }

        if (!inventory.TryAddToBackpack(item))
        {
            LogCat.Warn($"[GameScene] backpack full while adding test item: {packId}:{resourceId}");
        }
    }

    private EntityResource FindPlayerEntityDefinition()
    {
        var entities = AppContext.DataRepository.GetResourceList<EntityResource>().ToArray();
        var definition = entities.FirstOrDefault(entity => entity.IsPlayerController) ??
                         entities.FirstOrDefault(entity =>
                             string.Equals(entity.ResourceId, "player", StringComparison.OrdinalIgnoreCase));
        if (definition != null)
        {
            return definition;
        }

        LogCat.Warn("[GameScene] no player entity definition found; using defaults.");
        return new EntityResource
        {
            ResourceId = "player",
            PackId = "glimmerworks",
            Controller = "player"
        };
    }

    private Entity CreatePlayer(Vector2 spawnPosition, EntityResource definition)
    {
        var entityManager = _worldContext.EntityManager;
        var playerEntity = entityManager.CreateEntity(new Transform2D
        {
            Position = spawnPosition,
            PreviousPosition = spawnPosition
        });
        var creature = CreatureComponent.From(definition, AppContext.DataRepository);
        entityManager.AddComponent(playerEntity, new VelocityComponent());
        entityManager.AddComponent(playerEntity, new PlayerComponent());
        entityManager.AddComponent(playerEntity, new PlayerInputComponent());
        entityManager.AddComponent(playerEntity, creature);
        entityManager.AddComponent(playerEntity, new ColliderComponent
        {
            Size = creature.BodySize
        });
        entityManager.AddComponent(playerEntity, new SpriteComponent
        {
            Size = creature.SpriteSize,
            Tint = creature.SpriteColor,
            ZOrder = creature.SpriteZOrder
        });
        _worldContext.PlayerEntity = playerEntity;
        LogCat.Debug(
            $"[GameScene] create player entity={definition.PackId}:{definition.ResourceId} " +
            $"health={creature.Health:F0}/{creature.MaxHealth:F0} id={playerEntity.Id} version={playerEntity.Version}");
        return playerEntity;
    }

    private void CreateCamera(Entity target, Vector2 position)
    {
        var entityManager = _worldContext.EntityManager;
        var cameraEntity = entityManager.CreateEntity(new Transform2D
        {
            Position = position,
            PreviousPosition = position
        });
        entityManager.AddComponent(cameraEntity, new CameraComponent
        {
            Zoom = Math.Clamp(AppContext.GameConfig.CameraZoom, CameraSystem.MinZoom, CameraSystem.MaxZoom)
        });
        entityManager.AddComponent(cameraEntity, new CameraFollowComponent
        {
            Target = target,
            Smoothing = 10.0F
        });
        _worldContext.CameraEntity = cameraEntity;
        LogCat.Debug($"[GameScene] create camera id={cameraEntity.Id} version={cameraEntity.Version}");
    }

    private void CreateTileLayers()
    {
        var entityManager = _worldContext.EntityManager;
        CreateTileLayer(entityManager, TileLayerTypes.BackGroud, 0);
        CreateTileLayer(entityManager, TileLayerTypes.BackgroundDecoration, 1);
        CreateTileLayer(entityManager, TileLayerTypes.Ground, 2);
        CreateTileLayer(entityManager, TileLayerTypes.Circuit, 3);
        CreateTileLayer(entityManager, TileLayerTypes.Signal, 4);
    }

    private static void CreateTileLayer(EntityManager entityManager, TileLayerTypes layer, int zOrder)
    {
        entityManager.CreateEntity(new TileLayerComponent
        {
            Layer = layer,
            ZOrder = zOrder
        });
    }
}

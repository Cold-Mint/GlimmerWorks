using System.Numerics;
using GlimmerWorks.Core;
using GlimmerWorks.Core.Log;
using GlimmerWorks.Core.Math;
using GlimmerWorks.Core.Mods;
using GlimmerWorks.Core.Mods.Resources;
using GlimmerWorks.Core.World;
using GlimmerWorks.Core.World.Ecs;
using GlimmerWorks.Visual.Ecs;
using GlimmerWorks.Visual.Ecs.Components;
using GlimmerWorks.Visual.Ecs.systems;
using GlimmerWorks.Visual.Graphics.Rendering;
using GlimmerWorks.Core.Input;
using GlimmerWorks.Visual.Items;
using GlimmerWorks.Visual.Save;
using GlimmerWorks.Visual.Widgets;
using GlimmerWorks.Visual.World;
using Myra.Graphics2D.UI;
using SDL3;

namespace GlimmerWorks.Visual.Scene;

public class GameScene(
    GameAppContext appContext,
    DimensionResource startingDimension,
    WorldSettings settings,
    SaveLoadResult? save = null)
    : BaseScene(appContext)
{
    private readonly GameWorldContext _worldContext = new(settings, appContext, startingDimension);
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
        if (save == null)
        {
            // Generate the terrain around the spawn point before the player is placed.
            // 在放置玩家之前生成出生点附近的地形。
            _worldContext.DimensionRuntime.GenerateTerrain(AppContext, startingDimension,
                new TerrainVertexVector(0, 0), settings);
            spawnPosition = FindSpawnPosition(playerBodyHeight);
        }
        else
        {
            spawnPosition = new Vector2(save.Player.X, save.Player.Y);
        }

        _worldContext.PlayerSpawnPosition = spawnPosition;
        var playerEntity = CreatePlayer(spawnPosition, playerDefinition);
        AppContext.Audio.PlayMusic(startingDimension.Music);
        if (save == null)
        {
            CreateStartingInventory();
        }
        else
        {
            SaveGameMapper.RestorePlayer(AppContext, _worldContext, save.Player);
            if (save.Dimension != null)
            {
                SaveGameMapper.RestoreDimension(AppContext, _worldContext, save.Dimension);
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
        _worldContext.SetGlobalTick(globalTick);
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
            AppContext.InputMapping.Matches(InputAction.SaveGame, sdlEvent.Key.Scancode) &&
            !sdlEvent.Key.Repeat)
        {
            Interlocked.Exchange(ref _saveRequested, 1);
            LogCat.Info("[Save] save requested");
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
        // New games start with basic equipment in the backpack: a weapon, a stone
        // pickaxe and a refactor table.
        // 新游戏在背包中放入基础装备：一把武器、一把石镐和一个重构台。
        var inventory = _worldContext.Inventory;
        inventory.Clear();
        inventory.SelectedIndex = 0;

        AddStartingItem(inventory, "melee_ability_item", "wooden_club", 1);
        AddStartingItem(inventory, "item_preset", "starting_stone_pickaxe", 1);
        AddStartingItem(inventory, "tile_item", "refactor_table_item", 1);
        // Monster weapons and projectile decorations for testing.
        // 用于测试的怪物武器和抛射体装饰模块。
        AddStartingItem(inventory, "item_preset", "pistol", 1);
        AddStartingItem(inventory, "item_preset", "skeleton_bomb_launcher", 1);
        AddStartingItem(inventory, "item_preset", "frost_launcher", 1);
        AddStartingItem(inventory, "projectile_decoration_item", "sticky", 1);
        AddStartingItem(inventory, "projectile_decoration_item", "accelerator", 1);
        AddStartingItem(inventory, "projectile_decoration_item", "projectile_count", 1);
        AddStartingItem(inventory, "projectile_decoration_item", "spread_angle", 1);
        AddStartingItem(inventory, "ability_decoration_item", "cooldown_reduction", 1);
        AddStartingItem(inventory, "ability_decoration_item", "durability_saver", 1);
        AddStartingItem(inventory, "ability_decoration_item", "decay_resistance", 1);
    }

    private void AddStartingItem(PlayerInventory inventory, string resourceType, string resourceId,
        int count)
    {
        var reference = new ResourceRef
        {
            RequesterPackId = "glimmerworks",
            TargetPackId = "glimmerworks",
            ResourceType = resourceType,
            ResourceId = resourceId
        };
        var item = ItemFactory.Create(AppContext, reference, count);
        if (item == null)
        {
            LogCat.Warn($"[GameScene] starting item not found: glimmerworks:{resourceType}:{resourceId}");
            return;
        }

        if (!inventory.TryAddToBackpack(item))
        {
            LogCat.Warn($"[GameScene] backpack full while adding starting item: glimmerworks:{resourceId}");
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
        var creature = MobComponent.From(definition);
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
            ZOrder = creature.SpriteZOrder,
            Material = string.IsNullOrWhiteSpace(creature.Material.ResourceId)
                ? null
                : creature.Material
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
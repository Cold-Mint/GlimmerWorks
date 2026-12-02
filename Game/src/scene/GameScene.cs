using System.Numerics;
using GlimmerWorks.Engine;
using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Engine.World;
using GlimmerWorks.Engine.World.Ecs;
using GlimmerWorks.Game.Ecs;
using GlimmerWorks.Game.Ecs.Components;
using GlimmerWorks.Game.Ecs.systems;
using GlimmerWorks.Game.Graphics.Rendering;
using GlimmerWorks.Game.World;
using SDL3;

namespace GlimmerWorks.Game.Scene;

public class GameScene(GameAppContext appContext, DimensionResource startingDimension, WorldSettings settings)
    : BaseScene(appContext)
{
    private const int PlayerBodyHeight = 28;

    private readonly GameWorldContext _worldContext = new(settings, appContext, startingDimension);

    /// <summary>
    /// <para>The world is centered on X = 0, so the player starts at tile X = 0.</para>
    /// <para>世界以 X = 0 为中心，因此玩家从瓦片 X = 0 开始。</para>
    /// </summary>
    private const int SpawnTileX = 0;

    protected override Color ClearColor => new(92, 148, 196);

    public override void OnCreate()
    {
        base.OnCreate();

        // Generate the terrain around the spawn point before the player is placed.
        // 在放置玩家之前生成出生点附近的地形。
        _worldContext.DimensionRuntime.GenerateTerrain(AppContext, startingDimension,
            new TerrainVertexVector(0, 0), settings);

        var spawnPosition = FindSpawnPosition();
        var playerEntity = CreatePlayer(spawnPosition);
        CreateCamera(playerEntity, spawnPosition);
        CreateTileLayers();

        // Activate systems immediately so the first frame has input and rendering.
        // 立即激活系统，保证第一帧就有输入与渲染。
        _worldContext.SystemScheduler.NeedActivate(_worldContext);

        // The debug panel owns its Myra widget; the scene exposes it as the UI root.
        // 调试面板持有自己的 Myra 控件，由场景把它设置为 UI 根节点。
        var debugPanel = _worldContext.SystemScheduler.GetActivatedSystemList()
            .OfType<DebugPanelSystem>()
            .FirstOrDefault();
        if (debugPanel?.Overlay != null)
        {
            SetWidget(debugPanel.Overlay);
        }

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
    }

    public override void OnTick(long deltaMs, long globalTick)
    {
        _worldContext.SystemScheduler.NeedActivate(_worldContext);
        foreach (var system in _worldContext.SystemScheduler.GetActivatedSystemList())
        {
            system.OnTick(deltaMs, globalTick);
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

    public override void OnDestroy()
    {
        // The tick thread may still be inside OnTick here. Dispose the world only
        // after the tick thread has stopped.
        // Tick 线程可能仍在执行 OnTick，等 Tick 线程停止后再释放世界。
        AppContext.DeferDispose(_worldContext);
        base.OnDestroy();
    }

    /// <summary>
    /// <para>Find the topmost solid tile at the spawn column and place the player above it.</para>
    /// <para>在出生点所在列找到最高的实心瓦片，并把玩家放在其上方。</para>
    /// </summary>
    private Vector2 FindSpawnPosition()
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
            if (!_worldContext.IsSolidTile(new TileVector(SpawnTileX, tileY)))
            {
                continue;
            }

            var surfaceTop = (tileY + 1) * (float)EngineConstant.TilePixelSize;
            return new Vector2(SpawnTileX * (float)EngineConstant.TilePixelSize,
                surfaceTop + PlayerBodyHeight * 0.5F + 0.01F);
        }

        return new Vector2(SpawnTileX * (float)EngineConstant.TilePixelSize,
            maxTileY * (float)EngineConstant.TilePixelSize * 0.5F);
    }

    private Entity CreatePlayer(Vector2 spawnPosition)
    {
        var entityManager = _worldContext.EntityManager;
        var playerEntity = entityManager.CreateEntity(new Transform2D
        {
            Position = spawnPosition,
            PreviousPosition = spawnPosition
        });
        entityManager.AddComponent(playerEntity, new VelocityComponent());
        entityManager.AddComponent(playerEntity, new PlayerComponent());
        entityManager.AddComponent(playerEntity, new PlayerInputComponent());
        entityManager.AddComponent(playerEntity, new SpriteComponent
        {
            Size = new Size(12, PlayerBodyHeight),
            Tint = new Color(88, 180, 255),
            ZOrder = 10
        });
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
    }

    private void CreateTileLayers()
    {
        var entityManager = _worldContext.EntityManager;
        CreateTileLayer(entityManager, TileLayerType.BackGroud, 0);
        CreateTileLayer(entityManager, TileLayerType.BackgroundDecoration, 1);
        CreateTileLayer(entityManager, TileLayerType.Ground, 2);
    }

    private static void CreateTileLayer(EntityManager entityManager, TileLayerType layer, int zOrder)
    {
        entityManager.CreateEntity(new TileLayerComponent
        {
            Layer = layer,
            ZOrder = zOrder
        });
    }
}

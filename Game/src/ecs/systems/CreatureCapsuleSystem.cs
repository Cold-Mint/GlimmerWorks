using System.Numerics;
using GlimmerWorks.Engine;
using GlimmerWorks.Engine.Log;
using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Engine.World;
using GlimmerWorks.Engine.World.Ecs;
using GlimmerWorks.Game.Ecs.Components;
using GlimmerWorks.Game.Graphics.Uniform;
using GlimmerWorks.Game.Items;
using GlimmerWorks.Game.World;
using JetBrains.Annotations;
using SDL3;
using GlimmerWorks.Engine.Items;

namespace GlimmerWorks.Game.Ecs.systems;

/// <summary>
/// <para>
/// Handles the creature capsule item: left-click captures a non-player creature, and
/// right-click releases the stored creature when the capsule is filled.
/// </para>
/// <para>
/// 处理生物胶囊物品：左键捕获非玩家生物，右键释放胶囊中保存的生物。
/// </para>
/// </summary>
[UsedImplicitly]
public class CreatureCapsuleSystem : GameSystem
{
    private const float CaptureRangeTiles = 10.0F;

    private static readonly TileLayerTypes[] StationLayerOrder =
    [
        TileLayerTypes.Ground,
        TileLayerTypes.BackgroundDecoration,
        TileLayerTypes.BackGroud
    ];

    private readonly List<Entity> _creatures = [];

    private int _captureRequested;
    private int _releaseRequested;
    private float _requestMouseX;
    private float _requestMouseY;

    public override int Order => 180;

    public override IReadOnlyList<Type> DependentComponents { get; } = [];

    public override bool Input(SDL.Event sdlEvent)
    {
        if ((SDL.EventType)sdlEvent.Type != SDL.EventType.MouseButtonDown)
        {
            return false;
        }

        var selected = GameWorld.Inventory.SelectedItem;
        var capsule = CreatureCapsuleItem.From(AppContext, selected);
        if (capsule == null)
        {
            return false;
        }

        if (sdlEvent.Button.Button == 1)
        {
            if (!capsule.IsEmpty)
            {
                return false;
            }

            _requestMouseX = sdlEvent.Button.X;
            _requestMouseY = sdlEvent.Button.Y;
            Interlocked.Exchange(ref _captureRequested, 1);
            return true;
        }

        if (sdlEvent.Button.Button != 3 || capsule.IsEmpty)
        {
            return false;
        }

        // Right-clicking a creature editor station should open the station, not throw
        // the captured creature on the ground.
        var snapshot = GameWorld.RenderSnapshot.Current;
        if (snapshot.HasCamera)
        {
            var target = GetTargetTile(sdlEvent.Button.X, sdlEvent.Button.Y,
                snapshot.CameraCurrent, snapshot.CameraZoom);
            if (IsStation(target))
            {
                return false;
            }
        }

        _requestMouseX = sdlEvent.Button.X;
        _requestMouseY = sdlEvent.Button.Y;
        Interlocked.Exchange(ref _releaseRequested, 1);
        return true;
    }

    public override void OnTick(long deltaMs, long globalTick)
    {
        if (Interlocked.Exchange(ref _releaseRequested, 0) != 0)
        {
            ReleaseCreature();
        }

        if (Interlocked.Exchange(ref _captureRequested, 0) != 0)
        {
            CaptureCreature();
        }
    }

    private void CaptureCreature()
    {
        var selected = GameWorld.Inventory.SelectedItem;
        var capsule = CreatureCapsuleItem.From(AppContext, selected);
        if (capsule == null || !capsule.IsEmpty)
        {
            return;
        }

        var snapshot = GameWorld.RenderSnapshot.Current;
        if (!snapshot.HasCamera)
        {
            return;
        }

        var worldPosition = ScreenToWorld(_requestMouseX, _requestMouseY,
            snapshot.CameraCurrent, snapshot.CameraZoom);

        var playerPosition = default(Vector2);
        var hasPlayer = false;
        if (GameWorld.PlayerEntity is { } playerEntity && Entities.IsAlive(playerEntity) &&
            Entities.TryGetComponent<Transform2D>(playerEntity, out var playerTransform))
        {
            playerPosition = playerTransform.Position;
            hasPlayer = true;
        }

        _creatures.Clear();
        Entities.Query<Transform2D, CreatureComponent>(_creatures);
        foreach (var entity in _creatures)
        {
            if (GameWorld.PlayerEntity is { } storedPlayer && entity == storedPlayer)
            {
                continue;
            }

            if (!Entities.IsAlive(entity) ||
                !Entities.TryGetComponent<Transform2D>(entity, out var transform) ||
                !Entities.TryGetComponent<CreatureComponent>(entity, out var creature) ||
                creature.IsDead)
            {
                continue;
            }

            var partIndex = creature.FindHitPart(
                worldPosition.X - transform.Position.X,
                worldPosition.Y - transform.Position.Y);
            if (partIndex < 0)
            {
                continue;
            }

            if (hasPlayer)
            {
                var distance = Vector2.Distance(playerPosition, transform.Position);
                if (distance > CaptureRangeTiles * EngineConstant.TilePixelSize)
                {
                    continue;
                }
            }

            var captured = CreatureCapture.Capture(creature);
            if (!StoreCapturedCreature(capsule, captured))
            {
                LogCat.Warn("[CreatureCapsule] inventory is full; capture cancelled.");
                return;
            }

            Entities.DestroyEntity(entity);
            GameWorld.Audio.PlaySound(creature.HurtSound, transform.Position);
            LogCat.Info(
                $"[CreatureCapsule] captured={creature.Definition.ResourceId} " +
                $"parts={captured.Parts.Count} at=({transform.Position.X:F1},{transform.Position.Y:F1})");
            return;
        }
    }

    private void ReleaseCreature()
    {
        var selected = GameWorld.Inventory.SelectedItem;
        var capsule = CreatureCapsuleItem.From(AppContext, selected);
        if (capsule == null || capsule.IsEmpty)
        {
            return;
        }

        var creature = capsule.Restore(AppContext.DataRepository);
        if (creature == null)
        {
            LogCat.Warn("[CreatureCapsule] could not restore the captured creature.");
            return;
        }

        var snapshot = GameWorld.RenderSnapshot.Current;
        if (!snapshot.HasCamera)
        {
            return;
        }

        var worldPosition = ScreenToWorld(_requestMouseX, _requestMouseY,
            snapshot.CameraCurrent, snapshot.CameraZoom);
        var tileX = (int)MathF.Floor(worldPosition.X / EngineConstant.TilePixelSize);
        var tileY = (int)MathF.Floor(worldPosition.Y / EngineConstant.TilePixelSize);
        var halfWidth = creature.Value.BodySize.X * 0.5F;
        var halfHeight = creature.Value.BodySize.Y * 0.5F;
        var position = new Vector2(
            Math.Clamp((tileX + 0.5F) * EngineConstant.TilePixelSize,
                World.WorldLeftPixels + halfWidth,
                World.WorldRightPixels - halfWidth),
            Math.Clamp((tileY + 0.5F) * EngineConstant.TilePixelSize + halfHeight + 2.0F,
                halfHeight,
                World.WorldHeightPixels - halfHeight));

        SpawnCreature(creature.Value, position);
        capsule.Clear();
        LogCat.Info(
            $"[CreatureCapsule] released={creature.Value.Definition.ResourceId} " +
            $"at=({position.X:F1},{position.Y:F1})");
    }

    private void SpawnCreature(CreatureComponent creature, Vector2 position)
    {
        var entity = Entities.CreateEntity(new Transform2D
        {
            Position = position,
            PreviousPosition = position
        });
        Entities.AddComponent(entity, new VelocityComponent());
        Entities.AddComponent(entity, creature);
        Entities.AddComponent(entity, new SpriteComponent
        {
            Size = creature.SpriteSize,
            Tint = creature.SpriteColor,
            ZOrder = creature.SpriteZOrder
        });
    }

    private bool StoreCapturedCreature(CreatureCapsuleItem capsule,
        CapturedCreatureData captured)
    {
        var selected = capsule.Stack;
        if (selected.Count > 1)
        {
            var filled = new ItemStack
            {
                Item = selected.Item,
                Count = 1,
                CapturedCreature = captured
            };
            if (!GameWorld.Inventory.TryAddItem(filled))
            {
                return false;
            }

            selected.Count--;
            return true;
        }

        capsule.Store(captured);
        return true;
    }

    private bool IsStation(TileVector tile)
    {
        foreach (var layer in StationLayerOrder)
        {
            var status = World.GetTileStatus(tile, layer);
            var stationRef = status?.TileResource?.Station;
            if (stationRef is not { IsValid: true })
            {
                continue;
            }

            if (AppContext.DataRepository.Get<StationResource>(stationRef) != null)
            {
                return true;
            }
        }

        return false;
    }

    private static Vector2 ScreenToWorld(float mouseX, float mouseY,
        Vector2 cameraPosition, float cameraZoom)
    {
        var viewSize = RuntimeUniformState.ViewSize;
        var viewWidth = viewSize.X > 0.0F ? viewSize.X : 1920.0F;
        var viewHeight = viewSize.Y > 0.0F ? viewSize.Y : 1080.0F;
        var zoom = cameraZoom > 0.0001F ? cameraZoom : 1.0F;
        return new Vector2(
            cameraPosition.X + (mouseX - viewWidth * 0.5F) / zoom,
            cameraPosition.Y - (mouseY - viewHeight * 0.5F) / zoom);
    }

    private static TileVector GetTargetTile(float mouseX, float mouseY,
        Vector2 cameraPosition, float cameraZoom)
    {
        var world = ScreenToWorld(mouseX, mouseY, cameraPosition, cameraZoom);
        return new TileVector(
            (int)MathF.Floor(world.X / EngineConstant.TilePixelSize),
            (int)MathF.Floor(world.Y / EngineConstant.TilePixelSize));
    }
}

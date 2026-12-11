using System.Numerics;
using GlimmerWorks.Engine;
using GlimmerWorks.Engine.Items;
using GlimmerWorks.Engine.Log;
using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Engine.World;
using GlimmerWorks.Engine.World.Ecs;
using GlimmerWorks.Engine.World.Terrain;
using GlimmerWorks.Game.Ecs.Components;
using GlimmerWorks.Game.Graphics.Rendering;
using GlimmerWorks.Game.Graphics.Uniform;
using GlimmerWorks.Game.Items;
using GlimmerWorks.Game.World;
using JetBrains.Annotations;
using SDL3;

namespace GlimmerWorks.Game.Ecs.systems;

/// <summary>
/// <para>ItemUseSystem</para>
/// <para>处理物品选择、挖掘与放置。</para>
/// </summary>
[UsedImplicitly]
public class ItemUseSystem : GameSystem
{
    private const int PlaceCooldownTicks = 2;
    private const float PlaceRange = 8.0F;

    private int _miningHeld;
    private int _placingHeld;
    private long _currentTick;
    private long _lastActionTick = long.MinValue / 2;

    public override int Order => 200;

    public override IReadOnlyList<Type> DependentComponents { get; } =
        [typeof(PlayerComponent), typeof(ColliderComponent), typeof(Transform2D)];

    public override bool Input(SDL.Event sdlEvent)
    {
        var eventType = (SDL.EventType)sdlEvent.Type;
        if (eventType == SDL.EventType.KeyDown && TrySelectSlot(sdlEvent.Key.Scancode))
        {
            return true;
        }

        if (eventType == SDL.EventType.MouseWheel)
        {
            if (MathF.Abs(sdlEvent.Wheel.Y) <= 0.0001F)
            {
                return false;
            }

            var inventory = GameWorld.Inventory;
            var direction = sdlEvent.Wheel.Y > 0.0F ? -1 : 1;
            var next = inventory.SelectedIndex + direction;
            if (next < 0)
            {
                next = PlayerInventory.HotbarSize - 1;
            }
            else if (next >= PlayerInventory.HotbarSize)
            {
                next = 0;
            }

            inventory.SelectedIndex = next;
            LogCat.Info(
                $"[ItemUse] wheel select slot={next + 1} item={inventory.SelectedItem?.Item.ResourceId ?? "empty"}");
            return true;
        }

        if (eventType == SDL.EventType.MouseButtonUp)
        {
            if (sdlEvent.Button.Button == 1)
            {
                Volatile.Write(ref _miningHeld, 0);
                Volatile.Write(ref _placingHeld, 0);
                return true;
            }

            if (sdlEvent.Button.Button == 3)
            {
                Volatile.Write(ref _placingHeld, 0);
                return true;
            }

            return false;
        }

        if (eventType != SDL.EventType.MouseButtonDown)
        {
            return false;
        }

        var button = sdlEvent.Button.Button;
        if (button == 1)
        {
            if (IsSelectedTileItem())
            {
                LogCat.Debug($"[ItemUse] place hold begin at ({sdlEvent.Button.X},{sdlEvent.Button.Y})");
                Volatile.Write(ref _placingHeld, 1);
            }
            else
            {
                LogCat.Debug($"[ItemUse] mine hold begin at ({sdlEvent.Button.X},{sdlEvent.Button.Y})");
                Volatile.Write(ref _miningHeld, 1);
            }

            return true;
        }

        if (button != 3)
        {
            return false;
        }

        LogCat.Debug($"[ItemUse] place hold begin at ({sdlEvent.Button.X},{sdlEvent.Button.Y})");
        Volatile.Write(ref _placingHeld, 1);
        return true;
    }

    public override void OnTick(long deltaMs, long globalTick)
    {
        Volatile.Write(ref _currentTick, globalTick);

        var mouseFlags = SDL.GetMouseState(out var mouseX, out var mouseY);
        var miningHeld = Volatile.Read(ref _miningHeld) != 0;
        var placingHeld = Volatile.Read(ref _placingHeld) != 0;
        if (miningHeld && (mouseFlags & SDL.MouseButtonFlags.Left) == 0)
        {
            Volatile.Write(ref _miningHeld, 0);
            miningHeld = false;
        }

        if (placingHeld &&
            (mouseFlags & (SDL.MouseButtonFlags.Left | SDL.MouseButtonFlags.Right)) == 0)
        {
            Volatile.Write(ref _placingHeld, 0);
            placingHeld = false;
        }

        if (!miningHeld && !placingHeld)
        {
            return;
        }

        var playerTransform = default(Transform2D);
        var collider = default(ColliderComponent);
        var hasPlayer = false;
        if (GameWorld.PlayerEntity is { } storedPlayer && Entities.IsAlive(storedPlayer) &&
            Entities.TryGetComponent<Transform2D>(storedPlayer, out var foundPlayerTransform) &&
            Entities.TryGetComponent<ColliderComponent>(storedPlayer, out var foundCollider))
        {
            playerTransform = foundPlayerTransform;
            collider = foundCollider;
            hasPlayer = true;
        }

        var cameraTransform = default(Transform2D);
        var camera = default(CameraComponent);
        var hasCamera = false;
        if (GameWorld.CameraEntity is { } storedCamera && Entities.IsAlive(storedCamera) &&
            Entities.TryGetComponent<Transform2D>(storedCamera, out var foundCameraTransform) &&
            Entities.TryGetComponent<CameraComponent>(storedCamera, out var foundCamera))
        {
            cameraTransform = foundCameraTransform;
            camera = foundCamera;
            hasCamera = true;
        }

        if (!hasPlayer || !hasCamera)
        {
            return;
        }

        var target = GetTargetTile(mouseX, mouseY, cameraTransform.Position, camera.Zoom);
        if (miningHeld)
        {
            var deltaSeconds = MathF.Min(deltaMs / 1000.0F, 0.1F);
            if (deltaSeconds > 0.0F)
            {
                UseSelectedAbility(target, playerTransform.Position, collider, deltaSeconds);
            }
        }

        if (placingHeld)
        {
            TryPlace(target, playerTransform.Position, collider);
        }
    }

    private bool TrySelectSlot(SDL.Scancode scancode)
    {
        var index = scancode switch
        {
            SDL.Scancode.Alpha1 => 0,
            SDL.Scancode.Alpha2 => 1,
            SDL.Scancode.Alpha3 => 2,
            SDL.Scancode.Alpha4 => 3,
            SDL.Scancode.Alpha5 => 4,
            SDL.Scancode.Alpha6 => 5,
            SDL.Scancode.Alpha7 => 6,
            SDL.Scancode.Alpha8 => 7,
            SDL.Scancode.Alpha9 => 8,
            _ => -1
        };

        if (index < 0)
        {
            return false;
        }

        var inventory = GameWorld.Inventory;

        inventory.SelectedIndex = index;
        var selected = inventory.SelectedItem?.Item.ResourceId ?? "empty";
        LogCat.Info($"[ItemUse] select slot={index + 1} item={selected}");
        return true;
    }

    private void UseSelectedAbility(TileVector tile, Vector2 playerPosition,
        ColliderComponent collider, float deltaSeconds)
    {
        var stack = GameWorld.Inventory.SelectedItem;
        var item = stack?.Resolve(AppContext);
        if (stack == null || item == null)
        {
            return;
        }

        var itemStatus = new ItemStatus { Count = stack.Count };
        var context = new ItemUseContext
        {
            World = World,
            TargetTile = tile,
            UserCollider = collider.ToBodyCollider(playerPosition),
            MainAction = true,
            DeltaSeconds = deltaSeconds,
            TryUseCooldown = TryUseCooldown
        };

        switch (item)
        {
            case MiningAbilityItemResource mining:
                new MiningAbilityItem(mining, itemStatus).OnUse(AppContext, context);
                break;
            case RangedAbilityItemResource ranged:
                new RangedAbilityItem(ranged, itemStatus).OnUse(AppContext, context);
                break;
        }
    }

    private bool IsSelectedTileItem()
    {
        var stack = GameWorld.Inventory.SelectedItem;
        var item = stack?.Resolve(AppContext);
        var tileReference = item?.GetTileReference();
        return tileReference != null &&
               AppContext.DataRepository.Get<TileResource>(tileReference) != null;
    }

    private void TryPlace(TileVector tile, Vector2 playerPosition, ColliderComponent collider)
    {
        var stack = GameWorld.Inventory.SelectedItem;
        if (stack == null || stack.Count <= 0)
        {
            return;
        }

        var item = stack.Resolve(AppContext);
        if (item == null)
        {
            return;
        }

        var tileReference = item.GetTileReference();
        if (tileReference == null)
        {
            return;
        }

        var tileResource = AppContext.DataRepository.Get<TileResource>(tileReference);
        if (tileResource == null)
        {
            return;
        }

        var itemStatus = new ItemStatus { Count = stack.Count };
        var tileItem = new TileItem(tileResource, itemStatus);
        var context = new ItemUseContext
        {
            World = World,
            TargetTile = tile,
            UserCollider = collider.ToBodyCollider(playerPosition),
            MainAction = true,
            UseRangeTiles = PlaceRange
        };

        if (!tileItem.CanPlace(context) ||
            !TryUseCooldown(PlaceCooldownTicks) ||
            !tileItem.OnUse(AppContext, context))
        {
            return;
        }

        stack.Count = itemStatus.Count;
        var hotbarIndex = GameWorld.Inventory.SelectedIndex;
        GameWorld.Inventory.SetHotbarSlot(hotbarIndex, stack.Count > 0 ? stack : null);

        var width = Math.Max(1, tileResource.Width);
        var height = Math.Max(1, tileResource.Height);
        LogCat.Info(
            $"[ItemUse] place item={item.ResourceId} origin=({tile.X},{tile.Y}) " +
            $"size={width}x{height} layer={tileResource.TileLayerTypes} remaining={stack.Count}");
    }

    private bool TryUseCooldown(int cooldownTicks)
    {
        var now = Volatile.Read(ref _currentTick);
        if (now - _lastActionTick < Math.Max(0, cooldownTicks))
        {
            return false;
        }

        _lastActionTick = now;
        return true;
    }

    private static TileVector GetTargetTile(float mouseX, float mouseY, Vector2 cameraPosition, float cameraZoom)
    {
        var viewSize = RuntimeUniformState.ViewSize;
        var viewWidth = viewSize.X > 0.0F ? viewSize.X : 1920.0F;
        var viewHeight = viewSize.Y > 0.0F ? viewSize.Y : 1080.0F;
        var zoom = cameraZoom > 0.0001F ? cameraZoom : 1.0F;
        var worldX = cameraPosition.X + (mouseX - viewWidth * 0.5F) / zoom;
        var worldY = cameraPosition.Y - (mouseY - viewHeight * 0.5F) / zoom;
        return new TileVector(
            FloorToInt(worldX / EngineConstant.TilePixelSize),
            FloorToInt(worldY / EngineConstant.TilePixelSize));
    }

    private static int FloorToInt(float value)
    {
        return (int)MathF.Floor(value);
    }
}

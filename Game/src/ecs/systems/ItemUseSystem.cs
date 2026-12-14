using System.Numerics;
using GlimmerWorks.Engine;
using GlimmerWorks.Engine.Items;
using GlimmerWorks.Engine.Log;
using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Engine.World;
using GlimmerWorks.Game.Ecs.Components;
using GlimmerWorks.Game.Graphics.Uniform;
using GlimmerWorks.Game.Items;
using JetBrains.Annotations;
using SDL3;

namespace GlimmerWorks.Game.Ecs.systems;

/// <summary>
/// <para>ItemUseSystem</para>
/// <para>处理物品选择、鼠标使用与空手回退。</para>
/// </summary>
[UsedImplicitly]
public class ItemUseSystem : GameSystem
{
    private int _useHeld;
    private int _rotateRequested;
    private long _currentTick;
    private readonly AbilityCooldownService _cooldowns = new();

    private ResourceRef? _emptyUseItemDefinition;
    private BaseItem? _emptyUseItem;

    public override int Order => 200;

    public override IReadOnlyList<Type> DependentComponents { get; } =
        [typeof(PlayerComponent), typeof(ColliderComponent), typeof(Transform2D)];

    public override bool Input(SDL.Event sdlEvent)
    {
        var eventType = (SDL.EventType)sdlEvent.Type;
        if (eventType == SDL.EventType.KeyDown &&
            sdlEvent.Key.Scancode == SDL.Scancode.O &&
            !sdlEvent.Key.Repeat)
        {
            if (GameWorld.Inventory.SelectedItem is TileItem tileItem)
            {
                var next = GameWorld.PlacementRotation.NextAllowed(
                    tileItem.TileResource.EffectiveRotationMask);
                GameWorld.PlacementRotation = next;
                LogCat.Debug(
                    $"[ItemUse] rotate placement item={tileItem.Definition.ResourceId} " +
                    $"rotation={((int)next - 1) * 90}");
                return true;
            }

            // With no placeable item selected, rotate the tile under the cursor on the next tick.
            // 没有选中可放置物品时，在下一 Tick 旋转光标下的瓦片。
            Interlocked.Exchange(ref _rotateRequested, 1);
            return true;
        }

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
                $"[ItemUse] wheel select slot={next + 1} item={inventory.SelectedItem?.Definition.ResourceId ?? "empty"}");
            return true;
        }

        if (eventType == SDL.EventType.MouseButtonUp)
        {
            // The tick loop observes the physical button state and clears the held button.
            // 由 Tick 循环检查物理按键状态并清除按住状态。
            return sdlEvent.Button.Button is 1 or 3;
        }

        if (eventType != SDL.EventType.MouseButtonDown)
        {
            return false;
        }

        var button = sdlEvent.Button.Button;
        if (button is not (1 or 3))
        {
            return false;
        }

        LogCat.Debug(
            $"[ItemUse] use hold begin button={button} at ({sdlEvent.Button.X},{sdlEvent.Button.Y})");
        Volatile.Write(ref _useHeld, button);
        return true;
    }

    public override void OnTick(long deltaMs, long globalTick)
    {
        Volatile.Write(ref _currentTick, globalTick);
        HandleRotationRequest();

        var button = Volatile.Read(ref _useHeld);
        if (button == 0)
        {
            return;
        }

        var mouseFlags = SDL.GetMouseState(out var mouseX, out var mouseY);
        var buttonHeld = button == 1
            ? (mouseFlags & SDL.MouseButtonFlags.Left) != 0
            : (mouseFlags & SDL.MouseButtonFlags.Right) != 0;
        if (!buttonHeld)
        {
            // A quick click can be released before the next tick. Process it once and clear.
            // 快速点击可能在下一 Tick 前松开，因此处理一次后再清除。
            Volatile.Write(ref _useHeld, 0);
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
        var deltaSeconds = MathF.Min(deltaMs / 1000.0F, 0.1F);
        if (deltaSeconds <= 0.0F)
        {
            return;
        }

        var action = button == 1 ? ItemActions.Main : ItemActions.Secondary;
        UseSelectedItem(target, playerTransform.Position, collider, deltaSeconds, action);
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
        var selected = inventory.SelectedItem?.Definition.ResourceId ?? "empty";
        LogCat.Info($"[ItemUse] select slot={index + 1} item={selected}");
        return true;
    }

    /// <summary>
    /// <para>
    /// Send one mouse action to the selected item. Items decide which actions they support,
    /// and the empty-use item is the fallback for the main action only.
    /// </para>
    /// <para>
    /// 把一次鼠标操作交给当前物品处理。物品自行决定支持哪些操作，只有主操作会回退到空手物品。
    /// </para>
    /// </summary>
    private void UseSelectedItem(TileVector tile, Vector2 playerPosition,
        ColliderComponent collider, float deltaSeconds, ItemActions action)
    {
        var inventory = GameWorld.Inventory;
        var item = inventory.SelectedItem;
        if (item == null)
        {
            if (action == ItemActions.Main)
            {
                UseEmptyItem(tile, playerPosition, collider, deltaSeconds);
            }

            return;
        }

        if (!ItemUseService.CanUse(World, GameWorld.PlayerEntity, item))
        {
            return;
        }

        var hotbarIndex = inventory.SelectedIndex;
        var countBefore = item.Count;
        if (ItemUseService.TryUse(World, GameWorld.PlayerEntity, item, tile,
                collider.ToBodyCollider(playerPosition), deltaSeconds,
                Volatile.Read(ref _currentTick), action, _cooldowns,
                placementRotation: GameWorld.PlacementRotation))
        {
            if (item.Count < countBefore)
            {
                inventory.SetHotbarSlot(hotbarIndex, item.Count > 0 ? item : null);
                GiveConsumeResult(item, playerPosition);
            }

            if (item.Count > 0 && item.IsDurabilityExhausted)
            {
                ItemDurabilityService.HandleBrokenTopLevel(
                    GameWorld, inventory, hotbarIndex, item);
            }

            return;
        }

        if (action == ItemActions.Main)
        {
            UseEmptyItem(tile, playerPosition, collider, deltaSeconds);
        }
    }

    /// <summary>
    /// <para>
    /// Give the item's configured consume result after it has been consumed. If the
    /// inventory is full, the result is dropped at the player.
    /// </para>
    /// <para>
    /// 物品被消耗后给予其配置的结果物品。物品栏已满时掉落在玩家位置。
    /// </para>
    /// </summary>
    private void GiveConsumeResult(BaseItem item, Vector2 position)
    {
        var resultReference = item.Definition.ConsumeResult;
        if (!resultReference.IsValid)
        {
            return;
        }

        var count = System.Math.Max(1, item.Definition.ConsumeResultCount);
        var result = ItemFactory.Create(AppContext, resultReference, count);
        if (result == null)
        {
            return;
        }

        if (!GameWorld.Inventory.TryAddItem(result))
        {
            ItemDropFactory.Spawn(GameWorld, position, result);
        }
    }

    /// <summary>
    /// <para>
    /// Use the creature's fallback item when the hotbar slot is empty or the held item
    /// did not handle the main action.
    /// </para>
    /// <para>
    /// 快捷栏为空或手持物品未处理主操作时，使用生物配置的默认物品。
    /// </para>
    /// </summary>
    private void UseEmptyItem(TileVector tile, Vector2 playerPosition,
        ColliderComponent collider, float deltaSeconds)
    {
        var emptyItem = GetEmptyItem();
        if (emptyItem == null)
        {
            return;
        }

        // The fallback item owns its own cooldown so that a held item rejecting the action
        // cannot consume the cooldown and block bare-handed use.
        // 默认物品使用独立冷却，避免手持物品拒绝操作时占用冷却并挡住空手使用。
        ItemUseService.TryUse(World, GameWorld.PlayerEntity, emptyItem, tile,
            collider.ToBodyCollider(playerPosition), deltaSeconds,
            Volatile.Read(ref _currentTick), ItemActions.Main, _cooldowns,
            placementRotation: GameWorld.PlacementRotation);
    }

    private BaseItem? GetEmptyItem()
    {
        if (GameWorld.PlayerEntity is not { } player ||
            !Entities.IsAlive(player) ||
            !Entities.TryGetComponent<CreatureComponent>(player, out var creature))
        {
            return null;
        }

        var definition = creature.EmptyUseItem;
        if (!ReferenceEquals(definition, _emptyUseItemDefinition))
        {
            _emptyUseItemDefinition = definition;
            _emptyUseItem = definition.IsValid
                ? ItemFactory.Create(AppContext, definition)
                : null;
        }

        return _emptyUseItem;
    }

    private void HandleRotationRequest()
    {
        if (Interlocked.Exchange(ref _rotateRequested, 0) == 0)
        {
            return;
        }

        if (GameWorld.CameraEntity is not { } cameraEntity ||
            !Entities.IsAlive(cameraEntity) ||
            !Entities.TryGetComponent<Transform2D>(cameraEntity, out var cameraTransform) ||
            !Entities.TryGetComponent<CameraComponent>(cameraEntity, out var camera))
        {
            return;
        }

        SDL.GetMouseState(out var mouseX, out var mouseY);
        var target = GetTargetTile(mouseX, mouseY, cameraTransform.Position, camera.Zoom);
        if (World.TryRotateTileAt(target, GameWorld.SignalLayerVisible,
                GameWorld.CircuitLayerVisible))
        {
            LogCat.Debug($"[ItemUse] rotate tile=({target.X},{target.Y})");
        }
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

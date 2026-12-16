using System.Numerics;
using GlimmerWorks.Engine;
using GlimmerWorks.Engine.Items;
using GlimmerWorks.Engine.Log;
using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Engine.World;
using GlimmerWorks.Game.Ecs.Components;
using GlimmerWorks.Engine.Input;
using GlimmerWorks.Game.Items;
using GlimmerWorks.Game.World;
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

    /// <summary>
    /// <para>
    /// Whether a tile rotation at the cursor position was requested from the input thread.
    /// The tick thread consumes and clears this flag atomically.
    /// </para>
    /// <para>
    /// 输入线程是否请求了旋转光标下的瓦片。Tick 线程会原子地读取并清除该标志。
    /// </para>
    /// </summary>
    private bool _rotateRequested;

    private ResourceRef? _emptyUseItemDefinition;
    private BaseItem? _emptyUseItem;

    public override int Order => 200;

    public override IReadOnlyList<Type> DependentComponents { get; } =
        [typeof(PlayerComponent), typeof(ColliderComponent), typeof(Transform2D)];

    public override bool Input(SDL.Event sdlEvent)
    {
        var eventType = (SDL.EventType)sdlEvent.Type;
        return eventType switch
        {
            SDL.EventType.KeyDown => HandleKeyDown(sdlEvent),
            SDL.EventType.MouseWheel => HandleMouseWheel(sdlEvent),
            SDL.EventType.MouseButtonUp => IsUseButton(sdlEvent.Button.Button),
            SDL.EventType.MouseButtonDown => HandleMouseButtonDown(sdlEvent),
            _ => false
        };
    }

    private bool HandleKeyDown(SDL.Event sdlEvent)
    {
        if (!sdlEvent.Key.Repeat &&
            AppContext.InputMapping.Matches(InputAction.RotateTile, sdlEvent.Key.Scancode))
        {
            //Pressed the key to rotate the tile.
            //按下了旋转瓦片的键。
            HandleRotateKey();
            return true;
        }

        return TrySelectSlot(sdlEvent.Key.Scancode);
    }

    private void HandleRotateKey()
    {
        if (GameWorld.Inventory.SelectedItem is TileItem tileItem)
        {
            var next = GameWorld.PlacementRotation.NextAllowed(
                tileItem.TileResource.EffectiveRotationMask);
            GameWorld.PlacementRotation = next;
            LogCat.Debug(
                $"[ItemUse] rotate placement item={tileItem.Definition.ResourceId} " +
                $"rotation={((int)next - 1) * 90}");
            return;
        }

        // With no placeable item selected, rotate the tile under the cursor on the next tick.
        // 没有选中可放置物品时，在下一 Tick 旋转光标下的瓦片。
        Interlocked.Exchange(ref _rotateRequested, true);
    }

    private bool HandleMouseWheel(SDL.Event sdlEvent)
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

    private bool HandleMouseButtonDown(SDL.Event sdlEvent)
    {
        var button = sdlEvent.Button.Button;
        if (!IsUseButton(button))
        {
            return false;
        }

        LogCat.Debug(
            $"[ItemUse] use hold begin button={button} at ({sdlEvent.Button.X},{sdlEvent.Button.Y})");
        Volatile.Write(ref _useHeld, button);
        return true;
    }

    private static bool IsUseButton(uint button)
    {
        return button is 1 or 3;
    }

    public override void OnTick(long deltaMs, long globalTick)
    {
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

        var target = ScreenCoordinateConverter.ScreenToTile(mouseX, mouseY,
            cameraTransform.Position, camera.Zoom);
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
        if (!AppContext.InputMapping.TryGetHotbarSlot(scancode, out var index) ||
            index < 0 || index >= PlayerInventory.HotbarSize)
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
                GameWorld.GlobalTick, action,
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
        var count = Math.Max(1, item.Definition.ConsumeResultCount);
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
            GameWorld.GlobalTick, ItemActions.Main,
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
            _emptyUseItem = ItemFactory.Create(AppContext, definition);
        }

        return _emptyUseItem;
    }

    private void HandleRotationRequest()
    {
        if (!Interlocked.Exchange(ref _rotateRequested, false))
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
        var target = ScreenCoordinateConverter.ScreenToTile(mouseX, mouseY,
            cameraTransform.Position, camera.Zoom);
        if (World.TryRotateTileAt(target, GameWorld.SignalLayerVisible,
                GameWorld.CircuitLayerVisible))
        {
            LogCat.Debug($"[ItemUse] rotate tile=({target.X},{target.Y})");
        }
    }

}

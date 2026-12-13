using System.Numerics;
using GlimmerWorks.Engine;
using GlimmerWorks.Engine.Items;
using GlimmerWorks.Engine.Log;
using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Game.Ecs.Components;
using GlimmerWorks.Game.Graphics.Uniform;
using GlimmerWorks.Game.Items;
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
    private int _eatingHeld;
    private int _eatRequested;
    private long _currentTick;
    private long _lastActionTick = long.MinValue / 2;
    private long _lastEmptyActionTick = long.MinValue / 2;
    private long _lastFoodActionTick = long.MinValue / 2;

    private ResourceRef? _emptyUseItemDefinition;
    private BaseItem? _emptyUseItem;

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
                $"[ItemUse] wheel select slot={next + 1} item={inventory.SelectedItem?.Definition.ResourceId ?? "empty"}");
            return true;
        }

        if (eventType == SDL.EventType.MouseButtonUp)
        {
            if (sdlEvent.Button.Button == 1)
            {
                Volatile.Write(ref _miningHeld, 0);
                return true;
            }

            if (sdlEvent.Button.Button == 3)
            {
                Volatile.Write(ref _placingHeld, 0);
                Volatile.Write(ref _eatingHeld, 0);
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
            // Left click always performs the held item's primary action (mining, shooting).
            // Tile items are placed with right click instead.
            // 左键始终执行手持物品的主操作（挖掘、射击）。方块物品改用右键放置。
            LogCat.Debug($"[ItemUse] mine hold begin at ({sdlEvent.Button.X},{sdlEvent.Button.Y})");
            Volatile.Write(ref _miningHeld, 1);
            return true;
        }

        if (button != 3)
        {
            return false;
        }

        if (IsSelectedFoodItem())
        {
            // Food is consumed with the secondary mouse button; tile items keep using it to place.
            // 食物使用鼠标右键进食；方块物品仍然使用右键放置。
            LogCat.Debug($"[ItemUse] eat hold begin at ({sdlEvent.Button.X},{sdlEvent.Button.Y})");
            Volatile.Write(ref _eatRequested, 1);
            Volatile.Write(ref _eatingHeld, 1);
            return true;
        }

        if (IsSelectedTileItem())
        {
            LogCat.Debug($"[ItemUse] place hold begin at ({sdlEvent.Button.X},{sdlEvent.Button.Y})");
            Volatile.Write(ref _placingHeld, 1);
        }

        return true;
    }

    public override void OnTick(long deltaMs, long globalTick)
    {
        Volatile.Write(ref _currentTick, globalTick);

        var mouseFlags = SDL.GetMouseState(out var mouseX, out var mouseY);
        var miningHeld = Volatile.Read(ref _miningHeld) != 0;
        var placingHeld = Volatile.Read(ref _placingHeld) != 0;
        var eatingHeld = Volatile.Read(ref _eatingHeld) != 0;
        var eatRequested = Volatile.Read(ref _eatRequested) != 0;
        if (eatRequested)
        {
            // A quick click may release the button before the next tick; consume the request
            // so one right click always eats once.
            // 快速点击可能在下一 Tick 前就松开右键，因此单独消费这次请求，保证单击也能进食。
            Volatile.Write(ref _eatRequested, 0);
        }

        if (miningHeld && (mouseFlags & SDL.MouseButtonFlags.Left) == 0)
        {
            Volatile.Write(ref _miningHeld, 0);
            miningHeld = false;
        }

        if ((placingHeld || eatingHeld) && (mouseFlags & SDL.MouseButtonFlags.Right) == 0)
        {
            Volatile.Write(ref _placingHeld, 0);
            Volatile.Write(ref _eatingHeld, 0);
            placingHeld = false;
            eatingHeld = false;
        }

        if (!miningHeld && !placingHeld && !eatingHeld && !eatRequested)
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
        var deltaSeconds = MathF.Min(deltaMs / 1000.0F, 0.1F);
        if (miningHeld && deltaSeconds > 0.0F)
        {
            UseSelectedAbility(target, playerTransform.Position, collider, deltaSeconds);
        }

        if ((eatRequested || eatingHeld) && deltaSeconds > 0.0F)
        {
            UseSelectedFood(target, playerTransform.Position, collider, deltaSeconds);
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
        var selected = inventory.SelectedItem?.Definition.ResourceId ?? "empty";
        LogCat.Info($"[ItemUse] select slot={index + 1} item={selected}");
        return true;
    }

    private void UseSelectedAbility(TileVector tile, Vector2 playerPosition,
        ColliderComponent collider, float deltaSeconds)
    {
        var item = GameWorld.Inventory.SelectedItem;
        if (item != null && item is not TileItem && item is not FoodItem)
        {
            if (!CanAffordMagic(item))
            {
                return;
            }

            var inventory = GameWorld.Inventory;
            var hotbarIndex = inventory.SelectedIndex;
            var countBefore = item.Count;
            var context = new ItemUseContext
            {
                World = World,
                User = GameWorld.PlayerEntity,
                TargetTile = tile,
                UserCollider = collider.ToBodyCollider(playerPosition),
                MainAction = true,
                DeltaSeconds = deltaSeconds,
                TryUseCooldown = TryUseCooldown,
                AdjustHunger = AdjustPlayerHunger,
                AdjustMagic = AdjustPlayerMagic
            };

            if (item.OnUse(AppContext, context))
            {
                if (item.Count < countBefore)
                {
                    inventory.SetHotbarSlot(hotbarIndex, item.Count > 0 ? item : null);
                }

                return;
            }
        }

        UseEmptyItem(tile, playerPosition, collider, deltaSeconds);
    }

    /// <summary>
    /// <para>Eat the selected food item with the secondary mouse button.</para>
    /// <para>使用鼠标右键吃掉当前选中的食物。</para>
    /// </summary>
    private void UseSelectedFood(TileVector tile, Vector2 playerPosition,
        ColliderComponent collider, float deltaSeconds)
    {
        if (GameWorld.Inventory.SelectedItem is not FoodItem item)
        {
            return;
        }

        if (!CanAffordMagic(item))
        {
            return;
        }

        var context = new ItemUseContext
        {
            World = World,
            User = GameWorld.PlayerEntity,
            TargetTile = tile,
            UserCollider = collider.ToBodyCollider(playerPosition),
            MainAction = true,
            DeltaSeconds = deltaSeconds,
            TryUseCooldown = TryUseFoodCooldown,
            AdjustHunger = AdjustPlayerHunger,
            AdjustMagic = AdjustPlayerMagic
        };

        var inventory = GameWorld.Inventory;
        var hotbarIndex = inventory.SelectedIndex;
        var countBefore = item.Count;
        if (item.OnUse(AppContext, context) && item.Count < countBefore)
        {
            inventory.SetHotbarSlot(hotbarIndex, item.Count > 0 ? item : null);
        }
    }

    /// <summary>
    /// <para>
    /// Use the creature's fallback item when the hotbar slot is empty or the held item
    /// did not handle the action.
    /// </para>
    /// <para>
    /// 快捷栏为空或手持物品未处理本次操作时，使用生物配置的默认物品。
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

        if (!CanAffordMagic(emptyItem))
        {
            return;
        }

        // The fallback item owns its own cooldown so that a held item rejecting the action
        // cannot consume the cooldown and block bare-handed use.
        // 默认物品使用独立冷却，避免手持物品拒绝操作时占用冷却并挡住空手使用。
        var context = new ItemUseContext
        {
            World = World,
            User = GameWorld.PlayerEntity,
            TargetTile = tile,
            UserCollider = collider.ToBodyCollider(playerPosition),
            MainAction = true,
            DeltaSeconds = deltaSeconds,
            TryUseCooldown = TryUseEmptyCooldown,
            AdjustHunger = AdjustPlayerHunger,
            AdjustMagic = AdjustPlayerMagic
        };

        emptyItem.OnUse(AppContext, context);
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

    private bool IsSelectedTileItem()
    {
        return GameWorld.Inventory.SelectedItem is TileItem;
    }

    private bool IsSelectedFoodItem()
    {
        return GameWorld.Inventory.SelectedItem is FoodItem;
    }

    private void TryPlace(TileVector tile, Vector2 playerPosition, ColliderComponent collider)
    {
        var item = GameWorld.Inventory.SelectedItem;
        if (item is not TileItem tileItem || item.Count <= 0)
        {
            return;
        }

        var tileResource = tileItem.TileResource;
        if (!CanAffordMagic(tileItem))
        {
            return;
        }

        var context = new ItemUseContext
        {
            World = World,
            User = GameWorld.PlayerEntity,
            TargetTile = tile,
            UserCollider = collider.ToBodyCollider(playerPosition),
            MainAction = true,
            UseRangeTiles = PlaceRange,
            AdjustHunger = AdjustPlayerHunger,
            AdjustMagic = AdjustPlayerMagic
        };

        if (!tileItem.CanPlace(context) ||
            !TryUseCooldown(PlaceCooldownTicks))
        {
            return;
        }

        if (!tileItem.OnUse(AppContext, context))
        {
            return;
        }

        var hotbarIndex = GameWorld.Inventory.SelectedIndex;
        GameWorld.Inventory.SetHotbarSlot(hotbarIndex, item.Count > 0 ? item : null);

        var width = Math.Max(1, tileResource.Width);
        var height = Math.Max(1, tileResource.Height);
        LogCat.Info(
            $"[ItemUse] place item={item.Definition.ResourceId} origin=({tile.X},{tile.Y}) " +
            $"size={width}x{height} layer={tileResource.TileLayerTypes} remaining={item.Count}");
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

    /// <summary>
    /// <para>Whether the player currently has enough magic to use the item.</para>
    /// <para>玩家当前是否有足够的法术值使用该物品。</para>
    /// </summary>
    private bool CanAffordMagic(BaseItem item)
    {
        var cost = item.GetUsingMagicCost();
        if (cost <= 0.0F)
        {
            return true;
        }

        if (GameWorld.PlayerEntity is not { } player ||
            !Entities.IsAlive(player) ||
            !Entities.TryGetComponent<CreatureComponent>(player, out var creature))
        {
            return false;
        }

        if (creature.Magic >= cost)
        {
            return true;
        }

        LogCat.Debug(
            $"[ItemUse] not enough magic item={item.Definition.ResourceId} " +
            $"cost={cost:F1} magic={creature.Magic:F1}");
        return false;
    }

    /// <summary>
    /// <para>
    /// Adjust the player creature's hunger by a signed amount. Positive restores, negative drains.
    /// </para>
    /// <para>
    /// 按带符号的数量调整玩家生物的饥饿度。正数恢复，负数消耗。
    /// </para>
    /// </summary>
    private float AdjustPlayerHunger(float delta)
    {
        if (GameWorld.PlayerEntity is not { } player ||
            !Entities.IsAlive(player) ||
            !Entities.TryGetComponent<CreatureComponent>(player, out var creature))
        {
            return 0.0F;
        }

        var applied = delta >= 0.0F
            ? creature.Feed(delta)
            : -creature.DrainHunger(-delta);
        if (applied != 0.0F)
        {
            Entities.SetComponent(player, creature);
        }

        return applied;
    }

    /// <summary>
    /// <para>
    /// Adjust the player creature's magic by a signed amount. Positive restores, negative drains.
    /// </para>
    /// <para>
    /// 按带符号的数量调整玩家生物的法术值。正数恢复，负数消耗。
    /// </para>
    /// </summary>
    private float AdjustPlayerMagic(float delta)
    {
        if (GameWorld.PlayerEntity is not { } player ||
            !Entities.IsAlive(player) ||
            !Entities.TryGetComponent<CreatureComponent>(player, out var creature))
        {
            return 0.0F;
        }

        var applied = delta >= 0.0F
            ? creature.RestoreMagic(delta)
            : -creature.DrainMagic(-delta);
        if (applied != 0.0F)
        {
            Entities.SetComponent(player, creature);
        }

        return applied;
    }

    private bool TryUseEmptyCooldown(int cooldownTicks)
    {
        var now = Volatile.Read(ref _currentTick);
        if (now - _lastEmptyActionTick < Math.Max(0, cooldownTicks))
        {
            return false;
        }

        _lastEmptyActionTick = now;
        return true;
    }

    private bool TryUseFoodCooldown(int cooldownTicks)
    {
        var now = Volatile.Read(ref _currentTick);
        if (now - _lastFoodActionTick < Math.Max(0, cooldownTicks))
        {
            return false;
        }

        _lastFoodActionTick = now;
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

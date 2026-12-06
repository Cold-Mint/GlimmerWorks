using System.Numerics;
using GlimmerWorks.Engine;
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
    private const int PlaceCooldownMs = 80;
    private const float PlaceRange = 8.0F;
    private const float MiningDamagePerSecond = 100.0F;

    private static readonly TileLayerType[] MiningLayerOrder =
    [
        TileLayerType.Ground,
        TileLayerType.BackgroundDecoration,
        TileLayerType.BackGroud
    ];

    private int _miningHeld;
    private int _placingHeld;
    private long _lastActionTimestamp;

    public override int Order => 200;

    public override IReadOnlyList<Type> DependentComponents { get; } =
        [typeof(PlayerComponent), typeof(Transform2D)];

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
            LogCat.Debug($"[ItemUse] mine hold begin at ({sdlEvent.Button.X},{sdlEvent.Button.Y})");
            Volatile.Write(ref _miningHeld, 1);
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
        var mouseFlags = SDL.GetMouseState(out var mouseX, out var mouseY);
        var miningHeld = Volatile.Read(ref _miningHeld) != 0;
        var placingHeld = Volatile.Read(ref _placingHeld) != 0;
        if (miningHeld && (mouseFlags & SDL.MouseButtonFlags.Left) == 0)
        {
            Volatile.Write(ref _miningHeld, 0);
            miningHeld = false;
        }

        if (placingHeld && (mouseFlags & SDL.MouseButtonFlags.Right) == 0)
        {
            Volatile.Write(ref _placingHeld, 0);
            placingHeld = false;
        }

        if (!miningHeld && !placingHeld)
        {
            return;
        }

        var playerTransform = default(Transform2D);
        var player = default(PlayerComponent);
        var hasPlayer = false;
        if (GameWorld.PlayerEntity is { } storedPlayer && Entities.IsAlive(storedPlayer) &&
            Entities.TryGetComponent<Transform2D>(storedPlayer, out var foundPlayerTransform) &&
            Entities.TryGetComponent<PlayerComponent>(storedPlayer, out var foundPlayer))
        {
            playerTransform = foundPlayerTransform;
            player = foundPlayer;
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
                MineTick(target, playerTransform.Position, deltaSeconds);
            }
        }

        if (placingHeld)
        {
            TryPlace(target, playerTransform.Position, player.BodySize);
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

        if (index < 0 || index >= PlayerInventory.HotbarSize)
        {
            return false;
        }

        var inventory = GameWorld.Inventory;

        inventory.SelectedIndex = index;
        var selected = inventory.SelectedItem?.Item.ResourceId ?? "empty";
        LogCat.Info($"[ItemUse] select slot={index + 1} item={selected}");
        return true;
    }

    private void MineTick(TileVector tile, Vector2 playerPosition, float deltaSeconds)
    {
        var stack = GameWorld.Inventory.SelectedItem;
        var item = stack?.Resolve(AppContext);
        if (item?.GetItemKind() != ItemKind.Ability || item.Ability == null)
        {
            return;
        }

        var ability = item.Ability;
        if (!string.Equals(ability.Type, "mining", StringComparison.OrdinalIgnoreCase) ||
            ability.MineableLayers == 0 ||
            !IsInRange(tile, playerPosition, ability.MiningRange))
        {
            return;
        }

        var layer = FindMineLayer(tile, ability.MineableLayers);
        if (layer == null)
        {
            return;
        }

        var status = World.GetTileStatus(tile, layer.Value);
        if (status == null || status.TerrainType == TerrainType.BedRock)
        {
            return;
        }

        // Multi-cell tiles share one progress entry keyed by their origin so that
        // mining a different cell reuses the existing crack instead of starting over.
        // 多格瓦片以原点作为进度键，挖掘其他格子时会复用已有裂纹而不是重新开始。
        var origin = status.IsLargeTilePart ? status.LargeTileOrigin : tile;

        var hardness = MathF.Max(1.0F, status.TileResource?.Hardness ?? 100.0F);
        var damage = MathF.Max(0.0F, ability.MiningEfficiency) * MiningDamagePerSecond * deltaSeconds;
        if (damage <= 0.0F)
        {
            return;
        }

        var previousProgress = World.GetMiningProgress(origin, layer.Value);
        var progress = World.AddMiningProgress(origin, layer.Value, damage);
        if (previousProgress <= 0.0F)
        {
            LogCat.Debug(
                $"[ItemUse] start mining item={item.ResourceId} tile=({tile.X},{tile.Y}) " +
                $"layer={layer.Value} hardness={hardness:F1} efficiency={ability.MiningEfficiency:F2}");
        }

        if (progress < hardness)
        {
            return;
        }

        var minedTile = status.TileResource;
        var width = System.Math.Max(1, minedTile?.Width ?? 1);
        var height = System.Math.Max(1, minedTile?.Height ?? 1);
        var airReference = World.Dimension.GetTileRef(TerrainType.Air, layer.Value);
        var clearedAll = true;
        for (var offsetY = 0; offsetY < height; offsetY++)
        {
            for (var offsetX = 0; offsetX < width; offsetX++)
            {
                var cell = new TileVector(origin.X + offsetX, origin.Y + offsetY);
                if (!World.SetTile(cell, layer.Value, airReference, TerrainType.Air))
                {
                    clearedAll = false;
                }
            }
        }

        if (clearedAll)
        {
            LogCat.Info(
                $"[ItemUse] mine item={item.ResourceId} origin=({origin.X},{origin.Y}) " +
                $"size={width}x{height} layer={layer.Value}");

            if (minedTile?.LootTable is { IsValid: true } lootTable)
            {
                var drops = LootTableService.Roll(AppContext, lootTable);
                var dropPosition = new Vector2(
                    (origin.X + width * 0.5F) * EngineConstant.TilePixelSize,
                    (origin.Y + height * 0.5F) * EngineConstant.TilePixelSize);
                foreach (var drop in drops)
                {
                    ItemDropFactory.Spawn(GameWorld, dropPosition, drop);
                }
            }
        }
    }

    private void TryPlace(TileVector tile, Vector2 playerPosition, Size bodySize)
    {
        var stack = GameWorld.Inventory.SelectedItem;
        if (stack == null || stack.Count <= 0)
        {
            return;
        }

        var item = stack.Resolve(AppContext);
        if (item?.GetItemKind() != ItemKind.Tile || string.IsNullOrEmpty(item.Tile.ResourceId) ||
            !IsInRange(tile, playerPosition, PlaceRange))
        {
            return;
        }

        var tileResource = AppContext.DataRepository.Get<TileResource>(item.Tile);
        if (tileResource == null || !tileResource.TileLayerType.IsSingleLayer())
        {
            return;
        }

        var width = System.Math.Max(1, tileResource.Width);
        var height = System.Math.Max(1, tileResource.Height);
        for (var offsetY = 0; offsetY < height; offsetY++)
        {
            for (var offsetX = 0; offsetX < width; offsetX++)
            {
                var cell = new TileVector(tile.X + offsetX, tile.Y + offsetY);
                if (!IsInRange(cell, playerPosition, PlaceRange) ||
                    !World.IsTileLayerEmpty(cell, tileResource.TileLayerType) ||
                    OverlapsPlayer(cell, playerPosition, bodySize))
                {
                    return;
                }
            }
        }

        if (!TryUseCooldown(PlaceCooldownMs))
        {
            return;
        }

        var placedAll = true;
        for (var offsetY = 0; offsetY < height; offsetY++)
        {
            for (var offsetX = 0; offsetX < width; offsetX++)
            {
                var cell = new TileVector(tile.X + offsetX, tile.Y + offsetY);
                if (!World.SetTile(cell, tileResource.TileLayerType, item.Tile, TerrainType.Structure, tile))
                {
                    placedAll = false;
                }
            }
        }

        if (!placedAll)
        {
            return;
        }

        var consumed = GameWorld.Inventory.ConsumeSelectedItem();
        var remaining = GameWorld.Inventory.SelectedItem?.Count ?? 0;
        LogCat.Info(
            $"[ItemUse] place item={item.ResourceId} origin=({tile.X},{tile.Y}) " +
            $"size={width}x{height} layer={tileResource.TileLayerType} remaining={remaining}");
        if (!consumed)
        {
            LogCat.Warn("[ItemUse] placed a tile but failed to consume the selected item.");
        }
    }

    private TileLayerType? FindMineLayer(TileVector tile, int mineableLayers)
    {
        foreach (var layer in MiningLayerOrder)
        {
            if ((mineableLayers & (int)layer) == 0 || World.IsTileLayerEmpty(tile, layer))
            {
                continue;
            }

            return layer;
        }

        return null;
    }

    private bool TryUseCooldown(int cooldownMs)
    {
        var now = Environment.TickCount64;
        if (now - _lastActionTimestamp < System.Math.Max(0, cooldownMs))
        {
            return false;
        }

        _lastActionTimestamp = now;
        return true;
    }

    private static bool IsInRange(TileVector tile, Vector2 playerPosition, float rangeTiles)
    {
        var tileCenterX = (tile.X + 0.5F) * EngineConstant.TilePixelSize;
        var tileCenterY = (tile.Y + 0.5F) * EngineConstant.TilePixelSize;
        var dx = tileCenterX - playerPosition.X;
        var dy = tileCenterY - playerPosition.Y;
        var rangePixels = System.Math.Max(0.0F, rangeTiles) * EngineConstant.TilePixelSize;
        return dx * dx + dy * dy <= rangePixels * rangePixels;
    }

    private static bool OverlapsPlayer(TileVector tile, Vector2 playerPosition, Size bodySize)
    {
        var halfWidth = bodySize.X * 0.5F;
        var halfHeight = bodySize.Y * 0.5F;
        var left = tile.X * (float)EngineConstant.TilePixelSize;
        var right = left + EngineConstant.TilePixelSize;
        var bottom = tile.Y * (float)EngineConstant.TilePixelSize;
        var top = bottom + EngineConstant.TilePixelSize;
        return left < playerPosition.X + halfWidth && right > playerPosition.X - halfWidth &&
               bottom < playerPosition.Y + halfHeight && top > playerPosition.Y - halfHeight;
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

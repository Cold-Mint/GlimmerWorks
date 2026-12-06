using System.Numerics;
using GlimmerWorks.Engine;
using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Engine.World;
using GlimmerWorks.Game.Graphics.Rendering;
using GlimmerWorks.Game.Graphics.Uniform;
using JetBrains.Annotations;
using SDL3;

namespace GlimmerWorks.Game.Ecs.systems;

/// <summary>
/// <para>MiningOverlaySystem</para>
/// <para>绘制挖掘裂纹和鼠标目标框。裂纹位于瓦片之上、角色之下。</para>
/// </summary>
[UsedImplicitly]
public class MiningOverlaySystem : GameSystem
{
    private const float PlaceRange = 8.0F;

    private static readonly ResourceRef[] CrackMaterials = Enumerable.Range(0, 10)
        .Select(index => ResourceRef.Create(ResourceType.Material, ResourceRef.CoreDataPackId,
            $"cracks_{index}"))
        .ToArray();

    private static readonly TileLayerType[] HoverLayerOrder =
    [
        TileLayerType.Ground,
        TileLayerType.BackgroundDecoration,
        TileLayerType.BackGroud
    ];

    public override int Order => 50;

    public override void OnDraw(Renderer2D renderer)
    {
        foreach (var entry in World.GetMiningProgressEntries())
        {
            var status = World.GetTileStatus(entry.Tile, entry.Layer);
            if (status?.TileResource is not { } tileResource)
            {
                continue;
            }

            var hardness = MathF.Max(1.0F, tileResource.Hardness);
            var stage = System.Math.Clamp(
                (int)(entry.Progress / hardness * CrackMaterials.Length),
                0,
                CrackMaterials.Length - 1);
            var material = renderer.LoadMaterial(CrackMaterials[stage]);
            if (material == null)
            {
                continue;
            }

            var progressRect = GetTileRect(entry.Tile, status, tileResource);
            renderer.DrawMaterialWorld(material, progressRect, new Color(255, 255, 255, 255));
        }

        SDL.GetMouseState(out var mouseX, out var mouseY);
        var target = GetTargetTile(mouseX, mouseY, renderer.CameraPosition, renderer.CameraZoom);
        var snapshot = GameWorld.RenderSnapshot.Current;
        var stack = GameWorld.Inventory.SelectedItem;
        var item = stack?.Resolve(AppContext);
        if (item?.GetItemKind() == ItemKind.Tile && !string.IsNullOrEmpty(item.Tile.ResourceId))
        {
            var tileResource = AppContext.DataRepository.Get<TileResource>(item.Tile);
            if (tileResource != null && tileResource.TileLayerType.IsSingleLayer())
            {
                var width = System.Math.Max(1, tileResource.Width);
                var height = System.Math.Max(1, tileResource.Height);
                var allValid = true;
                var validColor = new Color(80, 160, 255, 190);
                var invalidColor = new Color(255, 80, 80, 190);

                for (var offsetY = 0; offsetY < height; offsetY++)
                {
                    for (var offsetX = 0; offsetX < width; offsetX++)
                    {
                        var cell = new TileVector(target.X + offsetX, target.Y + offsetY);
                        var valid = snapshot.HasPlayer &&
                                    IsInRange(cell, snapshot.PlayerCurrent, PlaceRange) &&
                                    World.IsTileLayerEmpty(cell, tileResource.TileLayerType) &&
                                    !OverlapsPlayer(cell, snapshot.PlayerCurrent, snapshot.PlayerBodySize);
                        allValid &= valid;

                        var cellRect = new WorldRect(
                            cell.X * (float)EngineConstant.TilePixelSize,
                            cell.Y * (float)EngineConstant.TilePixelSize,
                            EngineConstant.TilePixelSize,
                            EngineConstant.TilePixelSize);
                        var color = valid ? validColor : invalidColor;
                        renderer.FillWorldRectangle(cellRect,
                            new Color(color.R, color.G, color.B, 70));
                        renderer.DrawRectangle(renderer.WorldToScreen(cellRect), color, 1.0F);
                    }
                }

                if (allValid)
                {
                    var materialReference = tileResource.MaterialList.FirstOrDefault();
                    var material = materialReference != null ? renderer.LoadMaterial(materialReference) : null;
                    if (material != null)
                    {
                        var ghostRect = new WorldRect(
                            target.X * (float)EngineConstant.TilePixelSize,
                            target.Y * (float)EngineConstant.TilePixelSize,
                            width * (float)EngineConstant.TilePixelSize,
                            height * (float)EngineConstant.TilePixelSize);
                        renderer.DrawMaterialWorld(material, ghostRect,
                            new Color(120, 180, 255, 120));
                    }
                }

                return;
            }
        }

        var tileRect = GetHoveredTileRect(target);
        renderer.DrawRectangle(renderer.WorldToScreen(tileRect), new Color(255, 255, 255, 160), 1.5F);
    }

    /// <summary>
    /// <para>Get the full rect of a tile, including every cell it covers.</para>
    /// <para>获取瓦片的完整矩形，包括它覆盖的所有格子。</para>
    /// </summary>
    private static WorldRect GetTileRect(TileVector tile, TileStatus status, TileResource tileResource)
    {
        var origin = status.IsLargeTilePart ? status.LargeTileOrigin : tile;
        var width = System.Math.Max(1, tileResource.Width);
        var height = System.Math.Max(1, tileResource.Height);
        return new WorldRect(
            origin.X * (float)EngineConstant.TilePixelSize,
            origin.Y * (float)EngineConstant.TilePixelSize,
            width * (float)EngineConstant.TilePixelSize,
            height * (float)EngineConstant.TilePixelSize);
    }

    /// <summary>
    /// <para>Get the rect of the visible tile under the cursor, falling back to one cell when empty.</para>
    /// <para>获取光标下可见瓦片的矩形；没有瓦片时退回单个格子。</para>
    /// </summary>
    private WorldRect GetHoveredTileRect(TileVector tile)
    {
        foreach (var layer in HoverLayerOrder)
        {
            var status = World.GetTileStatus(tile, layer);
            if (status?.TileResource is not { } tileResource || tileResource.MaterialList.Count == 0)
            {
                continue;
            }

            return GetTileRect(tile, status, tileResource);
        }

        return new WorldRect(
            tile.X * (float)EngineConstant.TilePixelSize,
            tile.Y * (float)EngineConstant.TilePixelSize,
            EngineConstant.TilePixelSize,
            EngineConstant.TilePixelSize);
    }

    private static TileVector GetTargetTile(float mouseX, float mouseY, System.Numerics.Vector2 cameraPosition,
        float cameraZoom)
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

    private static bool IsInRange(TileVector tile, Vector2 playerPosition, float rangeTiles)
    {
        var tileCenterX = (tile.X + 0.5F) * EngineConstant.TilePixelSize;
        var tileCenterY = (tile.Y + 0.5F) * EngineConstant.TilePixelSize;
        var dx = tileCenterX - playerPosition.X;
        var dy = tileCenterY - playerPosition.Y;
        var rangePixels = MathF.Max(0.0F, rangeTiles) * EngineConstant.TilePixelSize;
        return dx * dx + dy * dy <= rangePixels * rangePixels;
    }

    private static bool OverlapsPlayer(TileVector tile, Vector2 playerPosition, Size bodySize)
    {
        if (bodySize.X <= 0 || bodySize.Y <= 0)
        {
            return false;
        }

        var halfWidth = bodySize.X * 0.5F;
        var halfHeight = bodySize.Y * 0.5F;
        var left = tile.X * (float)EngineConstant.TilePixelSize;
        var right = left + EngineConstant.TilePixelSize;
        var bottom = tile.Y * (float)EngineConstant.TilePixelSize;
        var top = bottom + EngineConstant.TilePixelSize;
        return left < playerPosition.X + halfWidth && right > playerPosition.X - halfWidth &&
               bottom < playerPosition.Y + halfHeight && top > playerPosition.Y - halfHeight;
    }

    private static int FloorToInt(float value)
    {
        return (int)MathF.Floor(value);
    }
}

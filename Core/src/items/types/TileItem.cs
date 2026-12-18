using System.Numerics;
using GlimmerWorks.Core.Math;
using GlimmerWorks.Core.Mods;
using GlimmerWorks.Core.Mods.Resources;
using GlimmerWorks.Core.World.Tile;
using GlimmerWorks.Core.Mods.Resources.Item;
using GlimmerWorks.Core.Mods.Resources.Tile;

namespace GlimmerWorks.Core.Items.Types;
/// <summary>
/// <para>A placeable tile item.</para>
/// <para>可放置瓦片的物品。</para>
/// </summary>
internal class TileItem(TileItemResource resource, TileResource tileResource, ItemStatus itemStatus)
    : BaseItem<TileItemResource>(resource, itemStatus)
{
    private const int PlaceCooldownTicks = 2;

    /// <summary>
    /// <para>The tile resource this item places.</para>
    /// <para>该物品放置的瓦片资源。</para>
    /// </summary>
    public TileResource TileResource => tileResource;

    protected override int GetUseCooldownTicks()
    {
        return PlaceCooldownTicks;
    }

    /// <summary>
    /// <para>Whether every cell needed by this tile can be placed at the target position.</para>
    /// <para>目标位置需要的所有格子是否都能放置该瓦片。</para>
    /// </summary>
    public bool CanPlace(ItemUseContext context)
    {
        if (!tileResource.TileLayerTypes.IsSingleLayer())
        {
            return false;
        }

        var rotation = context.PlacementRotation.Normalize(tileResource.EffectiveRotationMask);
        var (width, height) = TileRotationExtensions.RotatedSize(
            tileResource.Width, tileResource.Height, rotation);
        for (var offsetY = 0; offsetY < height; offsetY++)
        {
            for (var offsetX = 0; offsetX < width; offsetX++)
            {
                var cell = new TileVector(
                    context.TargetTile.X + offsetX,
                    context.TargetTile.Y + offsetY);
                if (!context.World.IsTileInsideWorld(cell) ||
                    !IsInRange(cell, context.UserCollider.Center, context.UseRangeTiles) ||
                    context.World.IsTileLayerEmpty(cell, tileResource.TileLayerTypes) != TileLayerEmptyResult.True ||
                    context.UserCollider.Overlaps(cell))
                {
                    return false;
                }
            }
        }

        return true;
    }

    protected override bool DoUse(AppContext appContext, ItemUseContext context)
    {
        if (!CanPlace(context))
        {
            return false;
        }

        var tileReference = new ResourceRef
        {
            RequesterPackId = tileResource.PackId,
            TargetPackId = tileResource.PackId,
            ResourceType = "tile",
            ResourceId = tileResource.ResourceId
        };

        var width = System.Math.Max(1, tileResource.Width);
        var height = System.Math.Max(1, tileResource.Height);
        var rotation = context.PlacementRotation.Normalize(tileResource.EffectiveRotationMask);
        (width, height) = TileRotationExtensions.RotatedSize(width, height, rotation);
        for (var offsetY = 0; offsetY < height; offsetY++)
        {
            for (var offsetX = 0; offsetX < width; offsetX++)
            {
                var cell = new TileVector(
                    context.TargetTile.X + offsetX,
                    context.TargetTile.Y + offsetY);
                if (!context.World.SetTile(
                        cell,
                        tileResource.TileLayerTypes,
                        tileReference,
                        context.TargetTile,
                        rotation))
                {
                    return false;
                }
            }
        }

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
}
using System.Numerics;
using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Engine.World;
using GlimmerWorks.Engine.World.Terrain;

namespace GlimmerWorks.Engine.Items;

/// <summary>
/// <para>A placeable tile item.</para>
/// <para>可放置瓦片的物品。</para>
/// </summary>
public class TileItem(TileResource resource, ItemStatus itemStatus)
    : BaseItem<TileResource>(resource, itemStatus)
{
    /// <summary>
    /// <para>Whether every cell needed by this tile can be placed at the target position.</para>
    /// <para>目标位置需要的所有格子是否都能放置该瓦片。</para>
    /// </summary>
    public bool CanPlace(ItemUseContext context)
    {
        if (!context.MainAction)
        {
            return false;
        }

        if (!Resource.TileLayerTypes.IsSingleLayer())
        {
            return false;
        }

        var width = System.Math.Max(1, Resource.Width);
        var height = System.Math.Max(1, Resource.Height);
        for (var offsetY = 0; offsetY < height; offsetY++)
        {
            for (var offsetX = 0; offsetX < width; offsetX++)
            {
                var cell = new TileVector(
                    context.TargetTile.X + offsetX,
                    context.TargetTile.Y + offsetY);
                if (!context.World.IsTileInsideWorld(cell) ||
                    !IsInRange(cell, context.UserCollider.Center, context.UseRangeTiles) ||
                    !context.World.IsTileLayerEmpty(cell, Resource.TileLayerTypes) ||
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
            RequesterPackId = Resource.PackId,
            TargetPackId = Resource.PackId,
            ResourceType = "tile",
            ResourceId = Resource.ResourceId
        };

        var width = System.Math.Max(1, Resource.Width);
        var height = System.Math.Max(1, Resource.Height);
        for (var offsetY = 0; offsetY < height; offsetY++)
        {
            for (var offsetX = 0; offsetX < width; offsetX++)
            {
                var cell = new TileVector(
                    context.TargetTile.X + offsetX,
                    context.TargetTile.Y + offsetY);
                if (!context.World.SetTile(
                        cell,
                        Resource.TileLayerTypes,
                        tileReference,
                        TerrainType.Structure,
                        context.TargetTile))
                {
                    return false;
                }
            }
        }

        ItemStatus.Count--;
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
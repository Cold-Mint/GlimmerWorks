using System.Numerics;
using GlimmerWorks.Core;
using GlimmerWorks.Core.Items;
using GlimmerWorks.Core.Math;
using GlimmerWorks.Core.Mods.Resources;
using GlimmerWorks.Core.World;
using GlimmerWorks.Core.World.Circuits;
using GlimmerWorks.Core.World.Terrain;
using AppContext = GlimmerWorks.Core.AppContext;

namespace GlimmerWorks.Visual.Items;

/// <summary>
/// <para>Instantly removes wire tiles from the configured overlay layer and rolls their loot.</para>
/// <para>瞬间拆除指定覆盖层上的导线，并生成其战利品掉落。</para>
/// </summary>
internal class WireCutterItem(WireCutterItemResource resource, ItemStatus itemStatus)
    : BaseItem<WireCutterItemResource>(resource, itemStatus)
{
    protected override int GetUseCooldownTicks()
    {
        return 2;
    }

    protected override bool DoUse(AppContext appContext, ItemUseContext context)
    {
        throw new NotImplementedException();
        // var layer = ItemResource.CutLayer;
        // if (!layer.IsSingleLayer() ||
        //     layer is not (TileLayerTypes.Signal or TileLayerTypes.Circuit))
        // {
        //     return false;
        // }
        //
        // var tile = context.TargetTile;
        // if (!IsInRange(tile, context.UserCollider.Center, ItemResource.CutRange))
        // {
        //     return false;
        // }
        //
        // var status = context.World.GetTileStatus(tile, layer);
        // if (status?.TileResource is not { } tileResource)
        // {
        //     return false;
        // }
        //
        // var device = appContext.DataRepository.Get<CircuitDeviceResource>(
        //     tileResource.CircuitDevice);
        // if (device == null ||
        //     (ItemResource.RequireWire && device.Kind != CircuitDeviceKind.Wire))
        // {
        //     return false;
        // }
        //
        // var airReference = context.World.Dimension.GetTileRef(TerrainType.Air, layer);
        // if (!context.World.SetTile(tile, layer, airReference))
        // {
        //     return false;
        // }
        //
        // var position = new Vector2(
        //     (tile.X + 0.5F) * EngineConstant.TilePixelSize,
        //     (tile.Y + 0.5F) * EngineConstant.TilePixelSize);
        //
        // if (context.World is GameWorldContext world)
        // {
        //     world.Audio.PlaySound(tileResource.BreakSound, position);
        //     if (appContext is GameAppContext gameAppContext)
        //     {
        //         var drops = LootTableService.Roll(gameAppContext, tileResource.LootTable);
        //         foreach (var drop in drops)
        //         {
        //             ItemDropFactory.Spawn(world, position, drop);
        //         }
        //     }
        // }
        //
        // return true;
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
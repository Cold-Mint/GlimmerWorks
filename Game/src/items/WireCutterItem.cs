using System.Numerics;
using GlimmerWorks.Engine;
using GlimmerWorks.Engine.Items;
using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Engine.World;
using GlimmerWorks.Engine.World.Circuits;
using GlimmerWorks.Engine.World.Terrain;
using GlimmerWorks.Game.World;
using AppContext = GlimmerWorks.Engine.AppContext;

namespace GlimmerWorks.Game.Items;

/// <summary>
/// <para>Instantly removes wire tiles from the configured overlay layer and rolls their loot.</para>
/// <para>瞬间拆除指定覆盖层上的导线，并生成其战利品掉落。</para>
/// </summary>
public class WireCutterItem(WireCutterItemResource resource, ItemStatus itemStatus)
    : BaseItem<WireCutterItemResource>(resource, itemStatus)
{
    protected override ItemActions GetFocusedItemActions()
    {
        return ItemActions.Main;
    }

    protected override bool DoUse(AppContext appContext, ItemUseContext context)
    {
        var layer = Resource.CutLayer;
        if (!layer.IsSingleLayer() ||
            layer is not (TileLayerTypes.Signal or TileLayerTypes.Circuit))
        {
            return false;
        }

        var tile = context.TargetTile;
        if (!IsInRange(tile, context.UserCollider.Center, Resource.CutRange))
        {
            return false;
        }

        var status = context.World.GetTileStatus(tile, layer);
        if (status?.TileResource?.CircuitDevice.IsValid != true)
        {
            return false;
        }

        if (Resource.RequireWire)
        {
            var device = appContext.DataRepository.Get<CircuitDeviceResource>(
                status.TileResource.CircuitDevice);
            if (device == null || device.Kind != CircuitDeviceKind.Wire)
            {
                return false;
            }
        }

        if (context.Cooldowns != null &&
            !context.Cooldowns.TryUse(this, context.CurrentTick, Resource.CutCooldownTicks))
        {
            return false;
        }

        var airReference = context.World.Dimension.GetTileRef(TerrainType.Air, layer);
        if (!context.World.SetTile(tile, layer, airReference, TerrainType.Air))
        {
            return false;
        }

        var position = new Vector2(
            (tile.X + 0.5F) * EngineConstant.TilePixelSize,
            (tile.Y + 0.5F) * EngineConstant.TilePixelSize);

        if (context.World is GameWorldContext world)
        {
            world.Audio.PlaySound(status.TileResource.BreakSound, position);
            if (appContext is GameAppContext gameAppContext &&
                status.TileResource.LootTable.IsValid)
            {
                var drops = LootTableService.Roll(gameAppContext, status.TileResource.LootTable);
                foreach (var drop in drops)
                {
                    ItemDropFactory.Spawn(world, position, drop);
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

using System.Numerics;
using GlimmerWorks.Engine;
using GlimmerWorks.Engine.Items;
using GlimmerWorks.Engine.Items.Abilities;
using GlimmerWorks.Engine.Log;
using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Engine.World;
using GlimmerWorks.Engine.World.Terrain;
using GlimmerWorks.Game.Ecs.Components;
using GlimmerWorks.Game.World;
using AppContext = GlimmerWorks.Engine.AppContext;

namespace GlimmerWorks.Game.Items;

/// <summary>
/// <para>A runtime mining ability item, such as a pickaxe or hammer.</para>
/// <para>运行时挖掘能力物品，例如镐子或锤子。</para>
/// </summary>
public class MiningAbilityItem(MiningAbilityItemResource resource, ItemStatus itemStatus)
    : AbilityItem<MiningAbilityItemResource>(resource, itemStatus)
{
    private const float MiningDamagePerSecond = 100.0F;

    private static readonly TileLayerTypes[] MiningLayerOrder =
    [
        TileLayerTypes.Signal,
        TileLayerTypes.Circuit,
        TileLayerTypes.Ground,
        TileLayerTypes.BackgroundDecoration,
        TileLayerTypes.BackGroud
    ];


    private static TileLayerTypes? FindMineLayer(WorldContext world, TileVector tile,
        int mineableLayers, bool showSignalLayer, bool showCircuitLayer)
    {
        foreach (var layer in MiningLayerOrder)
        {
            if (layer == TileLayerTypes.Signal && !showSignalLayer)
            {
                continue;
            }

            if (layer == TileLayerTypes.Circuit && !showCircuitLayer)
            {
                continue;
            }

            var canMine = (mineableLayers & (int)layer) != 0;
            if (!canMine && layer is TileLayerTypes.Signal or TileLayerTypes.Circuit)
            {
                // Signal/circuit devices are overlays; any tool that can mine the ground
                // can remove them when the layer is visible.
                // 信号/电路设备是覆盖层；图层可见时，能挖地面的工具都可以拆除它们。
                canMine = (mineableLayers & (int)TileLayerTypes.Ground) != 0;
            }

            if (!canMine || world.IsTileLayerEmpty(tile, layer))
            {
                continue;
            }

            return layer;
        }

        return null;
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

    protected override ItemActions GetFocusedItemActions()
    {
        return ItemActions.Main;
    }

    protected override bool DoAbilityUse(AppContext appContext, ItemUseContext context)

    {
        if (
            Resource.MineableLayers == 0 ||
            !IsInRange(context.TargetTile, context.UserCollider.Center, Resource.MiningRange))
        {
            return false;
        }

        var showSignalLayer = context.World is GameWorldContext { SignalLayerVisible: true };
        var showCircuitLayer = context.World is GameWorldContext { CircuitLayerVisible: true };
        var layer = FindMineLayer(context.World, context.TargetTile, Resource.MineableLayers,
            showSignalLayer, showCircuitLayer);
        if (layer == null)
        {
            return false;
        }

        var status = context.World.GetTileStatus(context.TargetTile, layer.Value);
        if (status == null || status.TerrainType == TerrainType.BedRock)
        {
            return false;
        }

        // Multi-cell tiles share one progress entry keyed by their origin so that
        // mining a different cell reuses the existing crack instead of starting over.
        // 多格瓦片以原点作为进度键，挖掘其他格子时会复用已有裂纹而不是重新开始。
        var origin = status.IsLargeTilePart ? status.LargeTileOrigin : context.TargetTile;
        var useSeconds = MathF.Max(context.DeltaSeconds,
            Resource.CooldownTicks / (float)EngineConstant.TicksPerSecond);
        var damage = MathF.Max(0.0F, Resource.MiningEfficiency) *
                     MiningDamagePerSecond * useSeconds;
        if (damage <= 0.0F)
        {
            return false;
        }

        var world = (GameWorldContext)context.World;
        var previousProgress = context.World.GetMiningProgress(origin, layer.Value);
        var result = TileDamageService.ApplyDamage(world, origin, layer.Value, damage,
            $"tool={Resource.ResourceId}", 220);
        if (result != TileDamageResult.None)
        {
            DrainMiningHunger(world, context, status.TileResource, damage, previousProgress);
        }

        if (previousProgress <= 0.0F && result != TileDamageResult.None)
        {
            var hardness = MathF.Max(1.0F, status.TileResource?.Hardness ?? 100.0F);
            LogCat.Debug(
                $"[ItemUse] start mining item={Resource.ResourceId} " +
                $"tile=({context.TargetTile.X},{context.TargetTile.Y}) " +
                $"layer={layer.Value} hardness={hardness:F1} " +
                $"efficiency={Resource.MiningEfficiency:F2}");
        }

        return result != TileDamageResult.None;
    }

    /// <summary>
    /// <para>
    /// Charge the user's hunger for the mining progress this hit actually made. The tile's
    /// configured cost is the total for a full break, so partial hits only pay their share.
    /// </para>
    /// <para>
    /// 按本次敲击实际造成的挖掘进度扣除使用者饥饿度。瓦片配置的是完整破坏的总成本，
    /// 因此未挖穿时只按比例扣除。
    /// </para>
    /// </summary>
    private static void DrainMiningHunger(GameWorldContext world, ItemUseContext context,
        TileResource? tileResource, float damage, float previousProgress)
    {
        var hungerCost = MathF.Max(0.0F, tileResource?.MiningHungerCost ?? 0.0F);
        if (hungerCost <= 0.0F || context.User is not { } user)
        {
            return;
        }

        var hardness = MathF.Max(1.0F, tileResource?.Hardness ?? 100.0F);
        var remaining = MathF.Max(0.0F, hardness - previousProgress);
        var effectiveDamage = MathF.Min(MathF.Max(0.0F, damage), remaining);
        if (effectiveDamage <= 0.0F)
        {
            return;
        }

        if (!world.EntityManager.TryGetComponent<CreatureComponent>(user, out var creature))
        {
            return;
        }

        var drained = creature.DrainHunger(hungerCost * effectiveDamage / hardness);
        if (drained > 0.0F)
        {
            world.EntityManager.SetComponent(user, creature);
        }
    }
}
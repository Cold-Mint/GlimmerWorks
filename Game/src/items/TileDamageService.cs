using GlimmerWorks.Engine;
using System.Collections.Concurrent;
using GlimmerWorks.Engine.Log;
using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Engine.World;
using GlimmerWorks.Engine.World.Terrain;
using GlimmerWorks.Game.World;

namespace GlimmerWorks.Game.Items;

/// <summary>
/// <para>
/// Applies damage to tiles using the same persistent mining-progress store as normal mining.
/// Tools and projectiles both use this service, so cracks survive chunk unload/reload.
/// </para>
/// <para>
/// 使用与普通挖掘相同的持久化挖掘进度来伤害瓦片。工具和弹丸都调用此服务，因此裂痕可以在
/// 区块卸载/重新加载后保留。
/// </para>
/// </summary>
public static class TileDamageService
{
    private static readonly ConcurrentDictionary<(TileVector Tile, TileLayerTypes Layer, string Source), long>
        LastHitSoundTicks = [];

    public static TileDamageResult ApplyDamage(GameWorldContext world, TileVector tile,
        TileLayerTypes layer, float damage, string source, int hitSoundCooldownMs = 0)
    {
        if (damage <= 0.0F)
        {
            return TileDamageResult.None;
        }

        var status = world.GetTileStatus(tile, layer);
        if (status == null ||
            status.TerrainType == TerrainType.BedRock ||
            string.IsNullOrEmpty(status.TileResourceRef.ResourceId))
        {
            return TileDamageResult.None;
        }

        var origin = status.IsLargeTilePart ? status.LargeTileOrigin : tile;
        var hardness = MathF.Max(1.0F, status.TileResource?.Hardness ?? 100.0F);
        var progress = world.AddMiningProgress(origin, layer, damage);
        if (progress < hardness)
        {
            PlayHitSound(world, status.TileResource, tile, layer, source, hitSoundCooldownMs);
            return TileDamageResult.Damaged;
        }

        var minedTile = status.TileResource;
        var canonicalWidth = Math.Max(1, minedTile?.Width ?? 1);
        var canonicalHeight = Math.Max(1, minedTile?.Height ?? 1);
        var (width, height) = TileRotationExtensions.RotatedSize(
            canonicalWidth, canonicalHeight, status.Rotation);
        var airReference = world.Dimension.GetTileRef(TerrainType.Air, layer);
        var clearedAll = true;
        for (var offsetY = 0; offsetY < height; offsetY++)
        {
            for (var offsetX = 0; offsetX < width; offsetX++)
            {
                var cell = new TileVector(origin.X + offsetX, origin.Y + offsetY);
                if (!world.SetTile(cell, layer, airReference, TerrainType.Air))
                {
                    clearedAll = false;
                }
            }
        }

        if (!clearedAll)
        {
            return TileDamageResult.Damaged;
        }

        world.ClearMiningProgress(origin, layer);
        LogCat.Info(
            $"[TileDamage] break source={source} origin=({origin.X},{origin.Y}) " +
            $"size={width}x{height} layer={layer}");

        var dropPosition = new System.Numerics.Vector2(
            (origin.X + width * 0.5F) * EngineConstant.TilePixelSize,
            (origin.Y + height * 0.5F) * EngineConstant.TilePixelSize);
        world.Audio.PlaySound(minedTile?.BreakSound ?? new ResourceRef(), dropPosition);
        if (minedTile?.LootTable is { IsValid: true } lootTable)
        {
            var drops = LootTableService.Roll((GameAppContext)world.AppContext, lootTable);
            foreach (var drop in drops)
            {
                ItemDropFactory.Spawn(world, dropPosition, drop);
            }
        }

        return TileDamageResult.Destroyed;
    }

    private static void PlayHitSound(GameWorldContext world, TileResource? tileResource,
        TileVector tile, TileLayerTypes layer, string source, int cooldownMs)
    {
        if (tileResource?.HitSound is not { IsValid: true } hitSound)
        {
            return;
        }

        if (cooldownMs > 0)
        {
            var now = Environment.TickCount64;
            var key = (tile, layer, source);
            if (LastHitSoundTicks.TryGetValue(key, out var last) &&
                now - last < cooldownMs)
            {
                return;
            }

            LastHitSoundTicks[key] = now;
        }

        var position = new System.Numerics.Vector2(
            (tile.X + 0.5F) * EngineConstant.TilePixelSize,
            (tile.Y + 0.5F) * EngineConstant.TilePixelSize);
        world.Audio.PlaySound(hitSound, position);
    }
}

/// <summary>
/// <para>Result of applying damage to a tile.</para>
/// <para>对瓦片造成伤害的结果。</para>
/// </summary>
public enum TileDamageResult
{
    None,
    Damaged,
    Destroyed
}

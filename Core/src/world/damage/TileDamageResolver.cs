using System.Numerics;
using GlimmerWorks.Core.Math;
using GlimmerWorks.Core.Mods.Resources;
using GlimmerWorks.Core.World.Terrain;
using GlimmerWorks.Core.World.Tile;
using GlimmerWorks.Core.World.Runtime;
using GlimmerWorks.Core.Mods.Resources.Tile;

namespace GlimmerWorks.Core.World.Damage;

/// <summary>
/// <para>
/// Pure tile-damage resolution: accumulates mining progress, breaks tiles, and reports
/// what happened. Presentation such as sounds, loot, and dropped items belongs to the
/// game layer.
/// </para>
/// <para>
/// 纯瓦片伤害结算：累计挖掘进度、破坏瓦片并报告结果。音效、战利品与掉落物等表现
/// 由游戏层负责。
/// </para>
/// </summary>
public static class TileDamageResolver
{
    public static TileDamageOutcome ApplyDamage(WorldContext world, TileVector tile,
        TileLayerTypes layer, float damage)
    {
        if (damage <= 0.0F)
        {
            return default;
        }

        var status = world.GetTileStatus(tile, layer);
        if (status == null)
        {
            return default;
        }

        var tileResource = status.TileResource;
        if (tileResource == null)
        {
            return default;
        }

        if (!tileResource.CanBreak)
        {
            return default;
        }

        var origin = status.IsLargeTilePart ? status.LargeTileOrigin : tile;
        var hardness = MathF.Max(1.0F, status.TileResource?.Hardness ?? 100.0F);
        var progress = world.AddMiningProgress(origin, layer, damage);
        if (progress < hardness)
        {
            return new TileDamageOutcome(TileDamageResult.Damaged, status.TileResource, origin);
        }

        var minedTile = status.TileResource;
        var canonicalWidth = System.Math.Max(1, minedTile?.Width ?? 1);
        var canonicalHeight = System.Math.Max(1, minedTile?.Height ?? 1);
        var (width, height) = TileRotationExtensions.RotatedSize(
            canonicalWidth, canonicalHeight, status.Rotation);
        var airReference = world.Dimension.GetTileRef(TerrainType.Air, layer);
        var clearedAll = true;
        for (var offsetY = 0; offsetY < height; offsetY++)
        {
            for (var offsetX = 0; offsetX < width; offsetX++)
            {
                var cell = new TileVector(origin.X + offsetX, origin.Y + offsetY);
                if (!world.SetTile(cell, layer, airReference))
                {
                    clearedAll = false;
                }
            }
        }

        if (!clearedAll)
        {
            return new TileDamageOutcome(TileDamageResult.Damaged, minedTile, origin);
        }

        world.ClearMiningProgress(origin, layer);
        var dropPosition = new Vector2(
            (origin.X + width * 0.5F) * EngineConstant.TilePixelSize,
            (origin.Y + height * 0.5F) * EngineConstant.TilePixelSize);
        return new TileDamageOutcome(TileDamageResult.Destroyed, minedTile, origin, width, height,
            dropPosition);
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

/// <summary>
/// <para>Detailed result of a tile damage operation, including break information for presentation.</para>
/// <para>瓦片伤害操作的详细结果，包含供表现层使用的破坏信息。</para>
/// </summary>
public readonly record struct TileDamageOutcome(
    TileDamageResult Result,
    TileResource? TileResource,
    TileVector Origin,
    int Width = 0,
    int Height = 0,
    Vector2 DropPosition = default);
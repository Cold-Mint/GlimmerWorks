using GlimmerWorks.Core.Math;
using GlimmerWorks.Core.Mods.Resources;
using GlimmerWorks.Core.World.Circuits;
using GlimmerWorks.Core.World.Runtime;
using GlimmerWorks.Core.Mods.Resources.Tile;

namespace GlimmerWorks.Core.World.Tile;

/// <summary>
/// <para>
/// Resolves a rule tile's appearance variant from its four neighbour connections.
/// The selected variant replaces the tile resource's default material layers.
/// </para>
/// <para>
/// 根据四邻域连接解析规则瓦片的外观变体。选中的变体会替换瓦片资源的默认材质图层。
/// </para>
/// </summary>
public static class TileRuleResolver
{
    private readonly record struct Neighbor(
        CircuitSide Side,
        TileConnectionMask Bit,
        int Dx,
        int Dy);

    private static readonly Neighbor[] Neighbors =
    [
        new(CircuitSide.Left, TileConnectionMask.Left, -1, 0),
        new(CircuitSide.Right, TileConnectionMask.Right, 1, 0),
        new(CircuitSide.Top, TileConnectionMask.Top, 0, 1),
        new(CircuitSide.Bottom, TileConnectionMask.Bottom, 0, -1)
    ];

    /// <summary>
    /// <para>Resolve the material layers for one tile cell.</para>
    /// <para>解析一个瓦片格子应使用的材质图层。</para>
    /// </summary>
    /// <param name="tile">The tile resource.</param>
    /// <param name="world">The world used to read neighbours.</param>
    /// <param name="tilePosition">The world tile position.</param>
    /// <param name="layer">The tile layer.</param>
    /// <param name="rotation">The tile's current rotation.</param>
    /// <param name="variantIndex">-1 for the default appearance, otherwise the selected variant index.</param>
    public static IReadOnlyList<MaterialLayer> Resolve(TileResource tile, WorldContext world,
        TileVector tilePosition, TileLayerTypes layer, TileRotation rotation,
        out int variantIndex)
    {
        variantIndex = -1;
        if (tile.StateVariants.Count == 0)
        {
            return tile.MaterialLayerList;
        }

        var worldMask = GetWorldMask(tile, world, tilePosition, layer, rotation);
        var canonicalMask = ToCanonicalMask(worldMask, rotation);
        var signalOn = world.CircuitRuntime.TryGetSignalState(tilePosition, layer, out var on) && on;
        for (var index = 0; index < tile.StateVariants.Count; index++)
        {
            var variant = tile.StateVariants[index];
            if (!Matches(variant, canonicalMask, signalOn))
            {
                continue;
            }

            variantIndex = index;
            return variant.MaterialLayerList;
        }

        return tile.MaterialLayerList;
    }

    private static bool Matches(TileStateVariant variant, TileConnectionMask mask, bool signalOn)
    {
        if (variant.SignalState == TileSignalState.On && !signalOn)
        {
            return false;
        }

        if (variant.SignalState == TileSignalState.Off && signalOn)
        {
            return false;
        }

        var bits = (TileConnectionMask)variant.Mask & TileConnectionMask.All;
        var excluded = (TileConnectionMask)variant.ExcludeMask & TileConnectionMask.All;
        if (variant.Exact)
        {
            return (mask & TileConnectionMask.All) == bits;
        }

        return (mask & bits) == bits && (mask & excluded) == TileConnectionMask.None;
    }

    private static TileConnectionMask GetWorldMask(TileResource tile, WorldContext world,
        TileVector tilePosition, TileLayerTypes layer, TileRotation rotation)
    {
        if (string.IsNullOrWhiteSpace(tile.ConnectionGroup))
        {
            return TileConnectionMask.None;
        }

        var mask = TileConnectionMask.None;
        var ownMask = (TileConnectionMask)tile.ConnectionMask & TileConnectionMask.All;
        foreach (var neighbor in Neighbors)
        {
            var ownSide = WorldSideToCanonical(neighbor.Side, rotation);
            if ((ownMask & Bit(ownSide)) == TileConnectionMask.None)
            {
                continue;
            }

            var neighborPosition = new TileVector(
                tilePosition.X + neighbor.Dx,
                tilePosition.Y + neighbor.Dy);
            var status = world.GetTileStatus(neighborPosition, layer);
            if (status?.TileResource is not { } neighborTile ||
                !string.Equals(neighborTile.ConnectionGroup, tile.ConnectionGroup,
                    StringComparison.Ordinal))
            {
                continue;
            }

            var neighborSide = WorldSideToCanonical(OppositeSide(neighbor.Side), status.Rotation);
            var neighborMask = (TileConnectionMask)neighborTile.ConnectionMask &
                               TileConnectionMask.All;
            if ((neighborMask & Bit(neighborSide)) == TileConnectionMask.None)
            {
                continue;
            }

            mask |= neighbor.Bit;
        }

        return mask;
    }

    private static CircuitSide WorldSideToCanonical(CircuitSide worldSide, TileRotation rotation)
    {
        var side = worldSide;
        for (var step = 0; step < (int)rotation - 1; step++)
        {
            side = side switch
            {
                CircuitSide.Left => CircuitSide.Bottom,
                CircuitSide.Bottom => CircuitSide.Right,
                CircuitSide.Right => CircuitSide.Top,
                CircuitSide.Top => CircuitSide.Left,
                _ => side
            };
        }

        return side;
    }

    private static CircuitSide OppositeSide(CircuitSide side)
    {
        return side switch
        {
            CircuitSide.Left => CircuitSide.Right,
            CircuitSide.Right => CircuitSide.Left,
            CircuitSide.Top => CircuitSide.Bottom,
            _ => CircuitSide.Top
        };
    }

    private static TileConnectionMask Bit(CircuitSide side)
    {
        return side switch
        {
            CircuitSide.Left => TileConnectionMask.Left,
            CircuitSide.Right => TileConnectionMask.Right,
            CircuitSide.Top => TileConnectionMask.Top,
            _ => TileConnectionMask.Bottom
        };
    }

    /// <summary>
    /// <para>
    /// Rendering rotates the selected sprite clockwise, so the world-space neighbour
    /// mask must be rotated counter-clockwise back into the tile's canonical space.
    /// </para>
    /// <para>
    /// 渲染会顺时针旋转选中的精灵，因此世界空间邻居掩码需要逆时针旋转回瓦片规范空间。
    /// </para>
    /// </summary>
    private static TileConnectionMask ToCanonicalMask(TileConnectionMask worldMask,
        TileRotation rotation)
    {
        if (rotation == TileRotation.Deg0)
        {
            return worldMask;
        }

        var result = TileConnectionMask.None;
        foreach (var neighbor in Neighbors)
        {
            if ((worldMask & neighbor.Bit) == TileConnectionMask.None)
            {
                continue;
            }

            var side = neighbor.Side;
            for (var step = 0; step < (int)rotation - 1; step++)
            {
                side = side switch
                {
                    CircuitSide.Left => CircuitSide.Bottom,
                    CircuitSide.Bottom => CircuitSide.Right,
                    CircuitSide.Right => CircuitSide.Top,
                    CircuitSide.Top => CircuitSide.Left,
                    _ => side
                };
            }

            result |= side switch
            {
                CircuitSide.Left => TileConnectionMask.Left,
                CircuitSide.Right => TileConnectionMask.Right,
                CircuitSide.Top => TileConnectionMask.Top,
                _ => TileConnectionMask.Bottom
            };
        }

        return result;
    }
}

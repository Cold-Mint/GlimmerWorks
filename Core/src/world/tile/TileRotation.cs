namespace GlimmerWorks.Core.World.Tile;

/// <summary>
/// <para>A quarter-turn rotation stored with every placed tile.</para>
/// <para>每个已放置瓦片保存的四分之一圈旋转。</para>
/// </summary>
/// <remarks>
/// <para>
/// The values follow the data format used by tile resources: 1 = 0°, 2 = 90°,
/// 3 = 180°, 4 = 270°. Use <see cref="TileRotationMasks"/> when a tile should allow
/// only a subset of these orientations.
/// </para>
/// <para>
/// 数值沿用瓦片资源的数据格式：1 = 0°，2 = 90°，3 = 180°，4 = 270°。
/// 需要只允许部分方向时，使用 <see cref="TileRotationMasks"/>。
/// </para>
/// </remarks>
public enum TileRotation : byte
{
    Deg0 = 1,
    Deg90 = 2,
    Deg180 = 3,
    Deg270 = 4
}

/// <summary>
/// <para>A bit mask of allowed <see cref="TileRotation"/> values.</para>
/// <para>允许的 <see cref="TileRotation"/> 方向位掩码。</para>
/// </summary>
[Flags]
public enum TileRotationMasks
{
    None = 0,
    Deg0 = 1 << 0,
    Deg90 = 1 << 1,
    Deg180 = 1 << 2,
    Deg270 = 1 << 3,

    All = Deg0 | Deg90 | Deg180 | Deg270
}

/// <summary>
/// <para>Rotation helpers shared by tiles, rendering and circuits.</para>
/// <para>瓦片、渲染与电路共用的旋转辅助方法。</para>
/// </summary>
public static class TileRotationExtensions
{
    private static readonly TileRotation[] ClockwiseOrder =
    [
        TileRotation.Deg0,
        TileRotation.Deg90,
        TileRotation.Deg180,
        TileRotation.Deg270
    ];

    /// <summary>
    /// <para>Convert one rotation value to its mask bit.</para>
    /// <para>把单个旋转值转换为掩码位。</para>
    /// </summary>
    public static TileRotationMasks ToMask(this TileRotation rotation)
    {
        return (TileRotationMasks)(1 << ((int)rotation - 1));
    }

    /// <summary>
    /// <para>Whether a rotation is present in a mask.</para>
    /// <para>旋转方向是否包含在掩码中。</para>
    /// </summary>
    public static bool IsAllowed(this TileRotation rotation, TileRotationMasks mask)
    {
        return (mask & rotation.ToMask()) != 0;
    }

    /// <summary>
    /// <para>Get the next clockwise quarter turn.</para>
    /// <para>获取顺时针的下一个四分之一圈。</para>
    /// </summary>
    public static TileRotation NextClockwise(this TileRotation rotation)
    {
        return rotation switch
        {
            TileRotation.Deg0 => TileRotation.Deg90,
            TileRotation.Deg90 => TileRotation.Deg180,
            TileRotation.Deg180 => TileRotation.Deg270,
            _ => TileRotation.Deg0
        };
    }

    /// <summary>
    /// <para>Get the next clockwise rotation that is present in the mask.</para>
    /// <para>获取掩码中顺时针的下一个允许方向。</para>
    /// </summary>
    /// <remarks>
    /// <para>When no orientation is allowed, the current value is returned unchanged.</para>
    /// <para>没有任何方向被允许时，原样返回当前值。</para>
    /// </remarks>
    public static TileRotation NextAllowed(this TileRotation rotation, TileRotationMasks mask)
    {
        var candidate = rotation;
        for (var i = 0; i < ClockwiseOrder.Length; i++)
        {
            candidate = candidate.NextClockwise();
            if (candidate.IsAllowed(mask))
            {
                return candidate;
            }
        }

        return rotation;
    }

    /// <summary>
    /// <para>Get the first allowed orientation in clockwise order.</para>
    /// <para>按顺时针顺序获取第一个允许方向。</para>
    /// </summary>
    public static TileRotation FirstAllowed(TileRotationMasks mask)
    {
        foreach (var rotation in ClockwiseOrder)
        {
            if (rotation.IsAllowed(mask))
            {
                return rotation;
            }
        }

        return TileRotation.Deg0;
    }

    /// <summary>
    /// <para>Normalize a requested rotation to the tile's allowed mask.</para>
    /// <para>把请求的旋转方向规范到瓦片允许的掩码内。</para>
    /// </summary>
    public static TileRotation Normalize(this TileRotation rotation, TileRotationMasks mask)
    {
        return rotation.IsAllowed(mask) ? rotation : FirstAllowed(mask);
    }

    /// <summary>
    /// <para>Get the footprint size after rotation. 90° and 270° swap width and height.</para>
    /// <para>获取旋转后的占位尺寸。90° 与 270° 会交换宽高。</para>
    /// </summary>
    public static (int Width, int Height) RotatedSize(int width, int height, TileRotation rotation)
    {
        return rotation is TileRotation.Deg90 or TileRotation.Deg270
            ? (System.Math.Max(1, height), System.Math.Max(1, width))
            : (System.Math.Max(1, width), System.Math.Max(1, height));
    }

    /// <summary>
    /// <para>
    /// Rotate a canonical cell inside a footprint. The origin is the bottom-left
    /// corner of the rotated footprint.
    /// </para>
    /// <para>
    /// 旋转占位内的规范格子坐标。原点为旋转后占位的左下角。
    /// </para>
    /// </summary>
    public static (int X, int Y) RotateCell(int x, int y, int width, int height,
        TileRotation rotation)
    {
        width = System.Math.Max(1, width);
        height = System.Math.Max(1, height);

        return rotation switch
        {
            TileRotation.Deg90 => (y, width - 1 - x),
            TileRotation.Deg180 => (width - 1 - x, height - 1 - y),
            TileRotation.Deg270 => (height - 1 - y, x),
            _ => (x, y)
        };
    }

    /// <summary>
    /// <para>
    /// Rotate per-side collision flags clockwise together with the tile. For example,
    /// a top-only platform rotated 90 degrees becomes right-only.
    /// </para>
    /// <para>
    /// 随瓦片顺时针旋转逐面碰撞标记。例如只允许站立的平台旋转 90 度后变为只在右侧阻挡。
    /// </para>
    /// </summary>
    public static TileCollisionMask Rotate(this TileCollisionMask mask, TileRotation rotation)
    {
        if (mask == TileCollisionMask.None || rotation == TileRotation.Deg0)
        {
            return mask;
        }

        var result = TileCollisionMask.None;
        if ((mask & TileCollisionMask.Top) != 0)
        {
            result |= RotateSide(TileCollisionMask.Top, rotation);
        }

        if ((mask & TileCollisionMask.Right) != 0)
        {
            result |= RotateSide(TileCollisionMask.Right, rotation);
        }

        if ((mask & TileCollisionMask.Bottom) != 0)
        {
            result |= RotateSide(TileCollisionMask.Bottom, rotation);
        }

        if ((mask & TileCollisionMask.Left) != 0)
        {
            result |= RotateSide(TileCollisionMask.Left, rotation);
        }

        return result;
    }

    private static TileCollisionMask RotateSide(TileCollisionMask side, TileRotation rotation)
    {
        return rotation switch
        {
            TileRotation.Deg90 => side switch
            {
                TileCollisionMask.Top => TileCollisionMask.Right,
                TileCollisionMask.Right => TileCollisionMask.Bottom,
                TileCollisionMask.Bottom => TileCollisionMask.Left,
                TileCollisionMask.Left => TileCollisionMask.Top,
                _ => TileCollisionMask.None
            },
            TileRotation.Deg180 => side switch
            {
                TileCollisionMask.Top => TileCollisionMask.Bottom,
                TileCollisionMask.Right => TileCollisionMask.Left,
                TileCollisionMask.Bottom => TileCollisionMask.Top,
                TileCollisionMask.Left => TileCollisionMask.Right,
                _ => TileCollisionMask.None
            },
            TileRotation.Deg270 => side switch
            {
                TileCollisionMask.Top => TileCollisionMask.Left,
                TileCollisionMask.Right => TileCollisionMask.Top,
                TileCollisionMask.Bottom => TileCollisionMask.Right,
                TileCollisionMask.Left => TileCollisionMask.Bottom,
                _ => TileCollisionMask.None
            },
            _ => side
        };
    }
}

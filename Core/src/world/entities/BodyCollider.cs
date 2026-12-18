using System.Numerics;
using GlimmerWorks.Core.Math;
using GlimmerWorks.Core.World.Tile;

namespace GlimmerWorks.Core.World.Entities;

/// <summary>
/// <para>An axis-aligned body collider in world pixels.</para>
/// <para>世界像素坐标系中的轴对齐碰撞体。</para>
/// </summary>
public readonly record struct BodyCollider(Vector2 Center, Size Size)
{
    /// <summary>
    /// <para>Whether this collider has a positive area.</para>
    /// <para>碰撞体是否具有正面积。</para>
    /// </summary>
    public bool HasArea => Size.X > 0 && Size.Y > 0;

    /// <summary>
    /// <para>Get the collider bounds.</para>
    /// <para>获取碰撞体边界。</para>
    /// </summary>
    public TileCollisionBox GetBounds()
    {
        var halfWidth = Size.X * 0.5F;
        var halfHeight = Size.Y * 0.5F;
        return new TileCollisionBox(
            Center.X - halfWidth,
            Center.Y - halfHeight,
            Center.X + halfWidth,
            Center.Y + halfHeight,
            TileCollisionMask.All);
    }

    /// <summary>
    /// <para>Whether this collider overlaps a whole tile cell.</para>
    /// <para>该碰撞体是否与一个完整瓦片格重叠。</para>
    /// </summary>
    public bool Overlaps(TileVector tile)
    {
        if (!HasArea)
        {
            return false;
        }

        var left = tile.X * (float)EngineConstant.TilePixelSize;
        var right = left + EngineConstant.TilePixelSize;
        var bottom = tile.Y * (float)EngineConstant.TilePixelSize;
        var top = bottom + EngineConstant.TilePixelSize;
        return GetBounds().Overlaps(left, bottom, right, top);
    }
}

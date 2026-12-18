namespace GlimmerWorks.Core.World.Tile;

/// <summary>
/// <para>A collision box in world pixels, together with the sides that block movement.</para>
/// <para>世界像素坐标系中的碰撞盒，以及阻挡移动的边。</para>
/// </summary>
public readonly record struct TileCollisionBox(float Left, float Bottom, float Right, float Top,
    TileCollisionMask Mask)
{
    public float Width => Right - Left;

    public float Height => Top - Bottom;

    public bool HasArea => Right > Left && Top > Bottom;

    public bool Overlaps(float left, float bottom, float right, float top)
    {
        return left < Right && right > Left && bottom < Top && top > Bottom;
    }
}

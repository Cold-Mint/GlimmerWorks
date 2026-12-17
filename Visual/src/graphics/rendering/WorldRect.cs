namespace GlimmerWorks.Visual.Graphics.Rendering;

/// <summary>
/// <para>A rectangle in world pixels. The Y axis points up.</para>
/// <para>世界像素坐标中的矩形，Y 轴向上。</para>
/// </summary>
public readonly record struct WorldRect(float Left, float Bottom, float Width, float Height)
{
    public float Right => Left + Width;

    public float Top => Bottom + Height;

    public float CenterX => Left + Width * 0.5F;

    public float CenterY => Bottom + Height * 0.5F;

    public bool Intersects(WorldRect other)
    {
        return Left < other.Right &&
               Right > other.Left &&
               Bottom < other.Top &&
               Top > other.Bottom;
    }
}

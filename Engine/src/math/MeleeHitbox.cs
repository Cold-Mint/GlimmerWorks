using System.Numerics;

namespace GlimmerWorks.Engine.Math;

/// <summary>
/// <para>A world-space melee hitbox with a center, two orthonormal axes and half extents.</para>
/// <para>带中心、两条正交轴和半宽半高的世界空间近战命中矩形。</para>
/// </summary>
public readonly record struct MeleeHitbox(
    Vector2 Center,
    Vector2 AxisX,
    Vector2 AxisY,
    float HalfWidth,
    float HalfHeight)
{
    /// <summary>
    /// <para>
    /// Compute the world-space hitbox for a melee attack aimed from the user toward the
    /// target position.
    /// </para>
    /// <para>
    /// 根据从使用者指向目标位置的瞄准方向计算近战攻击的世界空间命中矩形。
    /// </para>
    /// </summary>
    public static MeleeHitbox Compute(Vector2 userCenter, Vector2 targetCenter,
        Vector2 hitboxSize, Vector2 hitboxOffset, bool rotateToCursor)
    {
        var toTarget = targetCenter - userCenter;
        float cosine;
        float sine;
        Vector2 offset;
        if (rotateToCursor && toTarget.LengthSquared() > 0.0001F)
        {
            var angle = MathF.Atan2(toTarget.Y, toTarget.X);
            cosine = MathF.Cos(angle);
            sine = MathF.Sin(angle);
            offset = new Vector2(
                hitboxOffset.X * cosine - hitboxOffset.Y * sine,
                hitboxOffset.X * sine + hitboxOffset.Y * cosine);
        }
        else
        {
            cosine = 1.0F;
            sine = 0.0F;
            var facing = targetCenter.X < userCenter.X ? -1.0F : 1.0F;
            offset = new Vector2(hitboxOffset.X * facing, hitboxOffset.Y);
        }

        return new MeleeHitbox(
            userCenter + offset,
            new Vector2(cosine, sine),
            new Vector2(-sine, cosine),
            hitboxSize.X * 0.5F,
            hitboxSize.Y * 0.5F);
    }

    /// <summary>
    /// <para>
    /// Whether this rotated rectangle overlaps an axis-aligned body rectangle using the
    /// separating axis theorem on the hitbox axes and world axes.
    /// </para>
    /// <para>
    /// 使用命中矩形轴与世界轴的分离轴定理判断该旋转矩形是否与轴对齐的碰撞体矩形重叠。
    /// </para>
    /// </summary>
    public bool OverlapsBody(Vector2 bodyCenter, float bodyHalfWidth, float bodyHalfHeight)
    {
        var delta = bodyCenter - Center;

        // SAT: hitbox axes and world axes must all overlap.
        // SAT：命中矩形的两条轴与世界 X/Y 轴都必须重叠。
        var distanceX = MathF.Abs(Vector2.Dot(delta, AxisX));
        var distanceY = MathF.Abs(Vector2.Dot(delta, AxisY));
        var bodyExtentX = MathF.Abs(AxisX.X) * bodyHalfWidth +
                          MathF.Abs(AxisX.Y) * bodyHalfHeight;
        var bodyExtentY = MathF.Abs(AxisY.X) * bodyHalfWidth +
                          MathF.Abs(AxisY.Y) * bodyHalfHeight;
        if (distanceX > HalfWidth + bodyExtentX ||
            distanceY > HalfHeight + bodyExtentY)
        {
            return false;
        }

        var hitboxExtentX = MathF.Abs(AxisX.X) * HalfWidth +
                            MathF.Abs(AxisY.X) * HalfHeight;
        var hitboxExtentY = MathF.Abs(AxisX.Y) * HalfWidth +
                            MathF.Abs(AxisY.Y) * HalfHeight;
        return MathF.Abs(delta.X) <= hitboxExtentX + bodyHalfWidth &&
               MathF.Abs(delta.Y) <= hitboxExtentY + bodyHalfHeight;
    }

    /// <summary>
    /// <para>Get the four corners in world space, clockwise starting from the top-left of local space.</para>
    /// <para>获取世界空间的四个角点，从局部空间的左上角开始顺时针排列。</para>
    /// </summary>
    public Vector2[] GetCorners()
    {
        var x = AxisX * HalfWidth;
        var y = AxisY * HalfHeight;
        return
        [
            Center + x + y,
            Center + x - y,
            Center - x - y,
            Center - x + y
        ];
    }
}

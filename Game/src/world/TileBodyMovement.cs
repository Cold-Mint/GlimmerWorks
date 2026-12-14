using System.Numerics;
using GlimmerWorks.Engine;
using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.World;

namespace GlimmerWorks.Game.World;

/// <summary>
/// <para>
/// Shared axis-aligned tile collision movement for player and creature bodies. The caller
/// owns velocity and grounded state; this helper resolves overlaps against ground tiles.
/// </para>
/// <para>
/// 玩家与生物共用的瓦片轴对齐碰撞移动。调用方负责速度与着地状态，本辅助类负责与地面
/// 瓦片解算碰撞。
/// </para>
/// </summary>
public static class TileBodyMovement
{
    private const float CollisionEpsilon = 0.001F;
    private const int CollisionSearchMarginTiles = 2;

    /// <summary>
    /// <para>Move one body for the given time and resolve tile collisions.</para>
    /// <para>按给定时间移动一个碰撞体，并解算瓦片碰撞。</para>
    /// </summary>
    public static void Move(WorldContext world, ref Vector2 position, ref Vector2 velocity,
        Size bodySize, float deltaSeconds, ref bool grounded)
    {
        var halfWidth = bodySize.X * 0.5F;
        var halfHeight = bodySize.Y * 0.5F;
        var travelDistance = MathF.Max(MathF.Abs(velocity.X), MathF.Abs(velocity.Y)) * deltaSeconds;
        var stepCount = Math.Clamp(
            (int)MathF.Ceiling(travelDistance / (EngineConstant.TilePixelSize * 0.5F)), 1, 8);
        var stepSeconds = deltaSeconds / stepCount;
        for (var step = 0; step < stepCount; step++)
        {
            MoveHorizontal(world, ref position, ref velocity, halfWidth, stepSeconds, bodySize);
            MoveVertical(world, ref position, ref velocity, halfHeight, stepSeconds, bodySize,
                ref grounded);
        }

        ClampToWorld(world, ref position, ref velocity, halfWidth, halfHeight, ref grounded);
    }

    private static void MoveHorizontal(WorldContext world, ref Vector2 position, ref Vector2 velocity,
        float halfWidth, float deltaSeconds, Size bodySize)
    {
        if (MathF.Abs(velocity.X) <= 0.0001F)
        {
            return;
        }

        var nextX = position.X + velocity.X * deltaSeconds;
        if (!TryGetHorizontalLimit(world, position, nextX, bodySize, velocity.X, out var limit))
        {
            position.X = nextX;
            return;
        }

        position.X = velocity.X > 0.0F
            ? limit - halfWidth - CollisionEpsilon
            : limit + halfWidth + CollisionEpsilon;
        velocity.X = 0.0F;
    }

    private static void MoveVertical(WorldContext world, ref Vector2 position, ref Vector2 velocity,
        float halfHeight, float deltaSeconds, Size bodySize, ref bool grounded)
    {
        var nextY = position.Y + velocity.Y * deltaSeconds;
        if (!TryGetVerticalLimit(world, position, nextY, bodySize, velocity.Y, out var limit))
        {
            position.Y = nextY;
            if (velocity.Y < 0.0F)
            {
                grounded = false;
            }

            return;
        }

        if (velocity.Y > 0.0F)
        {
            position.Y = limit - halfHeight - CollisionEpsilon;
            grounded = false;
        }
        else
        {
            position.Y = limit + halfHeight + CollisionEpsilon;
            grounded = true;
        }

        velocity.Y = 0.0F;
    }

    private static bool TryGetHorizontalLimit(WorldContext world, Vector2 position, float nextX,
        Size bodySize, float direction, out float limit)
    {
        limit = 0.0F;
        var halfWidth = bodySize.X * 0.5F;
        var halfHeight = bodySize.Y * 0.5F;
        var oldLeft = position.X - halfWidth;
        var oldRight = position.X + halfWidth;
        var newLeft = nextX - halfWidth;
        var newRight = nextX + halfWidth;
        var bottom = position.Y - halfHeight;
        var top = position.Y + halfHeight;

        var minTileX = FloorToInt(MathF.Min(oldLeft, newLeft) / EngineConstant.TilePixelSize) -
                       CollisionSearchMarginTiles;
        var maxTileX = FloorToInt(MathF.Max(oldRight, newRight) / EngineConstant.TilePixelSize) +
                       CollisionSearchMarginTiles;
        var minTileY = FloorToInt(bottom / EngineConstant.TilePixelSize) - CollisionSearchMarginTiles;
        var maxTileY = FloorToInt(top / EngineConstant.TilePixelSize) + CollisionSearchMarginTiles;

        var found = false;
        var best = direction > 0.0F ? float.PositiveInfinity : float.NegativeInfinity;

        for (var tileY = minTileY; tileY <= maxTileY; tileY++)
        {
            for (var tileX = minTileX; tileX <= maxTileX; tileX++)
            {
                var box = world.GetTileCollisionBox(new TileVector(tileX, tileY));
                if (box is not { } collisionBox || !collisionBox.HasArea ||
                    collisionBox.Bottom >= top - CollisionEpsilon ||
                    collisionBox.Top <= bottom + CollisionEpsilon)
                {
                    continue;
                }

                if (direction > 0.0F)
                {
                    if ((collisionBox.Mask & TileCollisionMask.Left) == 0 ||
                        collisionBox.Left < oldRight - CollisionEpsilon ||
                        collisionBox.Left > newRight + CollisionEpsilon)
                    {
                        continue;
                    }

                    if (collisionBox.Left < best)
                    {
                        best = collisionBox.Left;
                        found = true;
                    }
                }
                else
                {
                    if ((collisionBox.Mask & TileCollisionMask.Right) == 0 ||
                        collisionBox.Right > oldLeft + CollisionEpsilon ||
                        collisionBox.Right < newLeft - CollisionEpsilon)
                    {
                        continue;
                    }

                    if (collisionBox.Right > best)
                    {
                        best = collisionBox.Right;
                        found = true;
                    }
                }
            }
        }

        if (found)
        {
            limit = best;
        }

        return found;
    }

    private static bool TryGetVerticalLimit(WorldContext world, Vector2 position, float nextY,
        Size bodySize, float direction, out float limit)
    {
        limit = 0.0F;
        var halfWidth = bodySize.X * 0.5F;
        var halfHeight = bodySize.Y * 0.5F;
        var left = position.X - halfWidth;
        var right = position.X + halfWidth;
        var oldBottom = position.Y - halfHeight;
        var oldTop = position.Y + halfHeight;
        var newBottom = nextY - halfHeight;
        var newTop = nextY + halfHeight;

        var minTileX = FloorToInt(left / EngineConstant.TilePixelSize) - CollisionSearchMarginTiles;
        var maxTileX = FloorToInt(right / EngineConstant.TilePixelSize) + CollisionSearchMarginTiles;
        var minTileY = FloorToInt(MathF.Min(oldBottom, newBottom) / EngineConstant.TilePixelSize) -
                       CollisionSearchMarginTiles;
        var maxTileY = FloorToInt(MathF.Max(oldTop, newTop) / EngineConstant.TilePixelSize) +
                       CollisionSearchMarginTiles;

        var found = false;
        var best = direction > 0.0F ? float.PositiveInfinity : float.NegativeInfinity;

        for (var tileY = minTileY; tileY <= maxTileY; tileY++)
        {
            for (var tileX = minTileX; tileX <= maxTileX; tileX++)
            {
                var box = world.GetTileCollisionBox(new TileVector(tileX, tileY));
                if (box is not { } collisionBox || !collisionBox.HasArea ||
                    collisionBox.Left >= right - CollisionEpsilon ||
                    collisionBox.Right <= left + CollisionEpsilon)
                {
                    continue;
                }

                if (direction > 0.0F)
                {
                    if ((collisionBox.Mask & TileCollisionMask.Bottom) == 0 ||
                        collisionBox.Bottom < oldTop - CollisionEpsilon ||
                        collisionBox.Bottom > newTop + CollisionEpsilon)
                    {
                        continue;
                    }

                    if (collisionBox.Bottom < best)
                    {
                        best = collisionBox.Bottom;
                        found = true;
                    }
                }
                else
                {
                    if ((collisionBox.Mask & TileCollisionMask.Top) == 0 ||
                        collisionBox.Top > oldBottom + CollisionEpsilon ||
                        collisionBox.Top < newBottom - CollisionEpsilon)
                    {
                        continue;
                    }

                    if (collisionBox.Top > best)
                    {
                        best = collisionBox.Top;
                        found = true;
                    }
                }
            }
        }

        if (found)
        {
            limit = best;
        }

        return found;
    }

    private static void ClampToWorld(WorldContext world, ref Vector2 position, ref Vector2 velocity,
        float halfWidth, float halfHeight, ref bool grounded)
    {
        var minX = world.WorldLeftPixels + halfWidth;
        var maxX = world.WorldRightPixels - halfWidth;
        if (maxX < minX)
        {
            position.X = (world.WorldLeftPixels + world.WorldRightPixels) * 0.5F;
            velocity.X = 0.0F;
        }
        else
        {
            var clampedX = Math.Clamp(position.X, minX, maxX);
            if (clampedX != position.X)
            {
                position.X = clampedX;
                velocity.X = 0.0F;
            }
        }

        var minY = halfHeight;
        var maxY = world.WorldHeightPixels - halfHeight;
        if (maxY < minY)
        {
            position.Y = world.WorldHeightPixels * 0.5F;
            velocity.Y = 0.0F;
        }
        else
        {
            var clampedY = Math.Clamp(position.Y, minY, maxY);
            if (clampedY != position.Y)
            {
                position.Y = clampedY;
                if (velocity.Y < 0.0F)
                {
                    grounded = true;
                }

                velocity.Y = 0.0F;
            }
        }
    }

    private static int FloorToInt(float value)
    {
        return (int)MathF.Floor(value);
    }
}

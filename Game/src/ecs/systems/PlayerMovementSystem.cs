using System.Numerics;
using GlimmerWorks.Engine;
using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.World;
using GlimmerWorks.Engine.World.Ecs;
using GlimmerWorks.Game.Ecs.Components;
using JetBrains.Annotations;

namespace GlimmerWorks.Game.Ecs.systems;

/// <summary>
/// <para>PlayerMovementSystem</para>
/// <para>处理玩家的重力、跳跃和与地面瓦片的 AABB 碰撞。</para>
/// </summary>
[UsedImplicitly]
public class PlayerMovementSystem : GameSystem
{
    private const float CollisionEpsilon = 0.001F;
    private const int CollisionSearchMarginTiles = 2;

    public override int Order => -200;

    public override IReadOnlyList<Type> DependentComponents { get; } =
        [typeof(PlayerComponent), typeof(CreatureComponent), typeof(ColliderComponent),
            typeof(Transform2D), typeof(VelocityComponent), typeof(PlayerInputComponent)];

    public override void OnTick(long deltaMs, long globalTick)
    {
        var deltaSeconds = MathF.Min(deltaMs / 1000.0F, 0.1F);
        var playerEntity = GameWorld.PlayerEntity.GetValueOrDefault();
        if (deltaSeconds <= 0.0F || !GameWorld.PlayerEntity.HasValue || !Entities.IsAlive(playerEntity) ||
            !Entities.TryGetComponent<Transform2D>(playerEntity, out var transform) ||
            !Entities.TryGetComponent<VelocityComponent>(playerEntity, out var velocityComponent) ||
            !Entities.TryGetComponent<CreatureComponent>(playerEntity, out var creature) ||
            !Entities.TryGetComponent<ColliderComponent>(playerEntity, out var collider) ||
            !Entities.TryGetComponent<PlayerInputComponent>(playerEntity, out var input))
        {
            return;
        }

        {
            var velocity = velocityComponent.Value;
            var grounded = creature.Grounded;
            var bodySize = collider.Size;
            var halfWidth = bodySize.X * 0.5F;
            var halfHeight = bodySize.Y * 0.5F;

            velocity.X = input.MoveAxis * creature.MoveSpeed;
            if (input.JumpRequested && grounded)
            {
                velocity.Y = creature.JumpSpeed;
                grounded = false;
            }

            velocity.Y -= creature.Gravity * deltaSeconds;
            velocity.Y = MathF.Max(velocity.Y, -creature.MaxFallSpeed);

            var position = transform.Position;
            var travelDistance = MathF.Max(MathF.Abs(velocity.X), MathF.Abs(velocity.Y)) * deltaSeconds;
            var stepCount = Math.Clamp(
                (int)MathF.Ceiling(travelDistance / (EngineConstant.TilePixelSize * 0.5F)), 1, 8);
            var stepSeconds = deltaSeconds / stepCount;
            for (var step = 0; step < stepCount; step++)
            {
                MoveHorizontal(ref position, ref velocity, halfWidth, stepSeconds, bodySize);
                MoveVertical(ref position, ref velocity, halfHeight, stepSeconds, bodySize, ref grounded);
            }

            ClampToWorld(ref position, ref velocity, halfWidth, halfHeight, ref grounded);
            transform.Position = position;

            velocityComponent.Value = velocity;
            creature.Grounded = grounded;
            Entities.SetComponent(playerEntity, transform);
            Entities.SetComponent(playerEntity, velocityComponent);
            Entities.SetComponent(playerEntity, creature);
        }
    }

    private void MoveHorizontal(ref Vector2 position, ref Vector2 velocity, float halfWidth,
        float deltaSeconds, Size bodySize)
    {
        if (MathF.Abs(velocity.X) <= 0.0001F)
        {
            return;
        }

        var nextX = position.X + velocity.X * deltaSeconds;
        if (!TryGetHorizontalLimit(position, nextX, bodySize, velocity.X, out var limit))
        {
            position.X = nextX;
            return;
        }

        position.X = velocity.X > 0.0F
            ? limit - halfWidth - CollisionEpsilon
            : limit + halfWidth + CollisionEpsilon;
        velocity.X = 0.0F;
    }

    private void MoveVertical(ref Vector2 position, ref Vector2 velocity, float halfHeight,
        float deltaSeconds, Size bodySize, ref bool grounded)
    {
        var nextY = position.Y + velocity.Y * deltaSeconds;
        if (!TryGetVerticalLimit(position, nextY, bodySize, velocity.Y, out var limit))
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

    private bool TryGetHorizontalLimit(Vector2 position, float nextX, Size bodySize, float direction,
        out float limit)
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
                var box = World.GetTileCollisionBox(new TileVector(tileX, tileY));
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

    private bool TryGetVerticalLimit(Vector2 position, float nextY, Size bodySize, float direction,
        out float limit)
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
                var box = World.GetTileCollisionBox(new TileVector(tileX, tileY));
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

    private void ClampToWorld(ref Vector2 position, ref Vector2 velocity, float halfWidth, float halfHeight,
        ref bool grounded)
    {
        var minX = World.WorldLeftPixels + halfWidth;
        var maxX = World.WorldRightPixels - halfWidth;
        if (maxX < minX)
        {
            position.X = (World.WorldLeftPixels + World.WorldRightPixels) * 0.5F;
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
        var maxY = World.WorldHeightPixels - halfHeight;
        if (maxY < minY)
        {
            position.Y = World.WorldHeightPixels * 0.5F;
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

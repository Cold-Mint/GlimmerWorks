using System.Numerics;
using GlimmerWorks.Engine;
using GlimmerWorks.Engine.Math;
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

    private readonly List<Entity> _players = [];

    public override int Order => -200;

    public override IReadOnlyList<Type> DependentComponents { get; } =
        [typeof(PlayerComponent), typeof(Transform2D), typeof(VelocityComponent), typeof(PlayerInputComponent)];

    public override void OnTick(long deltaMs, long globalTick)
    {
        Entities.Query<Transform2D, VelocityComponent, PlayerComponent, PlayerInputComponent>(_players);
        var deltaSeconds = MathF.Min(deltaMs / 1000.0F, 0.1F);
        if (deltaSeconds <= 0.0F)
        {
            return;
        }

        foreach (var playerEntity in _players)
        {
            var transform = Entities.GetComponent<Transform2D>(playerEntity);
            var velocityComponent = Entities.GetComponent<VelocityComponent>(playerEntity);
            var player = Entities.GetComponent<PlayerComponent>(playerEntity);
            var input = Entities.GetComponent<PlayerInputComponent>(playerEntity);

            var velocity = velocityComponent.Value;
            var grounded = player.Grounded;
            var halfWidth = player.BodySize.X * 0.5F;
            var halfHeight = player.BodySize.Y * 0.5F;

            velocity.X = input.MoveAxis * player.MoveSpeed;
            if (input.JumpRequested && grounded)
            {
                velocity.Y = player.JumpSpeed;
                grounded = false;
            }

            velocity.Y -= player.Gravity * deltaSeconds;
            velocity.Y = MathF.Max(velocity.Y, -player.MaxFallSpeed);

            var position = transform.Position;
            var travelDistance = MathF.Max(MathF.Abs(velocity.X), MathF.Abs(velocity.Y)) * deltaSeconds;
            var stepCount = Math.Clamp(
                (int)MathF.Ceiling(travelDistance / (EngineConstant.TilePixelSize * 0.5F)), 1, 8);
            var stepSeconds = deltaSeconds / stepCount;
            for (var step = 0; step < stepCount; step++)
            {
                MoveHorizontal(ref position, ref velocity, halfWidth, stepSeconds, player.BodySize);
                MoveVertical(ref position, ref velocity, halfHeight, stepSeconds, player.BodySize, ref grounded);
            }

            ClampToWorld(ref position, ref velocity, halfWidth, halfHeight, ref grounded);
            transform.Position = position;

            velocityComponent.Value = velocity;
            player.Grounded = grounded;
            Entities.SetComponent(playerEntity, transform);
            Entities.SetComponent(playerEntity, velocityComponent);
            Entities.SetComponent(playerEntity, player);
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
        var candidate = new Vector2(nextX, position.Y);
        if (!OverlapsSolid(candidate, bodySize))
        {
            position.X = nextX;
            return;
        }

        if (velocity.X > 0.0F)
        {
            position.X = MathF.Floor((nextX + halfWidth) / EngineConstant.TilePixelSize) *
                         EngineConstant.TilePixelSize - halfWidth - CollisionEpsilon;
        }
        else
        {
            position.X = (MathF.Floor((nextX - halfWidth) / EngineConstant.TilePixelSize) + 1.0F) *
                         EngineConstant.TilePixelSize + halfWidth + CollisionEpsilon;
        }

        velocity.X = 0.0F;
    }

    private void MoveVertical(ref Vector2 position, ref Vector2 velocity, float halfHeight,
        float deltaSeconds, Size bodySize, ref bool grounded)
    {
        var nextY = position.Y + velocity.Y * deltaSeconds;
        var candidate = new Vector2(position.X, nextY);
        if (!OverlapsSolid(candidate, bodySize))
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
            position.Y = MathF.Floor((nextY + halfHeight) / EngineConstant.TilePixelSize) *
                         EngineConstant.TilePixelSize - halfHeight - CollisionEpsilon;
            grounded = false;
        }
        else
        {
            position.Y = (MathF.Floor((nextY - halfHeight) / EngineConstant.TilePixelSize) + 1.0F) *
                         EngineConstant.TilePixelSize + halfHeight + CollisionEpsilon;
            grounded = true;
        }

        velocity.Y = 0.0F;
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

    private bool OverlapsSolid(Vector2 center, Size bodySize)
    {
        var halfWidth = bodySize.X * 0.5F;
        var halfHeight = bodySize.Y * 0.5F;
        var left = center.X - halfWidth;
        var right = center.X + halfWidth;
        var bottom = center.Y - halfHeight;
        var top = center.Y + halfHeight;

        var minTileX = FloorToInt(left / EngineConstant.TilePixelSize);
        var maxTileX = FloorToInt((right - CollisionEpsilon) / EngineConstant.TilePixelSize);
        var minTileY = FloorToInt(bottom / EngineConstant.TilePixelSize);
        var maxTileY = FloorToInt((top - CollisionEpsilon) / EngineConstant.TilePixelSize);

        for (var tileY = minTileY; tileY <= maxTileY; tileY++)
        {
            if (tileY < 0)
            {
                return true;
            }

            for (var tileX = minTileX; tileX <= maxTileX; tileX++)
            {
                if (World.IsSolidTile(new TileVector(tileX, tileY)))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static int FloorToInt(float value)
    {
        return (int)MathF.Floor(value);
    }
}

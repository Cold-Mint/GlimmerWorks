using System.Numerics;
using GlimmerWorks.Engine;
using GlimmerWorks.Engine.Log;
using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.World;
using GlimmerWorks.Engine.World.Ecs;
using GlimmerWorks.Game.Ecs.Components;
using JetBrains.Annotations;

namespace GlimmerWorks.Game.Ecs.systems;

/// <summary>
/// <para>DroppedItemSystem</para>
/// <para>更新掉落物的物理状态，并在玩家靠近时自动放入背包。</para>
/// </summary>
[UsedImplicitly]
public class DroppedItemSystem : GameSystem
{
    private const float Gravity = 900.0F;
    private const float HalfDropSize = 5.0F;

    private readonly List<Entity> _drops = [];

    public override int Order => 300;

    public override IReadOnlyList<Type> DependentComponents { get; } =
        [typeof(DroppedItemComponent), typeof(Transform2D), typeof(VelocityComponent)];

    public override void OnTick(long deltaMs, long globalTick)
    {
        Entities.Query<Transform2D, VelocityComponent, DroppedItemComponent>(_drops);
        if (_drops.Count == 0)
        {
            return;
        }

        Vector2? playerPosition = null;
        var playerEntity = GameWorld.PlayerEntity.GetValueOrDefault();
        if (GameWorld.PlayerEntity.HasValue && Entities.IsAlive(playerEntity) &&
            Entities.TryGetComponent<Transform2D>(playerEntity, out var playerTransform))
        {
            playerPosition = playerTransform.Position;
        }

        var deltaSeconds = MathF.Min(deltaMs / 1000.0F, 0.1F);
        if (deltaSeconds <= 0.0F)
        {
            return;
        }

        foreach (var entity in _drops)
        {
            if (!Entities.IsAlive(entity) ||
                !Entities.TryGetComponent<Transform2D>(entity, out var transform) ||
                !Entities.TryGetComponent<VelocityComponent>(entity, out var velocityComponent) ||
                !Entities.TryGetComponent<DroppedItemComponent>(entity, out var drop))
            {
                continue;
            }

            drop.AgeSeconds += deltaSeconds;
            drop.PickupDelaySeconds -= deltaSeconds;
            if (drop.AgeSeconds >= drop.LifetimeSeconds)
            {
                Entities.DestroyEntity(entity);
                continue;
            }

            if (playerPosition is { } player && drop.PickupDelaySeconds <= 0.0F)
            {
                var dx = transform.Position.X - player.X;
                var dy = transform.Position.Y - player.Y;
                var radius = drop.PickupRadiusTiles * EngineConstant.TilePixelSize;
                if (dx * dx + dy * dy <= radius * radius)
                {
                    if (GameWorld.Inventory.TryAddItem(drop.Stack))
                    {
                        LogCat.Info(
                            $"[ItemDrop] pickup item={drop.Stack.Definition.ResourceId} count={drop.Stack.Count}");
                        Entities.DestroyEntity(entity);
                        continue;
                    }

                    LogCat.Debug(
                        $"[ItemDrop] inventory full, waiting: item={drop.Stack.Definition.ResourceId}");
                }
            }

            var velocity = velocityComponent.Value;
            velocity.Y -= Gravity * deltaSeconds;
            var position = transform.Position + velocity * deltaSeconds;

            var probeTile = new TileVector(
                FloorToInt(position.X / EngineConstant.TilePixelSize),
                FloorToInt((position.Y - HalfDropSize) / EngineConstant.TilePixelSize));
            var collisionBox = World.GetTileCollisionBox(probeTile);
            if (velocity.Y <= 0.0F && collisionBox is { } box &&
                (box.Mask & TileCollisionMask.Top) != 0 &&
                position.X >= box.Left && position.X <= box.Right)
            {
                position.Y = box.Top + HalfDropSize + 0.001F;
                velocity.Y = 0.0F;
                velocity.X *= 0.72F;
            }

            if (position.Y < -64.0F)
            {
                Entities.DestroyEntity(entity);
                continue;
            }

            transform.Position = position;
            velocityComponent.Value = velocity;
            Entities.SetComponent(entity, transform);
            Entities.SetComponent(entity, velocityComponent);
            Entities.SetComponent(entity, drop);
        }
    }

    private static int FloorToInt(float value)
    {
        return (int)MathF.Floor(value);
    }
}

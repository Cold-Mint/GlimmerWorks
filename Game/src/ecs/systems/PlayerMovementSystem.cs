using GlimmerWorks.Engine.World.Ecs;
using GlimmerWorks.Game.Ecs.Components;
using GlimmerWorks.Game.World;
using JetBrains.Annotations;

namespace GlimmerWorks.Game.Ecs.systems;

/// <summary>
/// <para>PlayerMovementSystem</para>
/// <para>处理玩家的重力、跳跃和与地面瓦片的 AABB 碰撞。</para>
/// </summary>
[UsedImplicitly]
public class PlayerMovementSystem : GameSystem
{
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

        var velocity = velocityComponent.Value;
        var grounded = creature.Grounded;
        var bodySize = collider.Size;

        velocity.X = input.MoveAxis * creature.MoveSpeed;
        if (input.JumpRequested && grounded)
        {
            velocity.Y = creature.JumpSpeed;
            grounded = false;
        }

        velocity.Y -= creature.Gravity * deltaSeconds;
        velocity.Y = MathF.Max(velocity.Y, -creature.MaxFallSpeed);

        var wasGrounded = grounded;
        var fallImpactSpeed = MathF.Max(0.0F, -velocity.Y);
        var position = transform.Position;
        TileBodyMovement.Move(World, ref position, ref velocity, bodySize, deltaSeconds, ref grounded);
        if (!wasGrounded && grounded)
        {
            FallDamageService.ApplyImpact(GameWorld, playerEntity, ref creature, position,
                fallImpactSpeed);
        }

        transform.Position = position;

        velocityComponent.Value = velocity;
        creature.Grounded = grounded;
        Entities.SetComponent(playerEntity, transform);
        Entities.SetComponent(playerEntity, velocityComponent);
        Entities.SetComponent(playerEntity, creature);
    }
}

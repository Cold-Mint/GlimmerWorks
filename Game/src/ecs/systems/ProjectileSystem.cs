using System.Numerics;
using GlimmerWorks.Engine;
using GlimmerWorks.Engine.Log;
using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.World;
using GlimmerWorks.Engine.World.Ecs;
using GlimmerWorks.Game.Ecs.Components;
using GlimmerWorks.Game.Items;
using GlimmerWorks.Game.World;
using JetBrains.Annotations;

namespace GlimmerWorks.Game.Ecs.systems;

/// <summary>
/// <para>
/// Moves ranged projectiles, checks tile and creature collisions, and applies damage to
/// the first creature hit.
/// </para>
/// <para>
/// 移动远程弹丸，检测瓦片和生物碰撞，并对第一个命中的生物造成伤害。
/// </para>
/// </summary>
[UsedImplicitly]
public class ProjectileSystem : GameSystem
{
    private const float HitStepPixels = 4.0F;

    private readonly List<Entity> _projectiles = [];
    private readonly List<Entity> _creatures = [];

    public override int Order => 250;

    public override IReadOnlyList<Type> DependentComponents { get; } =
        [typeof(ProjectileComponent), typeof(Transform2D), typeof(VelocityComponent)];

    public override void OnTick(long deltaMs, long globalTick)
    {
        Entities.Query<Transform2D, VelocityComponent, ProjectileComponent>(_projectiles);
        if (_projectiles.Count == 0)
        {
            return;
        }

        Entities.Query<Transform2D, CreatureComponent>(_creatures);
        var deltaSeconds = MathF.Min(deltaMs / 1000.0F, 0.1F);
        if (deltaSeconds <= 0.0F)
        {
            return;
        }

        foreach (var projectileEntity in _projectiles)
        {
            if (!Entities.IsAlive(projectileEntity) ||
                !Entities.TryGetComponent<Transform2D>(projectileEntity, out var transform) ||
                !Entities.TryGetComponent<VelocityComponent>(projectileEntity, out var velocityComponent) ||
                !Entities.TryGetComponent<ProjectileComponent>(projectileEntity, out var projectile))
            {
                continue;
            }

            projectile.RemainingSeconds -= deltaSeconds;
            if (projectile.RemainingSeconds <= 0.0F)
            {
                Entities.DestroyEntity(projectileEntity);
                continue;
            }

            var travel = velocityComponent.Value * deltaSeconds;
            var distance = travel.Length();
            var steps = Math.Clamp((int)MathF.Ceiling(distance / HitStepPixels), 1, 32);
            var step = travel / steps;
            var hit = false;
            var position = transform.Position;

            for (var index = 0; index < steps && !hit; index++)
            {
                position += step;
                if (HitsTile(position, projectile.Damage))
                {
                    hit = true;
                    break;
                }

                foreach (var creatureEntity in _creatures)
                {
                    if (creatureEntity == projectile.Owner ||
                        !Entities.IsAlive(creatureEntity) ||
                        !Entities.TryGetComponent<Transform2D>(creatureEntity, out var creatureTransform) ||
                        !Entities.TryGetComponent<CreatureComponent>(creatureEntity, out var creature) ||
                        creature.IsDead)
                    {
                        continue;
                    }

                    var relativeX = position.X - creatureTransform.Position.X;
                    var relativeY = position.Y - creatureTransform.Position.Y;
                    var partIndex = creature.FindHitPart(relativeX, relativeY);
                    if (partIndex < 0)
                    {
                        continue;
                    }

                    var applied = creature.TakeDamage(partIndex, projectile.Damage);
                    var part = creature.Parts[partIndex];
                    Entities.SetComponent(creatureEntity, creature);
                    GameWorld.Audio.PlaySound(creature.HurtSound, creatureTransform.Position);
                    LogCat.Info(
                        $"[Projectile] hit creature={creature.Definition.ResourceId} part={part.Id} " +
                        $"damage={applied:F1} part_health={part.Health:F1}/{part.MaxHealth:F1} " +
                        $"total={creature.Health:F1}/{creature.MaxHealth:F1}");
                    hit = true;
                    break;
                }
            }

            if (hit)
            {
                Entities.DestroyEntity(projectileEntity);
                continue;
            }

            transform.Position = position;
            Entities.SetComponent(projectileEntity, transform);
        }
    }

    private bool HitsTile(Vector2 position, float damage)
    {
        var tile = new TileVector(
            (int)MathF.Floor(position.X / EngineConstant.TilePixelSize),
            (int)MathF.Floor(position.Y / EngineConstant.TilePixelSize));
        var status = World.GetTileStatus(tile, TileLayerTypes.Ground);
        if (status == null || string.IsNullOrEmpty(status.TileResourceRef.ResourceId))
        {
            return false;
        }

        var box = World.GetTileCollisionBox(tile);
        if (box is not { } collisionBox ||
            !collisionBox.HasArea ||
            position.X < collisionBox.Left ||
            position.X > collisionBox.Right ||
            position.Y < collisionBox.Bottom ||
            position.Y > collisionBox.Top)
        {
            return false;
        }

        var result = TileDamageService.ApplyDamage(GameWorld, tile, TileLayerTypes.Ground, damage,
            "projectile");
        LogCat.Info(
            $"[Projectile] hit tile=({tile.X},{tile.Y}) damage={damage:F1} result={result}");
        return true;
    }
}

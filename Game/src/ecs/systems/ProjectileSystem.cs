using System.Numerics;
using GlimmerWorks.Engine;
using GlimmerWorks.Engine.Factions;
using GlimmerWorks.Engine.Log;
using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.World;
using GlimmerWorks.Engine.World.Ecs;
using GlimmerWorks.Game.Ecs.Components;
using GlimmerWorks.Game.Feedback;
using GlimmerWorks.Game.Items;
using GlimmerWorks.Game.World;
using JetBrains.Annotations;

namespace GlimmerWorks.Game.Ecs.systems;

/// <summary>
/// <para>
/// Moves ranged projectiles, checks tile and creature collisions, applies direct damage,
/// and detonates explosive projectiles on impact or at the end of their range.
/// </para>
/// <para>
/// 移动远程弹丸，检测瓦片和生物碰撞，造成直接伤害，并在命中或射程结束时引爆爆炸弹丸。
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

            if (projectile.FuseStarted)
            {
                projectile.FuseRemainingSeconds -= deltaSeconds;
                if (projectile.FuseRemainingSeconds <= 0.0F)
                {
                    Detonate(projectile, transform.Position);
                    Entities.DestroyEntity(projectileEntity);
                    continue;
                }
            }

            if (projectile.Stuck)
            {
                Entities.SetComponent(projectileEntity, projectile);
                continue;
            }

            projectile.RemainingSeconds -= deltaSeconds;
            if (projectile.RemainingSeconds <= 0.0F)
            {
                if (projectile.Sticky)
                {
                    StickProjectile(projectileEntity, projectile, transform, velocityComponent,
                        transform.Position);
                    continue;
                }

                Detonate(projectile, transform.Position);
                Entities.DestroyEntity(projectileEntity);
                continue;
            }

            var travel = velocityComponent.Value * deltaSeconds;
            var distance = travel.Length();
            var steps = Math.Clamp((int)MathF.Ceiling(distance / HitStepPixels), 1, 32);
            var step = travel / steps;
            var hit = false;
            var position = transform.Position;
            var totalDamage = projectile.Damages?.Sum(static entry => entry.Amount) ?? 0.0F;

            for (var index = 0; index < steps && !hit; index++)
            {
                position += step;
                if (HitsTile(position, totalDamage))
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

                    if (!projectile.FriendlyFire &&
                        FactionService.IsFriendly(World.AppContext.DataRepository,
                            projectile.OwnerFactions, creature.Factions))
                    {
                        continue;
                    }

                    var relativeX = position.X - creatureTransform.Position.X;
                    var relativeY = position.Y - creatureTransform.Position.Y;
                    if (!creature.ContainsPoint(relativeX, relativeY))
                    {
                        continue;
                    }

                    if (projectile.Damages is { Length: > 0 })
                    {
                        var appliedAny = false;
                        var isPlayer = Entities.TryGetComponent<PlayerComponent>(creatureEntity,
                            out _);
                        foreach (var damage in projectile.Damages)
                        {
                            if (damage.Amount <= 0.0F)
                            {
                                continue;
                            }

                            var applied = creature.TakeDamage(damage.Amount, damage.Type);
                            if (applied <= 0.0F)
                            {
                                continue;
                            }

                            appliedAny = true;
                            CombatFeedbackService.ReportDamage(creatureTransform.Position, applied,
                                isPlayer ? DamageFeedbackKind.PlayerHurt : DamageFeedbackKind.Normal,
                                damage.Type);
                            LogCat.Info(
                                $"[Projectile] hit creature={creature.Definition.ResourceId} " +
                                $"damage={applied:F1} type={damage.Type} " +
                                $"health={creature.Health:F1}/{creature.MaxHealth:F1}");
                        }

                        if (appliedAny)
                        {
                            Entities.SetComponent(creatureEntity, creature);
                            GameWorld.Audio.PlaySound(creature.HurtSound, creatureTransform.Position);
                        }
                    }

                    hit = true;
                    break;
                }
            }

            if (hit)
            {
                if (projectile.Sticky)
                {
                    StickProjectile(projectileEntity, projectile, transform, velocityComponent,
                        position);
                    continue;
                }

                Detonate(projectile, position);
                Entities.DestroyEntity(projectileEntity);
                continue;
            }

            transform.Position = position;
            Entities.SetComponent(projectileEntity, transform);
            Entities.SetComponent(projectileEntity, projectile);
        }
    }

    private void StickProjectile(Entity projectileEntity, ProjectileComponent projectile,
        Transform2D transform, VelocityComponent velocity, Vector2 position)
    {
        projectile.Stuck = true;
        transform.Position = position;
        velocity.Value = Vector2.Zero;
        Entities.SetComponent(projectileEntity, transform);
        Entities.SetComponent(projectileEntity, velocity);
        Entities.SetComponent(projectileEntity, projectile);
    }

    private void Detonate(ProjectileComponent projectile, Vector2 position)
    {
        if (projectile.ExplosionRadius <= 0.0F)
        {
            return;
        }

        ExplosionService.Explode(GameWorld, position, projectile.ExplosionRadius,
            projectile.ExplosionDamage, projectile.ExplosionDamageType,
            projectile.ExplosionTileDamage, projectile.Owner,
            projectile.OwnerFactions, projectile.FriendlyFire, projectile.ExplosionSound);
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

        if (damage > 0.0F)
        {
            var result = TileDamageService.ApplyDamage(GameWorld, tile, TileLayerTypes.Ground,
                damage, "projectile");
            LogCat.Info(
                $"[Projectile] hit tile=({tile.X},{tile.Y}) damage={damage:F1} result={result}");
        }

        return true;
    }
}

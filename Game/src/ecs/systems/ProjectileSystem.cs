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
using JetBrains.Annotations;

namespace GlimmerWorks.Game.Ecs.systems;

/// <summary>
/// <para>
/// Moves ranged projectiles, checks tile and creature collisions, applies direct damage,
/// and detonates explosive projectiles on impact or when their lifetime expires.
/// </para>
/// <para>
/// 移动远程弹丸，检测瓦片和生物碰撞，造成直接伤害，并在命中或存在时间结束时引爆爆炸弹丸。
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

    /// <summary>
    /// <para>Query active projectiles and creatures, then update every projectile for this tick.</para>
    /// <para>查询当前抛射体与生物，并更新本 Tick 中每个抛射体的状态。</para>
    /// </summary>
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
            UpdateProjectile(projectileEntity, deltaSeconds);
        }
    }

    /// <summary>
    /// <para>Update one projectile: fuse, stuck state, lifetime, movement and impact resolution.</para>
    /// <para>更新单个抛射体：处理引信、黏附状态、存在时间、移动与命中结算。</para>
    /// </summary>
    private void UpdateProjectile(Entity projectileEntity, float deltaSeconds)
    {
        if (!Entities.IsAlive(projectileEntity) ||
            !Entities.TryGetComponent<Transform2D>(projectileEntity, out var transform) ||
            !Entities.TryGetComponent<VelocityComponent>(projectileEntity, out var velocityComponent) ||
            !Entities.TryGetComponent<ProjectileComponent>(projectileEntity, out var projectile))
        {
            return;
        }

        if (UpdateFuse(projectileEntity, ref projectile, transform.Position))
        {
            return;
        }

        if (projectile.Stuck)
        {
            Entities.SetComponent(projectileEntity, projectile);
            return;
        }

        if (projectile.RemainingTicks <= 0)
        {
            ExpireProjectile(projectileEntity, projectile, transform, velocityComponent);
            return;
        }

        projectile.RemainingTicks--;
        var hitResult = AdvanceProjectile(
            projectile, transform.Position, velocityComponent.Value, deltaSeconds);
        if (hitResult.HitType != ProjectileHitType.None)
        {
            HandleImpact(projectileEntity, projectile, transform, velocityComponent, hitResult);
            return;
        }

        transform.Position = hitResult.Position;
        Entities.SetComponent(projectileEntity, transform);
        Entities.SetComponent(projectileEntity, projectile);
    }

    /// <summary>
    /// <para>Advance an armed timed fuse and detonate the projectile when it expires.</para>
    /// <para>推进已启动的定时引信，并在倒计时结束时引爆抛射体。</para>
    /// </summary>
    private bool UpdateFuse(Entity projectileEntity, ref ProjectileComponent projectile,
        Vector2 position)
    {
        if (!projectile.FuseStarted)
        {
            return false;
        }

        projectile.FuseRemainingTicks--;
        if (projectile.FuseRemainingTicks > 0)
        {
            return false;
        }

        Detonate(projectile, position);
        Entities.DestroyEntity(projectileEntity);
        return true;
    }

    /// <summary>
    /// <para>Resolve a projectile whose lifetime has expired, sticking or detonating it.</para>
    /// <para>处理存在时间耗尽的抛射体，使其黏附或引爆并移除。</para>
    /// </summary>
    private void ExpireProjectile(Entity projectileEntity, ProjectileComponent projectile,
        Transform2D transform, VelocityComponent velocityComponent)
    {
        if (projectile.AutoDetonate)
        {
            Detonate(projectile, transform.Position);
        }
        else
        {
            GameWorld.Particles.Emit(projectile.ImpactEffect, transform.Position, Vector2.Zero);
        }

        Entities.DestroyEntity(projectileEntity);
    }

    /// <summary>
    /// <para>Resolve a projectile impact by sticking it in place or detonating and removing it.</para>
    /// <para>处理抛射体命中：令其黏附在原地，或引爆并移除。</para>
    /// </summary>
    private void HandleImpact(Entity projectileEntity, ProjectileComponent projectile,
        Transform2D transform, VelocityComponent velocityComponent, ProjectileHitResult hitResult)
    {
        var hitDirection = velocityComponent.Value.LengthSquared() > 0.0001F
            ? -Vector2.Normalize(velocityComponent.Value)
            : Vector2.Zero;

        var stickyTarget = hitResult.HitType == ProjectileHitType.Wall
            ? StickyTarget.Wall
            : StickyTarget.Entity;
        if (projectile.Sticky.HasFlag(stickyTarget))
        {
            GameWorld.Particles.Emit(projectile.ImpactEffect, hitResult.Position, hitDirection);
            StickProjectile(projectileEntity, projectile, transform, velocityComponent, hitResult.Position);
            return;
        }

        if (projectile.AutoDetonate)
        {
            Detonate(projectile, hitResult.Position);
        }
        else
        {
            GameWorld.Particles.Emit(projectile.ImpactEffect, hitResult.Position, hitDirection);
        }

        Entities.DestroyEntity(projectileEntity);
    }

    /// <summary>
    /// <para>Move a projectile in small steps and test tile and creature collisions along the path.</para>
    /// <para>以小步长移动抛射体，并沿路径检测瓦片和生物碰撞。</para>
    /// </summary>
    private ProjectileHitResult AdvanceProjectile(
        ProjectileComponent projectile, Vector2 startPosition, Vector2 velocity, float deltaSeconds)
    {
        var travel = velocity * deltaSeconds;
        var distance = travel.Length();
        var steps = Math.Clamp((int)MathF.Ceiling(distance / HitStepPixels), 1, 32);
        var step = travel / steps;
        var position = startPosition;
        var totalDamage = MathF.Max(0.0F, projectile.TileDamage);

        for (var index = 0; index < steps; index++)
        {
            position += step;
            if (HitsTile(position, totalDamage))
            {
                return new ProjectileHitResult
                {
                    HitType = ProjectileHitType.Wall,
                    Position = position
                };
            }

            if (TryHitCreature(projectile, position))
            {
                return new ProjectileHitResult
                {
                    HitType = ProjectileHitType.Entity,
                    Position = position
                };
            }
        }

        return new ProjectileHitResult
        {
            HitType = ProjectileHitType.None,
            Position = position
        };
    }

    /// <summary>
    /// <para>Test whether the projectile position overlaps a hittable creature and apply damage.</para>
    /// <para>检测抛射体位置是否与可命中的生物重叠，并对其造成伤害。</para>
    /// </summary>
    private bool TryHitCreature(ProjectileComponent projectile, Vector2 position)
    {
        foreach (var creatureEntity in _creatures)
        {
            if (!TryGetHittableCreature(projectile, creatureEntity,
                    out var creatureTransform, out var creature))
            {
                continue;
            }

            var relativeX = position.X - creatureTransform.Position.X;
            var relativeY = position.Y - creatureTransform.Position.Y;
            if (!creature.ContainsPoint(relativeX, relativeY))
            {
                continue;
            }

            ApplyProjectileDamage(creatureEntity, creatureTransform.Position, ref creature, projectile);
            return true;
        }

        return false;
    }

    /// <summary>
    /// <para>Check whether a creature is alive and allowed to be hit by the projectile.</para>
    /// <para>检查生物是否存活，以及是否允许被该抛射体命中。</para>
    /// </summary>
    private bool TryGetHittableCreature(ProjectileComponent projectile, Entity creatureEntity,
        out Transform2D creatureTransform, out CreatureComponent creature)
    {
        creatureTransform = default;
        creature = default;
        if (!Entities.IsAlive(creatureEntity) ||
            !Entities.TryGetComponent(creatureEntity, out creatureTransform) ||
            !Entities.TryGetComponent(creatureEntity, out creature) ||
            creature.IsDead)
        {
            return false;
        }

        var isOwner = creatureEntity == projectile.Owner;
        if (isOwner && !projectile.CanDamageSelf)
        {
            return false;
        }

        return isOwner || projectile.FriendlyFire ||
               !FactionService.IsFriendly(World.AppContext.DataRepository,
                   projectile.OwnerFactions, creature.Factions);
    }

    /// <summary>
    /// <para>Apply every damage entry to a creature and publish combat feedback and hurt sound.</para>
    /// <para>对生物结算所有伤害条目，并发布战斗反馈与受击音效。</para>
    /// </summary>
    private void ApplyProjectileDamage(Entity creatureEntity, Vector2 creaturePosition,
        ref CreatureComponent creature, ProjectileComponent projectile)
    {
        if (projectile.Damages is not { Length: > 0 })
        {
            return;
        }

        var changedAny = false;
        var dealtDamage = false;
        var isPlayer = Entities.TryGetComponent<PlayerComponent>(creatureEntity, out _);
        foreach (var damage in projectile.Damages)
        {
            if (damage.Amount == 0.0F)
            {
                continue;
            }

            var applied = creature.TakeDamage(damage.Amount, damage.Type);
            if (applied <= 0.0F)
            {
                continue;
            }

            changedAny = true;
            if (damage.Amount > 0.0F)
            {
                dealtDamage = true;
                CombatFeedbackService.ReportDamage(creaturePosition, applied,
                    isPlayer ? DamageFeedbackKind.PlayerHurt : DamageFeedbackKind.Normal,
                    damage.Type);
                LogCat.Info(
                    $"[Projectile] hit creature={creature.Definition.ResourceId} " +
                    $"damage={applied:F1} type={damage.Type} " +
                    $"health={creature.Health:F1}/{creature.MaxHealth:F1}");
            }
            else
            {
                CombatFeedbackService.ReportDamage(creaturePosition, -applied,
                    DamageFeedbackKind.Heal, damage.Type);
                LogCat.Info(
                    $"[Projectile] heal creature={creature.Definition.ResourceId} " +
                    $"heal={applied:F1} type={damage.Type} " +
                    $"health={creature.Health:F1}/{creature.MaxHealth:F1}");
            }
        }

        if (!changedAny)
        {
            return;
        }

        Entities.SetComponent(creatureEntity, creature);
        if (dealtDamage)
        {
            GameWorld.Audio.PlaySound(creature.HurtSound, creaturePosition);
        }
    }

    /// <summary>
    /// <para>Stop a projectile at the given position and mark it as stuck.</para>
    /// <para>在指定位置停下抛射体，并标记为已黏附。</para>
    /// </summary>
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

    /// <summary>
    /// <para>Trigger the projectile explosion when it has a positive explosion radius.</para>
    /// <para>当抛射体具有正爆炸半径时触发爆炸。</para>
    /// </summary>
    private void Detonate(ProjectileComponent projectile, Vector2 position)
    {
        AppContext.DetonationService.Detonate(GameWorld, projectile, position);
    }

    /// <summary>
    /// <para>Check whether the projectile position overlaps a solid ground tile and damage it.</para>
    /// <para>检测抛射体位置是否与实体地面瓦片重叠，并对其造成挖掘伤害。</para>
    /// </summary>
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
        if (box is not { HasArea: true } collisionBox ||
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
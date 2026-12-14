using System.Numerics;
using GlimmerWorks.Engine;
using GlimmerWorks.Engine.Factions;
using GlimmerWorks.Engine.Log;
using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.Mods;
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
/// Drives data-configured hostile creatures. AI settings come from <c>[ai]</c> and an
/// optional <c>[held_item]</c> in the entity resource. Held items use the same generic item
/// path as the player, so data packs can arm creatures with guns, melee weapons or magic items
/// without changing C# code.
/// </para>
/// <para>
/// 驱动数据配置的敌对生物。AI 设置来自实体资源中的 <c>[ai]</c>，并可选配置
/// <c>[held_item]</c>。持有物品与玩家共用同一套通用物品路径，因此数据包无需修改 C#
/// 代码就能给生物装备枪械、近战武器或魔法物品。
/// </para>
/// </summary>
[UsedImplicitly]
public class CreatureAiSystem : GameSystem
{
    private readonly List<Entity> _creatures = [];

    public override int Order => -190;

    public override IReadOnlyList<Type> DependentComponents { get; } =
        [typeof(CreatureAiComponent), typeof(CreatureComponent), typeof(Transform2D),
            typeof(VelocityComponent)];

    public override void OnTick(long deltaMs, long globalTick)
    {
        var deltaSeconds = MathF.Min(deltaMs / 1000.0F, 0.1F);
        if (deltaSeconds <= 0.0F)
        {
            return;
        }

        var hasPlayer = TryGetLivingPlayer(out var playerEntity, out var playerTransform,
            out var playerFactions, out var playerBodySize);
        Entities.Query<CreatureAiComponent, CreatureComponent, Transform2D, VelocityComponent>(
            _creatures);

        foreach (var entity in _creatures)
        {
            if (!Entities.IsAlive(entity) ||
                !Entities.TryGetComponent<CreatureAiComponent>(entity, out var ai) ||
                !Entities.TryGetComponent<CreatureComponent>(entity, out var creature) ||
                !Entities.TryGetComponent<Transform2D>(entity, out var transform) ||
                !Entities.TryGetComponent<VelocityComponent>(entity, out var velocityComponent) ||
                !ai.Enabled || creature.IsDead)
            {
                continue;
            }

            var position = transform.Position;
            var velocity = velocityComponent.Value;
            var grounded = creature.Grounded;
            var distanceTiles = hasPlayer
                ? DistanceTiles(position, playerTransform.Position)
                : float.PositiveInfinity;
            var inTargetRange = hasPlayer && distanceTiles <= ai.TargetRangeTiles;
            var playerIsFriendly = inTargetRange &&
                                   FactionService.IsFriendly(World.AppContext.DataRepository,
                                       creature.Factions, playerFactions);
            var hasTarget = inTargetRange && !playerIsFriendly &&
                            (ai.CanChaseThroughWalls ||
                             HasLineOfSight(position, playerTransform.Position));
            var heldItem = Entities.TryGetComponent<CreatureHeldItemComponent>(entity, out var held)
                ? held
                : default;

            if (hasTarget)
            {
                if (ai.RamActive)
                {
                    UpdateRam(ref ai, playerEntity, playerTransform.Position, playerBodySize,
                        position, creature.BodySize, ref velocity, grounded);
                }
                else if (!TryStartRam(ref ai, position, playerTransform.Position, distanceTiles,
                             globalTick, ref velocity, grounded))
                {
                    UpdateChase(ref ai, entity, heldItem, playerEntity, playerTransform.Position,
                        distanceTiles, globalTick, deltaSeconds, ref creature, ref position,
                        ref velocity, ref grounded);
                }
            }
            else
            {
                if (ai.RamActive)
                {
                    EndRam(ref ai, ref velocity, grounded);
                }

                if (grounded)
                {
                    velocity.X = 0.0F;
                }
            }

            velocity.Y = MathF.Max(velocity.Y - creature.Gravity * deltaSeconds,
                -creature.MaxFallSpeed);

            var wasGrounded = grounded;
            var fallImpactSpeed = MathF.Max(0.0F, -velocity.Y);
            var desiredVelocityX = velocity.X;
            TileBodyMovement.Move(World, ref position, ref velocity, creature.BodySize,
                deltaSeconds, ref grounded);
            if (!wasGrounded && grounded)
            {
                FallDamageService.ApplyImpact(GameWorld, entity, ref creature, position,
                    fallImpactSpeed);
            }

            // A charging creature that ran into a wall damages the tiles in front of it.
            // 冲锋中的生物撞墙时会伤害前方的瓦片。
            if (ai.RamActive &&
                MathF.Abs(desiredVelocityX) > 0.01F &&
                MathF.Abs(velocity.X) <= 0.01F)
            {
                DamageTilesAhead(ref ai, position, creature.BodySize, globalTick);
            }

            // A walking creature that ran into a wall while chasing should try to jump over it.
            // 行走型生物追击时撞墙后应尝试跳过去。
            if (hasTarget && !ai.RamActive && ai.Movement == CreatureAiMovement.Walk && grounded &&
                ai.JumpWhenBlocked && MathF.Abs(desiredVelocityX) > 0.01F &&
                MathF.Abs(velocity.X) <= 0.01F)
            {
                velocity.Y = creature.JumpSpeed;
                grounded = false;
            }

            transform.Position = position;
            velocityComponent.Value = velocity;
            creature.Grounded = grounded;
            Entities.SetComponent(entity, ai);
            Entities.SetComponent(entity, transform);
            Entities.SetComponent(entity, velocityComponent);
            Entities.SetComponent(entity, creature);
        }
    }

    private void UpdateChase(ref CreatureAiComponent ai, Entity entity,
        CreatureHeldItemComponent heldItem, Entity playerEntity, Vector2 playerPosition,
        float distanceTiles, long globalTick, float deltaSeconds, ref CreatureComponent creature,
        ref Vector2 position, ref Vector2 velocity, ref bool grounded)
    {
        var hasUsableHeldItem = heldItem.Item is { Count: > 0, IsDurabilityExhausted: false };
        var wantedRange = hasUsableHeldItem
            ? ai.AttackRangeTiles
            : ai.ContactAttackRangeTiles;
        var inAttackRange = distanceTiles <= wantedRange;
        var deltaX = playerPosition.X - position.X;
        var direction = MathF.Abs(deltaX) <= 0.5F ? 0.0F : MathF.Sign(deltaX);

        if (inAttackRange && globalTick >= ai.NextAttackTick)
        {
            if (hasUsableHeldItem && heldItem.Item is { } item)
            {
                // Use the held item through the same generic path as the player. This supports
                // ranged weapons, melee weapons, magic items, tools and consumables.
                // 通过与玩家相同的通用路径使用持有物品，支持远程武器、近战武器、魔法物品、工具和消耗品。
                var used = ItemUseService.TryUse(
                    World,
                    entity,
                    item,
                    PositionToTile(playerPosition),
                    new BodyCollider(position, creature.BodySize),
                    deltaSeconds,
                    globalTick,
                    heldItem.Action,
                    heldItem.Cooldowns,
                    ai.AttackRangeTiles);
                if (used)
                {
                    ai.NextAttackTick = globalTick + ai.AttackCooldownTicks;
                }
            }
            else if (!hasUsableHeldItem &&
                     distanceTiles <= ai.ContactAttackRangeTiles)
            {
                AttackPlayer(playerEntity, ai.AttackDamage, ai.AttackDamageType);
                ai.NextAttackTick = globalTick + ai.AttackCooldownTicks;
            }
        }

        // Stop at the configured attack range. Ranged creatures shoot from there while
        // melee creatures close in until contact range.
        // 到达配置的攻击距离后停止移动。远程生物在此射击，近战生物会继续接近到接触距离。
        if (inAttackRange)
        {
            if (grounded)
            {
                velocity.X = 0.0F;
            }

            return;
        }

        if (ai.Movement == CreatureAiMovement.Hop)
        {
            if (grounded && globalTick >= ai.NextHopTick)
            {
                velocity.X = direction * creature.MoveSpeed;
                velocity.Y = creature.JumpSpeed;
                grounded = false;
                ai.NextHopTick = globalTick + ai.HopIntervalTicks;
            }

            return;
        }

        velocity.X = direction * creature.MoveSpeed;
    }

    /// <summary>
    /// <para>
    /// Start a ramming charge when the target is close enough, roughly on the same level and
    /// the charge cooldown has elapsed.
    /// </para>
    /// <para>
    /// 当目标进入冲锋距离、与生物大致处于同一高度且冷却结束时，开始一次冲撞。
    /// </para>
    /// </summary>
    private static bool TryStartRam(ref CreatureAiComponent ai, Vector2 position,
        Vector2 playerPosition, float distanceTiles, long globalTick, ref Vector2 velocity,
        bool grounded)
    {
        if (!ai.RamEnabled ||
            ai.RamActive ||
            ai.RamStartRangeTiles <= 0.0F ||
            ai.RamSpeed <= 0.0F ||
            !grounded ||
            globalTick < ai.NextRamTick ||
            distanceTiles > ai.RamStartRangeTiles ||
            distanceTiles <= ai.ContactAttackRangeTiles)
        {
            return false;
        }

        var deltaX = playerPosition.X - position.X;
        if (MathF.Abs(deltaX) <= 0.5F ||
            MathF.Abs(playerPosition.Y - position.Y) > EngineConstant.TilePixelSize * 1.5F)
        {
            return false;
        }

        ai.RamActive = true;
        ai.RamDirection = MathF.Sign(deltaX);
        ai.RamRemainingTicks = ai.RamMaxTicks;
        ai.RamHitTarget = false;
        ai.NextRamTick = globalTick + ai.RamCooldownTicks;
        ai.NextRamTileDamageTick = -1;
        velocity.X = ai.RamDirection * ai.RamSpeed;
        return true;
    }

    /// <summary>
    /// <para>
    /// Advance one charge. The creature keeps its initial horizontal direction and deals ram
    /// damage once when its body overlaps the player.
    /// </para>
    /// <para>
    /// 推进一步冲锋。生物保持最初的冲锋方向，并在身体与玩家重叠时造成一次冲撞伤害。
    /// </para>
    /// </summary>
    private void UpdateRam(ref CreatureAiComponent ai, Entity playerEntity,
        Vector2 playerPosition, Size playerBodySize, Vector2 position, Size bodySize,
        ref Vector2 velocity, bool grounded)
    {
        velocity.X = ai.RamDirection * ai.RamSpeed;

        if (!ai.RamHitTarget &&
            BodiesOverlap(position, bodySize, playerPosition, playerBodySize))
        {
            ai.RamHitTarget = true;
            ai.RamRemainingTicks = 0;
            AttackPlayer(playerEntity, ai.RamDamage, ai.RamDamageType);
            CombatFeedbackService.ReportShake(2.0F);
            EndRam(ref ai, ref velocity, grounded);
            return;
        }

        ai.RamRemainingTicks--;
        if (ai.RamRemainingTicks <= 0)
        {
            EndRam(ref ai, ref velocity, grounded);
        }
    }

    private static void EndRam(ref CreatureAiComponent ai, ref Vector2 velocity, bool grounded)
    {
        ai.RamActive = false;
        ai.RamRemainingTicks = 0;
        ai.RamHitTarget = false;
        if (grounded)
        {
            velocity.X = 0.0F;
        }
    }

    /// <summary>
    /// <para>
    /// Damage contiguous blocking tile columns in front of a charging creature. Multiple
    /// impacts accumulate mining progress, so hard walls break after a few charges.
    /// </para>
    /// <para>
    /// 对冲锋生物前方的连续阻挡瓦片列造成伤害。多次撞击会累积挖掘进度，因此坚硬的墙
    /// 会在数次冲锋后被撞穿。
    /// </para>
    /// </summary>
    private void DamageTilesAhead(ref CreatureAiComponent ai, Vector2 position, Size bodySize,
        long globalTick)
    {
        if (ai.RamTileDamage <= 0.0F || globalTick < ai.NextRamTileDamageTick)
        {
            return;
        }

        var direction = MathF.Sign(ai.RamDirection);
        if (MathF.Abs(direction) < 0.01F)
        {
            return;
        }

        const float tileSize = EngineConstant.TilePixelSize;
        var halfWidth = bodySize.X * 0.5F;
        var halfHeight = bodySize.Y * 0.5F;
        var leadingEdge = position.X + direction * halfWidth;
        var probe = leadingEdge + direction * (tileSize * 0.25F);
        var firstTileX = FloorToInt(probe / tileSize);
        var minTileY = FloorToInt((position.Y - halfHeight + 1.0F) / tileSize);
        var maxTileY = FloorToInt((position.Y + halfHeight - 1.0F) / tileSize);
        var didHit = false;

        for (var depth = 0; depth < Math.Max(1, ai.RamBreakDepthTiles); depth++)
        {
            var columnX = firstTileX + (int)direction * depth;
            var columnHit = false;
            for (var tileY = minTileY; tileY <= maxTileY; tileY++)
            {
                var tile = new TileVector(columnX, tileY);
                if (World.GetTileCollisionBox(tile) is not { } box || !box.HasArea)
                {
                    continue;
                }

                columnHit = true;
                TileDamageService.ApplyDamage(GameWorld, tile, TileLayerTypes.Ground,
                    ai.RamTileDamage, "ram", 80);
            }

            didHit |= columnHit;

            // Do not damage walls behind an empty column; only smash what the body touches.
            // 不伤害空气列后方的墙，只撞碎身体接触到的部分。
            if (!columnHit)
            {
                break;
            }
        }

        if (didHit)
        {
            ai.NextRamTileDamageTick = globalTick + Math.Max(1, ai.RamTileHitIntervalTicks);
        }
    }

    private static bool BodiesOverlap(Vector2 left, Size leftSize, Vector2 right, Size rightSize)
    {
        return MathF.Abs(left.X - right.X) <= (leftSize.X + rightSize.X) * 0.5F &&
               MathF.Abs(left.Y - right.Y) <= (leftSize.Y + rightSize.Y) * 0.5F;
    }

    private void AttackPlayer(Entity playerEntity, float damage, DamageType damageType)
    {
        if (damage <= 0.0F ||
            !Entities.TryGetComponent<CreatureComponent>(playerEntity, out var playerCreature) ||
            playerCreature.IsDead)
        {
            return;
        }

        var applied = playerCreature.TakeDamage(damage, damageType);
        if (applied <= 0.0F)
        {
            return;
        }

        Entities.SetComponent(playerEntity, playerCreature);
        if (Entities.TryGetComponent<Transform2D>(playerEntity, out var playerTransform))
        {
            GameWorld.Audio.PlaySound(playerCreature.HurtSound, playerTransform.Position);
            CombatFeedbackService.ReportDamage(playerTransform.Position, applied,
                DamageFeedbackKind.PlayerHurt, damageType);
        }

        LogCat.Debug(
            $"[CreatureAI] attack player damage={applied:F1} type={damageType} " +
            $"health={playerCreature.Health:F1}/{playerCreature.MaxHealth:F1}");
    }

    private bool TryGetLivingPlayer(out Entity playerEntity, out Transform2D playerTransform,
        out ResourceRef[]? playerFactions, out Size playerBodySize)
    {
        playerEntity = default;
        playerTransform = default;
        playerFactions = null;
        playerBodySize = default;
        if (GameWorld.PlayerEntity is not { } player ||
            !Entities.IsAlive(player) ||
            !Entities.TryGetComponent<Transform2D>(player, out var transform) ||
            !Entities.TryGetComponent<CreatureComponent>(player, out var creature) ||
            creature.IsDead)
        {
            return false;
        }

        playerEntity = player;
        playerTransform = transform;
        playerFactions = creature.Factions;
        playerBodySize = creature.BodySize;
        return true;
    }

    /// <summary>
    /// <para>
    /// Sample the segment between two world positions and return false when it crosses a
    /// colliding tile. Endpoints are ignored so a creature standing next to a wall still sees
    /// targets on its own side.
    /// </para>
    /// <para>
    /// 对两个世界坐标之间的线段采样；穿过碰撞瓦片时返回 false。忽略两端点，避免贴着墙的
    /// 生物看不到自己这一侧的目标。
    /// </para>
    /// </summary>
    private bool HasLineOfSight(Vector2 from, Vector2 to)
    {
        const float sampleStepPixels = EngineConstant.TilePixelSize * 0.25F;
        var delta = to - from;
        var distance = delta.Length();
        if (distance <= 0.001F)
        {
            return true;
        }

        var steps = Math.Max(1, (int)MathF.Ceiling(distance / sampleStepPixels));
        for (var step = 1; step < steps; step++)
        {
            var t = step / (float)steps;
            var point = from + delta * t;
            var tile = new TileVector(
                (int)MathF.Floor(point.X / EngineConstant.TilePixelSize),
                (int)MathF.Floor(point.Y / EngineConstant.TilePixelSize));
            if (World.GetTileCollisionBox(tile) is not { } box)
            {
                continue;
            }

            if (point.X >= box.Left && point.X <= box.Right &&
                point.Y >= box.Bottom && point.Y <= box.Top)
            {
                return false;
            }
        }

        return true;
    }

    private static float DistanceTiles(Vector2 left, Vector2 right)
    {
        return Vector2.Distance(left, right) / EngineConstant.TilePixelSize;
    }

    private static TileVector PositionToTile(Vector2 position)
    {
        return new TileVector(
            (int)MathF.Floor(position.X / EngineConstant.TilePixelSize),
            (int)MathF.Floor(position.Y / EngineConstant.TilePixelSize));
    }

    private static int FloorToInt(float value)
    {
        return (int)MathF.Floor(value);
    }
}

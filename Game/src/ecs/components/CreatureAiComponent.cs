using GlimmerWorks.Engine;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Engine.World.Ecs;

namespace GlimmerWorks.Game.Ecs.Components;

/// <summary>
/// <para>How a data-driven creature moves while chasing its target.</para>
/// <para>数据驱动生物追击目标时的移动方式。</para>
/// </summary>
public enum CreatureAiMovement
{
    /// <summary>
    /// <para>Move horizontally and jump when blocked.</para>
    /// <para>水平移动，并在被阻挡时跳跃。</para>
    /// </summary>
    Walk,

    /// <summary>
    /// <para>Jump toward the target at fixed intervals.</para>
    /// <para>按固定间隔朝目标跳跃。</para>
    /// </summary>
    Hop
}

/// <summary>
/// <para>
/// Runtime state for the generic hostile creature AI. Configuration is copied from the
/// entity data-pack resource so the AI itself remains data-driven.
/// </para>
/// <para>
/// 通用敌对生物 AI 的运行时状态。配置从实体数据包资源复制而来，因此 AI 行为保持数据驱动。
/// </para>
/// </summary>
public struct CreatureAiComponent : IComponent
{
    public bool Enabled { get; set; }

    public CreatureAiMovement Movement { get; set; }

    public float TargetRangeTiles { get; set; }

    public bool CanChaseThroughWalls { get; set; }

    public float AttackRangeTiles { get; set; }

    public float ContactAttackRangeTiles { get; set; }

    public float AttackDamage { get; set; }

    public DamageType AttackDamageType { get; set; }

    public int AttackCooldownTicks { get; set; }

    public int HopIntervalTicks { get; set; }

    public bool JumpWhenBlocked { get; set; }

    /// <summary>
    /// <para>Whether this creature can perform a ramming charge.</para>
    /// <para>该生物是否可以发动冲撞冲锋。</para>
    /// </summary>
    public bool RamEnabled { get; set; }

    /// <summary>
    /// <para>Distance in tiles at which a charge may start.</para>
    /// <para>可以开始冲锋的距离（瓦片）。</para>
    /// </summary>
    public float RamStartRangeTiles { get; set; }

    /// <summary>
    /// <para>Horizontal speed in pixels per second while charging.</para>
    /// <para>冲锋时的水平速度（像素/秒）。</para>
    /// </summary>
    public float RamSpeed { get; set; }

    /// <summary>
    /// <para>Maximum duration of one charge in ticks.</para>
    /// <para>一次冲锋的最大持续 Tick 数。</para>
    /// </summary>
    public int RamMaxTicks { get; set; }

    /// <summary>
    /// <para>Damage dealt to the player when a charge connects.</para>
    /// <para>冲锋命中玩家时造成的伤害。</para>
    /// </summary>
    public float RamDamage { get; set; }

    /// <summary>
    /// <para>Damage category dealt when a charge connects.</para>
    /// <para>冲锋命中时造成的伤害类型。</para>
    /// </summary>
    public DamageType RamDamageType { get; set; }

    /// <summary>
    /// <para>Minimum number of ticks between two charges.</para>
    /// <para>两次冲锋之间至少间隔的 Tick 数。</para>
    /// </summary>
    public int RamCooldownTicks { get; set; }

    /// <summary>
    /// <para>Damage applied to blocking tiles hit by a charge.</para>
    /// <para>冲锋撞到阻挡瓦片时造成的伤害。</para>
    /// </summary>
    public float RamTileDamage { get; set; }

    /// <summary>
    /// <para>Number of contiguous tile columns a single impact may damage.</para>
    /// <para>一次撞击最多可伤害的连续瓦片列数。</para>
    /// </summary>
    public int RamBreakDepthTiles { get; set; }

    /// <summary>
    /// <para>Minimum number of ticks between tile impacts while blocked.</para>
    /// <para>被阻挡时两次瓦片撞击之间至少间隔的 Tick 数。</para>
    /// </summary>
    public int RamTileHitIntervalTicks { get; set; }

    /// <summary>
    /// <para>Whether the creature is currently charging.</para>
    /// <para>该生物当前是否正在冲锋。</para>
    /// </summary>
    public bool RamActive { get; set; }

    /// <summary>
    /// <para>Horizontal charge direction: -1 for left, 1 for right.</para>
    /// <para>水平冲锋方向：-1 向左，1 向右。</para>
    /// </summary>
    public float RamDirection { get; set; }

    /// <summary>
    /// <para>Remaining charge ticks.</para>
    /// <para>冲锋剩余 Tick 数。</para>
    /// </summary>
    public int RamRemainingTicks { get; set; }

    /// <summary>
    /// <para>Tick of the next allowed charge, or -1 when the creature has not charged yet.</para>
    /// <para>下一次允许冲锋的 Tick；-1 表示尚未冲锋过。</para>
    /// </summary>
    public long NextRamTick { get; set; }

    /// <summary>
    /// <para>Tick of the next allowed tile impact, or -1 when no impact is pending.</para>
    /// <para>下一次允许撞击瓦片的 Tick；-1 表示当前没有待处理的撞击。</para>
    /// </summary>
    public long NextRamTileDamageTick { get; set; }

    /// <summary>
    /// <para>Whether the current charge has already hit the player.</para>
    /// <para>当前冲锋是否已经命中过玩家。</para>
    /// </summary>
    public bool RamHitTarget { get; set; }

    /// <summary>
    /// <para>Tick of the next allowed attack, or -1 when the creature has not attacked yet.</para>
    /// <para>下一次允许攻击的 Tick；-1 表示尚未攻击过。</para>
    /// </summary>
    public long NextAttackTick { get; set; }

    /// <summary>
    /// <para>Tick of the next allowed hop, or -1 when the creature has not hopped yet.</para>
    /// <para>下一次允许跳跃的 Tick；-1 表示尚未跳跃过。</para>
    /// </summary>
    public long NextHopTick { get; set; }

    public static CreatureAiComponent From(EntityResource resource)
    {
        var ai = resource.Ai;
        var ram = ai.Ram ?? new CreatureRamResource();
        var movement = string.Equals(ai.Movement?.Trim(), "hop", StringComparison.OrdinalIgnoreCase)
            ? CreatureAiMovement.Hop
            : CreatureAiMovement.Walk;

        return new CreatureAiComponent
        {
            Enabled = ai.Enabled,
            Movement = movement,
            TargetRangeTiles = MathF.Max(0.0F, ai.TargetRangeTiles),
            CanChaseThroughWalls = ai.CanChaseThroughWalls,
            AttackRangeTiles = MathF.Max(0.0F, ai.AttackRangeTiles),
            ContactAttackRangeTiles = MathF.Max(0.0F, ai.ContactAttackRangeTiles),
            AttackDamage = MathF.Max(0.0F, ai.AttackDamage),
            AttackDamageType = ai.AttackDamageType,
            AttackCooldownTicks = Math.Max(1, ai.AttackCooldownTicks),
            HopIntervalTicks = Math.Max(1, ai.HopIntervalTicks),
            JumpWhenBlocked = ai.JumpWhenBlocked,
            RamEnabled = ram.Enabled,
            RamStartRangeTiles = MathF.Max(0.0F, ram.StartRangeTiles),
            RamSpeed = MathF.Max(0.0F, ram.Speed),
            RamMaxTicks = Math.Max(1, ram.MaxTicks),
            RamDamage = MathF.Max(0.0F, ram.Damage),
            RamDamageType = ram.DamageType,
            RamCooldownTicks = Math.Max(1, ram.CooldownTicks),
            RamTileDamage = MathF.Max(0.0F, ram.TileDamage),
            RamBreakDepthTiles = Math.Max(1, ram.BreakDepthTiles),
            RamTileHitIntervalTicks = Math.Max(1, ram.TileHitIntervalTicks),
            RamActive = false,
            RamDirection = 0.0F,
            RamRemainingTicks = 0,
            NextRamTick = -1,
            NextRamTileDamageTick = -1,
            RamHitTarget = false,
            NextAttackTick = -1,
            NextHopTick = -1
        };
    }
}

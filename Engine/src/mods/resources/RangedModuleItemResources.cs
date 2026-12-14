using GlimmerWorks.Engine.Attributes;
using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Engine.Mods.Resources;

/// <summary>
/// <para>
/// Passive ranged module that modifies the base projectile fired by a projectile ability,
/// for example by increasing its speed, range or size. Multiple projectile modules in
/// one composable item multiply their modifiers together.
/// </para>
/// <para>
/// 被动远程模块，用于修改远程能力发射的基础抛射体，例如提高速度、射程或尺寸。同一
/// 可组合物品中的多个抛射体模块会连乘其修改倍率。
/// </para>
/// </summary>
[UsedImplicitly]
[DataPackResource("projectile_module")]
public class ProjectileModuleItemResource : AbilityItemResource
{
    /// <summary>
    /// <para>Multiplier applied to the base projectile speed.</para>
    /// <para>作用于基础抛射体速度的倍率。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("projectile_speed_multiplier")]
    public float ProjectileSpeedMultiplier { get; set; } = 1.0F;

    /// <summary>
    /// <para>Multiplier applied to the base projectile range.</para>
    /// <para>作用于基础抛射体射程的倍率。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("range_multiplier")]
    public float RangeMultiplier { get; set; } = 1.0F;

    /// <summary>
    /// <para>
    /// Multiplier applied to the base projectile visual size derived from its material
    /// layers.
    /// </para>
    /// <para>作用于由材质图层决定的基础抛射体视觉尺寸的倍率。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("projectile_size_multiplier")]
    public float ProjectileSizeMultiplier { get; set; } = 1.0F;
}

/// <summary>
/// <para>
/// Passive ranged module that adds direct impact damage to a projectile.
/// Multiple damage modules in one composable item add their damage together.
/// </para>
/// <para>
/// 被动远程模块，为弹丸增加直接命中伤害。同一可组合物品中的多个伤害模块伤害相加。
/// </para>
/// </summary>
[UsedImplicitly]
[DataPackResource("damage_module")]
public class DamageModuleItemResource : AbilityItemResource
{
    /// <summary>
    /// <para>Direct damage dealt by the projectile.</para>
    /// <para>弹丸造成的直接伤害。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("damage")]
    public float Damage { get; set; }

    /// <summary>
    /// <para>Damage category dealt by this module.</para>
    /// <para>该模块造成的伤害类型。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("damage_type")]
    public DamageType DamageType { get; set; } = DamageType.Physical;
}

/// <summary>
/// <para>
/// Passive ranged module that turns a projectile into an explosive projectile when it
/// hits or reaches the end of its range.
/// </para>
/// <para>
/// 被动远程模块，使弹丸命中或到达射程终点时产生爆炸。
/// </para>
/// </summary>
[UsedImplicitly]
[DataPackResource("explosion_module")]
public class ExplosionModuleItemResource : AbilityItemResource
{
    /// <summary>
    /// <para>Explosion radius in tiles. Zero disables the explosion.</para>
    /// <para>爆炸半径（瓦片）。为零表示不爆炸。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("explosion_radius_tiles")]
    public float ExplosionRadiusTiles { get; set; }

    /// <summary>
    /// <para>Damage dealt to creatures inside the explosion radius.</para>
    /// <para>对爆炸半径内生物造成的伤害。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("explosion_damage")]
    public float ExplosionDamage { get; set; }

    /// <summary>
    /// <para>Damage category dealt by the explosion to creatures.</para>
    /// <para>爆炸对生物造成的伤害类型。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("damage_type")]
    public DamageType DamageType { get; set; } = DamageType.Physical;

    /// <summary>
    /// <para>Mining damage dealt to every tile inside the explosion radius.</para>
    /// <para>对爆炸半径内每个瓦片造成的挖掘伤害。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("explosion_tile_damage")]
    public float ExplosionTileDamage { get; set; }

    /// <summary>
    /// <para>Sound played when the projectile explodes.</para>
    /// <para>弹丸爆炸时播放的音效。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("explosion_sound")]
    public ResourceRef ExplosionSound { get; set; } = new();

    public override void BeforeRegister(string selfPackId)
    {
        base.BeforeRegister(selfPackId);
        if (!string.IsNullOrEmpty(ExplosionSound.ResourceType) ||
            !string.IsNullOrEmpty(ExplosionSound.ResourceId))
        {
            ExplosionSound.RequesterPackId = selfPackId;
        }
    }
}

/// <summary>
/// <para>
/// Passive ranged module that spreads multiple projectiles evenly across a horizontal
/// fan around the aim direction.
/// </para>
/// <para>
/// 被动远程模块，让多发弹丸围绕瞄准方向在指定角度范围内均匀散射。
/// </para>
/// </summary>
[UsedImplicitly]
[DataPackResource("spread_angle_module")]
public class SpreadAngleModuleItemResource : AbilityItemResource
{
    /// <summary>
    /// <para>Total spread angle in degrees centered on the aim direction.</para>
    /// <para>围绕瞄准方向的散射总角度（度）。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("spread_angle_degrees")]
    public float SpreadAngleDegrees { get; set; }
}

/// <summary>
/// <para>Passive ranged module that controls how many projectiles one shot fires.</para>
/// <para>被动远程模块，控制一次射击发射多少发弹丸。</para>
/// </summary>
[UsedImplicitly]
[DataPackResource("projectile_count_module")]
public class ProjectileCountModuleItemResource : AbilityItemResource
{
    /// <summary>
    /// <para>Number of projectiles fired per shot. Values below one are treated as one.</para>
    /// <para>每次射击发射的弹丸数量。小于 1 时按 1 处理。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("projectile_count")]
    public int ProjectileCount { get; set; } = 1;
}

/// <summary>
/// <para>
/// Passive ranged module that makes a projectile stick in place when it hits a tile or
/// reaches the end of its range instead of being destroyed immediately.
/// </para>
/// <para>
/// 被动远程模块，使弹丸命中瓦片或到达射程终点后停在原地，而不是立刻消失。
/// </para>
/// </summary>
[UsedImplicitly]
[DataPackResource("sticky_module")]
public class StickyModuleItemResource : AbilityItemResource
{
}

/// <summary>
/// <para>
/// Passive ranged module that makes a projectile detonate after a fixed countdown that
/// starts when it is fired. Combine it with a sticky module to create a timed sticky bomb.
/// </para>
/// <para>
/// 被动远程模块，使弹丸在发射后经过固定倒计时自动爆炸。与黏性模块组合可以制作定时
/// 黏性炸弹。
/// </para>
/// </summary>
[UsedImplicitly]
[DataPackResource("timed_explosion_module")]
public class TimedExplosionModuleItemResource : AbilityItemResource
{
    /// <summary>
    /// <para>Detonation delay in simulation ticks. Zero disables the timed explosion.</para>
    /// <para>引爆延迟的模拟 Tick 数。为零表示禁用定时爆炸。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("fuse_delay_ticks")]
    public int FuseDelayTicks { get; set; } = 25;
}

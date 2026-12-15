using GlimmerWorks.Engine.Attributes;
using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Engine.Mods.Resources.Projectile;

/// <summary>
/// <para>
/// Decoration resource for projectile launchers and projectiles. Unset fields leave the
/// target value unchanged; delta fields are added and multiplier fields are multiplied.
/// </para>
/// <para>
/// 发射器与抛射体的装饰资源。未设置的字段保持目标值不变；增量字段相加，倍率字段相乘。
/// </para>
/// </summary>
[UsedImplicitly]
[DataPackResource("projectile_decoration_item")]
public class ProjectileDecorationAbilityResource : AbilityItemResource
{
    /// <summary>
    /// <para>Added to the launcher's projectile count per shot.</para>
    /// <para>增加到发射器每次射击的抛射体数量。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("projectile_count_bonus")]
    public int ProjectileCountBonus { get; set; }

    /// <summary>
    /// <para>Added to the launcher's total spread angle in degrees.</para>
    /// <para>增加到发射器的散射总角度（度）。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("spread_angle_bonus_degrees")]
    public float SpreadAngleBonusDegrees { get; set; }

    /// <summary>
    /// <para>Multiplier applied to the projectile speed.</para>
    /// <para>作用于抛射体速度的倍率。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("projectile_speed_multiplier")]
    public float ProjectileSpeedMultiplier { get; set; } = 1.0F;

    /// <summary>
    /// <para>Added to the projectile lifetime in simulation ticks.</para>
    /// <para>增加到抛射体存在时间（模拟 Tick 数）。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("lifetime_ticks_delta")]
    public int LifetimeTicksDelta { get; set; }

    /// <summary>
    /// <para>Overrides whether the projectile can damage creatures on the shooter's side.</para>
    /// <para>覆盖抛射体是否可以伤害射手同阵营的生物。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("friendly_fire")]
    public bool? FriendlyFire { get; set; }

    /// <summary>
    /// <para>Overrides whether the projectile can damage its shooter.</para>
    /// <para>覆盖抛射体是否可以伤害发射者自身。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("can_damage_self")]
    public bool? CanDamageSelf { get; set; }

    /// <summary>
    /// <para>
    /// Overrides whether the projectile material rotates so the texture's top edge points
    /// along the projectile's movement direction.
    /// </para>
    /// <para>
    /// 覆盖抛射体材质是否旋转，使纹理上方朝向抛射体的移动方向。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("rotate_material_to_velocity")]
    public bool? RotateMaterialToVelocity { get; set; }

    /// <summary>
    /// <para>Multiplier applied to direct projectile damage before damage delta is added.</para>
    /// <para>在加上伤害变化量之前，作用于抛射体直接伤害的倍率。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("damage_multiplier")]
    public float DamageMultiplier { get; set; } = 1.0F;

    /// <summary>
    /// <para>
    /// Added to direct projectile damage after the damage multiplier is applied. Positive
    /// values increase damage, negative values decrease damage; a negative final value heals
    /// the target instead.
    /// </para>
    /// <para>
    /// 在应用伤害倍率后增加到抛射体直接伤害。正数加伤害，负数减伤害；最终为负数时改为治疗目标。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("damage_delta")]
    public float DamageDelta { get; set; }

    /// <summary>
    /// <para>Overrides the damage category of direct projectile damage.</para>
    /// <para>覆盖抛射体直接伤害的伤害类型。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("damage_type")]
    public DamageType? DamageType { get; set; }

    /// <summary>
    /// <para>
    /// Sticky target flags combined with the projectile's existing flags using bitwise OR.
    /// Leave unset to add nothing.
    /// </para>
    /// <para>
    /// 通过按位或与抛射体现有黏附目标合并的位掩码。未设置时不增加任何目标。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("sticky")]
    public StickyTarget? Sticky { get; set; }

    /// <summary>
    /// <para>Overrides the timed-explosion fuse delay in ticks; zero disables the fuse.</para>
    /// <para>覆盖定时爆炸的引信延迟 Tick 数；为零表示禁用定时引信。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("fuse_delay_ticks")]
    public int? FuseDelayTicks { get; set; }

    /// <summary>
    /// <para>Multiplier applied to the explosion radius.</para>
    /// <para>作用于爆炸半径的倍率。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("explosion_radius_multiplier")]
    public float ExplosionRadiusMultiplier { get; set; } = 1.0F;

    /// <summary>
    /// <para>Multiplier applied to the explosion damage dealt to creatures.</para>
    /// <para>作用于爆炸对生物伤害的倍率。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("explosion_damage_multiplier")]
    public float ExplosionDamageMultiplier { get; set; } = 1.0F;

    /// <summary>
    /// <para>Overrides the damage category of the explosion.</para>
    /// <para>覆盖爆炸的伤害类型。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("explosion_damage_type")]
    public DamageType? ExplosionDamageType { get; set; }

    /// <summary>
    /// <para>Multiplier applied to the explosion damage dealt to tiles.</para>
    /// <para>作用于爆炸对瓦片伤害的倍率。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("explosion_tile_damage_multiplier")]
    public float ExplosionTileDamageMultiplier { get; set; } = 1.0F;

    /// <summary>
    /// <para>Overrides the sound played when the projectile explodes.</para>
    /// <para>覆盖抛射体爆炸时播放的音效。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("explosion_sound")]
    public ResourceRef ExplosionSound { get; set; } = new();

    public override void BeforeRegister(string selfPackId)
    {
        base.BeforeRegister(selfPackId);
        SetRequesterPackId(ExplosionSound, selfPackId);
    }
}

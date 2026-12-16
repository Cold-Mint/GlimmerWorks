using GlimmerWorks.Engine.Attributes;
using GlimmerWorks.Engine.Items;
using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Engine.Mods.Resources.Projectile;

/// <summary>
/// <para>LauncherAbilityItemResource</para>
/// <para>发射器能力物品资源</para>
/// </summary>
[UsedImplicitly]
[DataPackResource("launcher_ability_item")]
public class LauncherAbilityItemResource : AbilityItemResource
{
    public LauncherAbilityItemResource()
    {
        Action = ItemActions.Main;
    }

    /// <summary>
    /// <para>Base projectile resource fired by this ability.</para>
    /// <para>该能力发射的基础抛射体资源。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("projectile")]
    public ResourceRef Projectile { get; set; } = new();

    /// <summary>
    /// <para>
    /// Fixed number of projectiles fired per shot before decoration modifiers. Used when
    /// projectile_count_min and projectile_count_max are not configured.
    /// </para>
    /// <para>
    /// 应用装饰修改前每次射击发射的固定抛射体数量。未配置最小/最大数量时使用。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("projectile_count")]
    public int ProjectileCount { get; set; } = 1;

    /// <summary>
    /// <para>Minimum projectile count per shot in random-count mode.</para>
    /// <para>随机数量模式下每次射击的最小抛射体数量。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("projectile_count_min")]
    public int? ProjectileCountMin { get; set; }

    /// <summary>
    /// <para>Maximum projectile count per shot in random-count mode.</para>
    /// <para>随机数量模式下每次射击的最大抛射体数量。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("projectile_count_max")]
    public int? ProjectileCountMax { get; set; }

    /// <summary>
    /// <para>Total spread angle in degrees before decoration modifiers.</para>
    /// <para>应用装饰修改前围绕瞄准方向的散射总角度（度）。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("spread_angle_degrees")]
    public float SpreadAngleDegrees { get; set; }

    /// <summary>
    /// <para>
    /// Width and height of the rectangular emission area in pixels. Zero width and height
    /// emit from a single point at the offset center.
    /// </para>
    /// <para>
    /// 矩形发射区域的宽高（像素）。宽高都为零时，从偏移中心点发射。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("emission_rect_size")]
    public Vector2DResource EmissionRectSize { get; set; } = new();

    /// <summary>
    /// <para>Offset of the emission rectangle center from the user's collider center, in pixels.</para>
    /// <para>发射矩形中心相对使用者碰撞体中心的偏移（像素）。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("emission_rect_offset")]
    public Vector2DResource EmissionRectOffset { get; set; } = new();

    /// <summary>
    /// <para>
    /// Whether the spawn point is chosen randomly inside the emission rectangle. When false,
    /// or when the rectangle has no area, the rectangle center point is used.
    /// </para>
    /// <para>
    /// 是否在发射矩形内随机选择生成点。为 false 或矩形没有面积时，使用矩形中心点。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("random_emission_point")]
    public bool RandomEmissionPoint { get; set; }

    /// <summary>
    /// <para>
    /// Whether all projectiles travel along parallel directions based on the emission
    /// rectangle center, instead of each projectile aiming at the target point. When false,
    /// projectiles fired from different points converge on the target.
    /// </para>
    /// <para>
    /// 是否让所有抛射体都沿着基于发射矩形中心的平行方向飞行，而不是每发都朝目标点瞄准。
    /// 为 false 时，从不同点发射的抛射体会在目标点交汇。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("parallel_emission")]
    public bool ParallelEmission { get; set; }

    /// <summary>
    /// <para>Maximum random angle deviation in degrees added to each projectile direction.</para>
    /// <para>每发抛射体方向附加的最大随机角度偏差（度）。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("projectile_angle_jitter_degrees")]
    public float ProjectileAngleJitterDegrees { get; set; }

    /// <summary>
    /// <para>Minimum random speed multiplier applied to each projectile.</para>
    /// <para>每发抛射体速度随机倍率的最小值。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("projectile_speed_multiplier_min")]
    public float ProjectileSpeedMultiplierMin { get; set; } = 1.0F;

    /// <summary>
    /// <para>Maximum random speed multiplier applied to each projectile.</para>
    /// <para>每发抛射体速度随机倍率的最大值。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("projectile_speed_multiplier_max")]
    public float ProjectileSpeedMultiplierMax { get; set; } = 1.0F;

    /// <summary>
    /// <para>Minimum random material scale applied to each projectile.</para>
    /// <para>每发抛射体材质缩放倍率的最小值。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("projectile_scale_min")]
    public float ProjectileScaleMin { get; set; } = 1.0F;

    /// <summary>
    /// <para>Maximum random material scale applied to each projectile.</para>
    /// <para>每发抛射体材质缩放倍率的最大值。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("projectile_scale_max")]
    public float ProjectileScaleMax { get; set; } = 1.0F;

    /// <summary>
    /// <para>
    /// Ticks between consecutive projectile spawns in one shot. Zero spawns all at once.
    /// </para>
    /// <para>
    /// 一次射击中相邻抛射体的生成间隔 Tick 数。为零表示同时生成。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("spawn_interval_ticks")]
    public int SpawnIntervalTicks { get; set; }

    public override void BeforeRegister(string selfPackId)
    {
        base.BeforeRegister(selfPackId);
        SetRequesterPackId(Projectile, selfPackId);
    }
}

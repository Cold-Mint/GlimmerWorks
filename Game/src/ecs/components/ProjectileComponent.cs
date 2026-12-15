using GlimmerWorks.Engine;
using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Engine.World.Ecs;

namespace GlimmerWorks.Game.Ecs.Components;

/// <summary>
/// <para>
/// A ranged projectile that damages the first creature it hits and can optionally
/// detonate when it hits a tile, creature, or reaches the end of its range.
/// </para>
/// <para>
/// 一个远程弹丸，命中第一个生物时造成伤害，并可选择在命中瓦片、生物或到达射程终点时爆炸。
/// </para>
/// </summary>
public struct ProjectileComponent : IComponent
{
    public Entity Owner { get; set; }

    /// <summary>
    /// <para>Whether the projectile can damage creatures on the owner's side.</para>
    /// <para>弹丸是否可以伤害射手同阵营的生物。</para>
    /// </summary>
    public bool FriendlyFire { get; set; }

    /// <summary>
    /// <para>Whether the projectile can damage its shooter.</para>
    /// <para>弹丸是否可以伤害发射者自身。</para>
    /// </summary>
    public bool CanDamageSelf { get; set; }

    /// <summary>
    /// <para>Factions the owner belonged to when the projectile was fired.</para>
    /// <para>弹丸发射时，射手所属的阵营。</para>
    /// </summary>
    public ResourceRef[] OwnerFactions { get; set; }

    /// <summary>
    /// <para>Direct damage entries dealt when the projectile hits a creature.</para>
    /// <para>抛射体命中生物时造成的直接伤害条目。</para>
    /// </summary>
    public DamageAmount[] Damages { get; set; }

    /// <summary>
    /// <para>Mining damage dealt when the projectile hits a tile.</para>
    /// <para>抛射体命中瓦片时造成的挖掘伤害。</para>
    /// </summary>
    public float TileDamage { get; set; }

    /// <summary>
    /// <para>Whether the projectile automatically detonates on impact or expiry.</para>
    /// <para>抛射体命中或寿命结束时是否自动引爆。</para>
    /// </summary>
    public bool AutoDetonate { get; set; }

    /// <summary>
    /// <para>Remaining lifetime in simulation ticks.</para>
    /// <para>剩余存在时间，单位为模拟 Tick 数。</para>
    /// </summary>
    public int RemainingTicks { get; set; }

    /// <summary>
    /// <para>Explosion radius in pixels. Zero disables the explosion.</para>
    /// <para>爆炸半径（像素）。为零表示不爆炸。</para>
    /// </summary>
    public float ExplosionRadius { get; set; }

    /// <summary>
    /// <para>Damage dealt to creatures inside the explosion radius.</para>
    /// <para>对爆炸半径内生物造成的伤害。</para>
    /// </summary>
    public float ExplosionDamage { get; set; }

    /// <summary>
    /// <para>Damage category dealt by the explosion to creatures.</para>
    /// <para>爆炸对生物造成的伤害类型。</para>
    /// </summary>
    public DamageType ExplosionDamageType { get; set; }

    /// <summary>
    /// <para>Mining damage dealt to every tile inside the explosion radius.</para>
    /// <para>对爆炸半径内每个瓦片造成的挖掘伤害。</para>
    /// </summary>
    public float ExplosionTileDamage { get; set; }

    /// <summary>
    /// <para>Sound played when the projectile explodes.</para>
    /// <para>弹丸爆炸时播放的音效。</para>
    /// </summary>
    public ResourceRef ExplosionSound { get; set; }

    /// <summary>
    /// <para>Particle effect played when the projectile hits a tile or creature.</para>
    /// <para>弹丸命中瓦片或生物时播放的粒子效果。</para>
    /// </summary>
    public ResourceRef ImpactEffect { get; set; }

    /// <summary>
    /// <para>Light emitted by the projectile while it travels.</para>
    /// <para>弹丸飞行时发出的光照。</para>
    /// </summary>
    public ResolvedLightEmission Light { get; set; }

    /// <summary>
    /// <para>Bitmask of surfaces the projectile sticks to on impact instead of being destroyed.</para>
    /// <para>弹丸命中后可以黏附而不是立刻消失的表面位掩码。</para>
    /// </summary>
    public StickyTarget Sticky { get; set; }

    /// <summary>
    /// <para>
    /// Whether the projectile material rotates so the texture's top edge points along the
    /// projectile's velocity.
    /// </para>
    /// <para>
    /// 弹丸材质是否旋转，使纹理上方朝向弹丸的移动速度方向。
    /// </para>
    /// </summary>
    public bool RotateMaterialToVelocity { get; set; }

    /// <summary>
    /// <para>Timed-explosion delay in simulation ticks before an explosive projectile detonates.</para>
    /// <para>爆炸弹丸定时引爆前的延迟 Tick 数。</para>
    /// </summary>
    public int FuseDelayTicks { get; set; }

    /// <summary>
    /// <para>Remaining timed-explosion time in simulation ticks.</para>
    /// <para>定时爆炸剩余 Tick 数。</para>
    /// </summary>
    public int FuseRemainingTicks { get; set; }

    /// <summary>
    /// <para>Whether the timed explosion is currently counting down.</para>
    /// <para>定时爆炸是否正在倒计时。</para>
    /// </summary>
    public bool FuseStarted { get; set; }

    /// <summary>
    /// <para>Whether the projectile is stuck in place after impact.</para>
    /// <para>弹丸命中后是否已经黏在当前位置。</para>
    /// </summary>
    public bool Stuck { get; set; }
}

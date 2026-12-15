using GlimmerWorks.Engine.Attributes;
using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Engine.Mods.Resources.Projectile;

/// <summary>
/// <para>
/// Complete definition of a projectile fired by projectile abilities. Decoration modules
/// installed in the same composable item modify these attributes at runtime when a shot is
/// composed.
/// </para>
/// <para>
/// 抛射体能力发射的抛射体完整定义。同一可组合物品中安装的装饰模块会在组合射击时于运行时
/// 修改这些属性。
/// </para>
/// </summary>
[UsedImplicitly]
[DataPackResource("projectile")]
public class ProjectileResource : Resource
{
    /// <summary>
    /// <para>Projectile speed, in tiles per second.</para>
    /// <para>抛射体速度，单位为瓦片/秒。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("projectile_speed")]
    public float ProjectileSpeed { get; set; } = 30.0F;

    /// <summary>
    /// <para>Projectile lifetime in simulation ticks.</para>
    /// <para>抛射体存在时间，单位为模拟 Tick 数。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("lifetime_ticks")]
    public int LifetimeTicks { get; set; } = 30;

    /// <summary>
    /// <para>Whether this projectile can damage creatures on the shooter's side.</para>
    /// <para>该抛射体是否可以伤害射手同阵营的生物。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("friendly_fire")]
    public bool FriendlyFire { get; set; } = true;

    /// <summary>
    /// <para>Whether this projectile can damage its shooter.</para>
    /// <para>该抛射体是否可以伤害发射者自身。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("can_damage_self")]
    public bool CanDamageSelf { get; set; }

    /// <summary>
    /// <para>
    /// Whether the projectile material rotates so the texture's top edge points along the
    /// projectile's movement direction.
    /// </para>
    /// <para>
    /// 抛射体材质是否旋转，使纹理上方朝向抛射体的移动方向。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("rotate_material_to_velocity")]
    public bool RotateMaterialToVelocity { get; set; }

    /// <summary>
    /// <para>Base direct damage dealt when the projectile hits a creature.</para>
    /// <para>抛射体命中生物时造成的基础直接伤害。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("damage")]
    public float Damage { get; set; }

    /// <summary>
    /// <para>
    /// Mining damage dealt when the projectile hits a tile. When unset, the projectile uses
    /// its positive direct damage instead.
    /// </para>
    /// <para>
    /// 抛射体命中瓦片时造成的挖掘伤害。未设置时改用其正的直接伤害。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("tile_damage")]
    public float? TileDamage { get; set; }

    /// <summary>
    /// <para>
    /// Whether the projectile automatically detonates when it hits a solid target or expires.
    /// Set false to require an explicit detonation ability.
    /// </para>
    /// <para>
    /// 抛射体命中实体目标或寿命结束时是否自动引爆。设为 false 时需要由引爆能力触发。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("auto_detonate")]
    public bool AutoDetonate { get; set; } = true;

    /// <summary>
    /// <para>Damage category of the base direct damage.</para>
    /// <para>基础直接伤害的伤害类型。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("damage_type")]
    public DamageType DamageType { get; set; } = DamageType.Physical;

    /// <summary>
    /// <para>
    /// Bitmask of surfaces the projectile sticks to on impact instead of disappearing.
    /// Use 1 for walls, 2 for entities, or 3 for both.
    /// </para>
    /// <para>
    /// 抛射体命中后可以黏附而不是消失的表面位掩码。1 表示墙壁，2 表示实体，3 表示两者。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("sticky")]
    public StickyTarget Sticky { get; set; } = StickyTarget.None;

    /// <summary>
    /// <para>Timed-explosion fuse delay in ticks. Zero disables the timed fuse.</para>
    /// <para>定时爆炸的引信延迟 Tick 数。为零表示不启用定时引信。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("fuse_delay_ticks")]
    public int FuseDelayTicks { get; set; }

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
    [TomlPropertyName("explosion_damage_type")]
    public DamageType ExplosionDamageType { get; set; } = DamageType.Physical;

    /// <summary>
    /// <para>Mining damage dealt to every tile inside the explosion radius.</para>
    /// <para>对爆炸半径内每个瓦片造成的挖掘伤害。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("explosion_tile_damage")]
    public float ExplosionTileDamage { get; set; }

    /// <summary>
    /// <para>Sound played when the projectile explodes.</para>
    /// <para>抛射体爆炸时播放的音效。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("explosion_sound")]
    public ResourceRef ExplosionSound { get; set; } = new();

    /// <summary>
    /// <para>Length of the fading trail drawn behind this projectile, in pixels. Zero disables the trail.</para>
    /// <para>绘制在抛射体后方的渐隐拖尾长度（像素）。为零表示不绘制拖尾。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("trail_length_pixels")]
    public float TrailLengthPixels { get; set; }

    /// <summary>
    /// <para>Particle effect played when this projectile hits a tile or creature.</para>
    /// <para>该抛射体命中瓦片或生物时播放的粒子效果。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("impact_effect")]
    public ResourceRef ImpactEffect { get; set; } = new();

    /// <summary>
    /// <para>
    /// Material layers used to draw this projectile, in draw order. Layer textures define
    /// the projectile size, color and light emission.
    /// </para>
    /// <para>
    /// 用于绘制该抛射体的材质图层，按绘制顺序排列。图层纹理决定抛射体的尺寸、颜色与光照。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("material_layers")]
    public List<MaterialLayer> MaterialLayerList { get; set; } = [];

    public override void BeforeRegister(string selfPackId)
    {
        base.BeforeRegister(selfPackId);
        if (!string.IsNullOrEmpty(ExplosionSound.ResourceType) ||
            !string.IsNullOrEmpty(ExplosionSound.ResourceId))
        {
            ExplosionSound.RequesterPackId = selfPackId;
        }

        if (!string.IsNullOrEmpty(ImpactEffect.ResourceType) ||
            !string.IsNullOrEmpty(ImpactEffect.ResourceId))
        {
            ImpactEffect.RequesterPackId = selfPackId;
        }

        foreach (var layer in MaterialLayerList)
        {
            if (!string.IsNullOrEmpty(layer.Material.ResourceType) ||
                !string.IsNullOrEmpty(layer.Material.ResourceId))
            {
                layer.Material.RequesterPackId = selfPackId;
            }
        }
    }
}

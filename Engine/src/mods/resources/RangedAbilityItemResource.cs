using GlimmerWorks.Engine.Attributes;
using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Engine.Mods.Resources;

/// <summary>
/// <para>An ability item that fires a ranged projectile.</para>
/// <para>发射远程弹丸的能力物品。</para>
/// </summary>
[UsedImplicitly]
[DataPackResource("ranged_ability_item")]
public class RangedAbilityItemResource : AbilityItemResource
{
    /// <summary>
    /// <para>Damage dealt by a ranged projectile.</para>
    /// <para>远程弹丸造成的伤害。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("damage")]
    public float Damage { get; set; } = 10.0F;

    /// <summary>
    /// <para>
    /// Whether this weapon's projectiles can damage creatures on the same side as the
    /// shooter. When false, allied creatures are ignored.
    /// </para>
    /// <para>
    /// 该武器的弹丸是否可以伤害射手同阵营的生物。为 false 时会忽略友方生物。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("friendly_fire")]
    public bool FriendlyFire { get; set; } = true;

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

    /// <summary>
    /// <para>Light emitted by the projectile while it travels.</para>
    /// <para>弹丸飞行时发出的光照。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("projectile_light")]
    public LightEmissionDefinition ProjectileLight { get; set; } = new();

    /// <summary>
    /// <para>Projectile speed in pixels per second.</para>
    /// <para>弹丸速度，单位为像素/秒。</para>
    [UsedImplicitly]
    [TomlPropertyName("projectile_speed")]
    public float ProjectileSpeed { get; set; } = 800.0F;

    /// <summary>
    /// <para>Maximum projectile travel distance in tiles.</para>
    /// <para>弹丸最大飞行距离，单位为瓦片。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("range")]
    public float Range { get; set; } = 12.0F;

    /// <summary>
    /// <para>Projectile sprite size in pixels.</para>
    /// <para>弹丸精灵尺寸，单位为像素。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("projectile_size")]
    public float ProjectileSize { get; set; } = 4.0F;

    /// <summary>
    /// <para>Projectile color in hexadecimal form.</para>
    /// <para>弹丸颜色，十六进制格式。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("projectile_color")]
    public string ProjectileColor { get; set; } = "#FFE066";

    /// <summary>
    /// <para>Sound played when this ranged ability fires.</para>
    /// <para>该远程能力开火时播放的音效。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("shoot_sound")]
    public ResourceRef ShootSound { get; set; } = new();

    public override void BeforeRegister(string selfPackId)
    {
        base.BeforeRegister(selfPackId);
        SetRequesterPackId(ShootSound, selfPackId);
        SetRequesterPackId(ExplosionSound, selfPackId);
    }
}

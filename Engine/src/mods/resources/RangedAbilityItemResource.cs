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
    /// <para>Projectile speed in pixels per second.</para>
    /// <para>弹丸速度，单位为像素/秒。</para>
    /// </summary>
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
    }
}

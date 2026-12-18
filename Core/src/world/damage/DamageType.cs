namespace GlimmerWorks.Core.World.Damage;

/// <summary>
/// <para>The damage category used by combat feedback and future damage rules.</para>
/// <para>用于战斗反馈及后续伤害规则的伤害类型。</para>
/// </summary>
public enum DamageType
{
    /// <summary>
    /// <para>Physical damage, shown with red damage text.</para>
    /// <para>物理伤害，使用红色伤害文本。</para>
    /// </summary>
    Physical,

    /// <summary>
    /// <para>Magical damage, shown with blue damage text.</para>
    /// <para>法术伤害，使用蓝色伤害文本。</para>
    /// </summary>
    Magical
}

/// <summary>
/// <para>One typed damage amount carried by a projectile or effect.</para>
/// <para>抛射体或效果携带的一份带类型的伤害数值。</para>
/// </summary>
public readonly record struct DamageAmount(DamageType Type, float Amount);

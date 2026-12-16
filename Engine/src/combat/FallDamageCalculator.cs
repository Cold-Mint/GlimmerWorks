namespace GlimmerWorks.Engine.Combat;

/// <summary>
/// <para>
/// Pure fall-damage calculation. Applying damage to a creature and any audio or visual
/// feedback belongs to the game layer.
/// </para>
/// <para>
/// 纯坠落伤害计算。对生物应用伤害以及音效、视觉反馈由游戏层负责。
/// </para>
/// </summary>
public static class FallDamageCalculator
{
    /// <summary>
    /// <para>Landing speed below which no fall damage is applied, in pixels per second.</para>
    /// <para>低于该落地速度时不受坠落伤害，单位为像素/秒。</para>
    /// </summary>
    public const float SafeLandingSpeed = 480.0F;

    /// <summary>
    /// <para>Damage per pixel/second above the safe landing speed, before the multiplier.</para>
    /// <para>超过安全落地速度后，每像素/秒造成的伤害，应用倍率前。</para>
    /// </summary>
    public const float DamagePerSpeed = 0.1F;

    /// <summary>
    /// <para>Compute fall damage from impact speed and the creature's fall-damage multiplier.</para>
    /// <para>根据撞击速度与生物的坠落伤害倍率计算坠落伤害。</para>
    /// </summary>
    public static float ComputeDamage(float impactSpeed, float fallDamageMultiplier)
    {
        if (fallDamageMultiplier <= 0.0F || impactSpeed <= SafeLandingSpeed)
        {
            return 0.0F;
        }

        return (impactSpeed - SafeLandingSpeed) * DamagePerSpeed * fallDamageMultiplier;
    }
}

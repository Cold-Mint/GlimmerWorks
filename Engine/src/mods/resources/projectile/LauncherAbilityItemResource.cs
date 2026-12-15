using GlimmerWorks.Engine.Attributes;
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
    /// <summary>
    /// <para>Base projectile resource fired by this ability.</para>
    /// <para>该能力发射的基础抛射体资源。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("projectile")]
    public ResourceRef Projectile { get; set; } = new();

    /// <summary>
    /// <para>Number of projectiles fired per shot before decoration modifiers.</para>
    /// <para>应用装饰修改前每次射击发射的抛射体数量。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("projectile_count")]
    public int ProjectileCount { get; set; } = 1;

    /// <summary>
    /// <para>Total spread angle in degrees before decoration modifiers.</para>
    /// <para>应用装饰修改前围绕瞄准方向的散射总角度（度）。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("spread_angle_degrees")]
    public float SpreadAngleDegrees { get; set; }

    public override void BeforeRegister(string selfPackId)
    {
        base.BeforeRegister(selfPackId);
        SetRequesterPackId(Projectile, selfPackId);
    }
}

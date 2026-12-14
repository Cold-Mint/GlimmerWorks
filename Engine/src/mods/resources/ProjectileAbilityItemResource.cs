using GlimmerWorks.Engine.Attributes;
using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Engine.Mods.Resources;

/// <summary>
/// <para>An ability item that fires a projectile.</para>
/// <para>发射抛射体的能力物品。</para>
/// </summary>
[UsedImplicitly]
[DataPackResource("projectile_ability_item")]
public class ProjectileAbilityItemResource : AbilityItemResource
{
    /// <summary>
    /// <para>Base projectile resource fired by this ability.</para>
    /// <para>该能力发射的基础抛射体资源。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("projectile")]
    public ResourceRef Projectile { get; set; } = new();

    public override void BeforeRegister(string selfPackId)
    {
        base.BeforeRegister(selfPackId);
        SetRequesterPackId(Projectile, selfPackId);
    }
}

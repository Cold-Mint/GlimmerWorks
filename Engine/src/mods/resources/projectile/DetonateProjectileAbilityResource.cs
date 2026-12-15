using GlimmerWorks.Engine.Attributes;
using GlimmerWorks.Engine.Items;
using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Engine.Mods.Resources.Projectile;

/// <summary>
/// <para>
/// Ability item that detonates stuck projectiles belonging to the user.
/// </para>
/// <para>
/// 引爆属于使用者的已黏附抛射体的能力物品。
/// </para>
/// </summary>
[UsedImplicitly]
[DataPackResource("detonate_projectile_ability_item")]
public class DetonateProjectileAbilityResource : AbilityItemResource
{
    /// <summary>
    /// <para>Item action that triggers this ability.</para>
    /// <para>触发该能力的物品操作。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("action")]
    public ItemActions Action { get; set; } = ItemActions.Secondary;

    /// <summary>
    /// <para>Whether only projectiles marked as stuck can be detonated.</para>
    /// <para>是否只能引爆标记为已黏附的抛射体。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("require_stuck")]
    public bool RequireStuck { get; set; } = true;

    /// <summary>
    /// <para>Whether only projectiles owned by the user can be detonated.</para>
    /// <para>是否只能引爆属于使用者的抛射体。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("only_owner")]
    public bool OnlyOwner { get; set; } = true;

    /// <summary>
    /// <para>
    /// Maximum detonation distance from the user in tiles. Values less than or equal to
    /// zero mean unlimited range.
    /// </para>
    /// <para>
    /// 距离使用者最远的引爆距离（瓦片）。小于等于零表示不限距离。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("max_range_tiles")]
    public float MaxRangeTiles { get; set; }
}

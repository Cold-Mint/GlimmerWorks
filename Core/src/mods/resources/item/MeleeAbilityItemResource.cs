using GlimmerWorks.Core.Attributes;
using GlimmerWorks.Core.Items;
using GlimmerWorks.Core.Mods.Resources.Item;
using JetBrains.Annotations;
using Tomlyn.Serialization;
using GlimmerWorks.Core.World.Damage;
using GlimmerWorks.Core.Mods.Resources.Visual;

namespace GlimmerWorks.Core.Mods.Resources.Item;

/// <summary>
/// <para>An ability item that damages creatures inside an offset rectangle.</para>
/// <para>对偏移矩形范围内的生物造成伤害的能力物品。</para>
/// </summary>
[UsedImplicitly]
[DataPackResource("melee_ability_item")]
public class MeleeAbilityItemResource : AbilityItemResource
{
    public MeleeAbilityItemResource()
    {
        Action = ItemActions.Main;
    }

    /// <summary>
    /// <para>Damage dealt to every creature inside the hitbox.</para>
    /// <para>对命中矩形内每个生物造成的伤害。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("damage")]
    public float Damage { get; set; } = 10.0F;

    /// <summary>
    /// <para>Damage category applied by this melee ability.</para>
    /// <para>该近战能力造成的伤害类型。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("damage_type")]
    public DamageType DamageType { get; set; } = DamageType.Physical;

    /// <summary>
    /// <para>
    /// Whether this weapon can damage creatures on the same side as the user.
    /// When false, allied creatures are ignored.
    /// </para>
    /// <para>
    /// 该武器是否可以伤害使用者同阵营的生物。为 false 时会忽略友方生物。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("friendly_fire")]
    public bool FriendlyFire { get; set; } = true;

    /// <summary>
    /// <para>Hitbox width and height in pixels.</para>
    /// <para>命中矩形的宽高（像素）。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("hitbox_size")]
    public Vector2DResource HitboxSize { get; set; } = new() { X = 28.0F, Y = 24.0F };

    /// <summary>
    /// <para>
    /// Hitbox offset from the user's center in pixels. The X offset is mirrored according
    /// to the side the cursor is on.
    /// </para>
    /// <para>
    /// 命中矩形相对使用者中心的偏移（像素）。X 偏移会根据鼠标所在方向镜像。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("hitbox_offset")]
    public Vector2DResource HitboxOffset { get; set; } = new() { X = 18.0F, Y = 0.0F };

    /// <summary>
    /// <para>
    /// Whether the hitbox rotates around the user to follow the cursor direction.
    /// When false, the hitbox stays axis-aligned and only mirrors horizontally.
    /// </para>
    /// <para>
    /// 命中矩形是否围绕使用者旋转以朝向鼠标方向。为 false 时保持轴对齐，仅水平镜像。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("rotate_to_cursor")]
    public bool RotateToCursor { get; set; }
}

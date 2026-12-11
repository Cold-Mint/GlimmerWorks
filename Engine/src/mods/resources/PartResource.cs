using GlimmerWorks.Engine.Attributes;
using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Engine.Mods.Resources;

/// <summary>
/// <para>
/// A reusable body part that can be installed into a creature slot. A part may contain its
/// own slots, so limbs can be nested, for example a leg with a foot slot.
/// </para>
/// <para>
/// 可安装到生物插槽上的可复用身体部件。部件自身也可以带插槽，从而支持嵌套，
/// 例如腿上的脚部插槽。
/// </para>
/// </summary>
[UsedImplicitly]
[DataPackResource("part")]
public class PartResource : Resource
{
    /// <summary>
    /// <para>Tags used by slot matching, for example <c>arm</c>, <c>leg</c> or <c>head</c>.</para>
    /// <para>用于插槽匹配的标签，例如 <c>arm</c>、<c>leg</c> 或 <c>head</c>。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("tags")]
    public List<string> Tags { get; set; } = [];

    /// <summary>
    /// <para>Offset applied on top of the slot position, in pixels.</para>
    /// <para>在插槽位置基础上额外应用的偏移，单位为像素。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("offset_x")]
    public float OffsetX { get; set; }

    [UsedImplicitly]
    [TomlPropertyName("offset_y")]
    public float OffsetY { get; set; }

    /// <summary>
    /// <para>Hitbox width in pixels.</para>
    /// <para>碰撞体宽度，单位为像素。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("width")]
    public float Width { get; set; } = 12.0F;

    [UsedImplicitly]
    [TomlPropertyName("height")]
    public float Height { get; set; } = 12.0F;

    /// <summary>
    /// <para>Sprite width in pixels. Falls back to the hitbox width when not positive.</para>
    /// <para>精灵宽度，单位为像素。不为正时回退到碰撞体宽度。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("sprite_width")]
    public float SpriteWidth { get; set; }

    [UsedImplicitly]
    [TomlPropertyName("sprite_height")]
    public float SpriteHeight { get; set; }

    /// <summary>
    /// <para>Sprite color in hexadecimal form, for example <c>#58B4FF</c>.</para>
    /// <para>精灵颜色，十六进制格式，例如 <c>#58B4FF</c>。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("sprite_color")]
    public string SpriteColor { get; set; } = "#FFFFFF";

    [UsedImplicitly]
    [TomlPropertyName("sprite_z_order")]
    public int SpriteZOrder { get; set; } = 10;

    [UsedImplicitly]
    [TomlPropertyName("max_health")]
    public float MaxHealth { get; set; } = 10.0F;

    [UsedImplicitly]
    [TomlPropertyName("vital")]
    public bool Vital { get; set; }

    /// <summary>
    /// <para>Hit priority. Higher priority parts are selected first when rectangles overlap.</para>
    /// <para>命中优先级。矩形重叠时优先选择数值更高的部件。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("priority")]
    public int Priority { get; set; }

    /// <summary>
    /// <para>Item dropped when this part is destroyed or removed.</para>
    /// <para>该部件被摧毁或拆除时掉落的物品。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("drop_item")]
    public ResourceRef DropItem { get; set; } = new();

    /// <summary>
    /// <para>Optional material used to draw this part.</para>
    /// <para>绘制该部件时使用的可选材质。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("material")]
    public ResourceRef? Material { get; set; }

    /// <summary>
    /// <para>Slots provided by this part. Slots may be empty or equip another part.</para>
    /// <para>该部件提供的插槽。插槽可以为空，也可以装配另一个部件。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("slots")]
    public List<PartSlotResource> Slots { get; set; } = [];

    public Color GetSpriteColor()
    {
        return ParseColor(SpriteColor, new Color(255, 255, 255, 255));
    }

    /// <summary>
    /// <para>Parse a hexadecimal color, falling back when the value is invalid.</para>
    /// <para>解析十六进制颜色，无效时返回回退值。</para>
    /// </summary>
    public static Color ParseColor(string? value, Color fallback)
    {
        value = value?.Trim();
        if (string.IsNullOrEmpty(value))
        {
            return fallback;
        }

        value = value.TrimStart('#');
        if (value.Length is not (6 or 8) ||
            !uint.TryParse(value, System.Globalization.NumberStyles.HexNumber, null, out var packed))
        {
            return fallback;
        }

        if (value.Length == 6)
        {
            return new Color(
                (int)((packed >> 16) & 0xFF),
                (int)((packed >> 8) & 0xFF),
                (int)(packed & 0xFF));
        }

        return new Color(
            (int)((packed >> 24) & 0xFF),
            (int)((packed >> 16) & 0xFF),
            (int)((packed >> 8) & 0xFF),
            (int)(packed & 0xFF));
    }

    public override void BeforeRegister(string selfPackId)
    {
        base.BeforeRegister(selfPackId);
        SetRequesterPackId(DropItem, selfPackId);
        if (Material != null)
        {
            SetRequesterPackId(Material, selfPackId);
        }

        foreach (var slot in Slots)
        {
            SetRequesterPackId(slot.Equipped, selfPackId);
        }
    }

    private static void SetRequesterPackId(ResourceRef resourceRef, string selfPackId)
    {
        if (!string.IsNullOrEmpty(resourceRef.ResourceType) || !string.IsNullOrEmpty(resourceRef.ResourceId))
        {
            resourceRef.RequesterPackId = selfPackId;
        }
    }
}

/// <summary>
/// <para>
/// A slot on a body part. The slot position is an anchor on the owner rectangle plus a local
/// offset. Only parts matching one of <see cref="Accepts"/> may be installed.
/// </para>
/// <para>
/// 身体部件上的插槽。插槽位置由拥有者矩形上的锚点加局部偏移决定，
/// 只有匹配 <see cref="Accepts"/> 的部件才能安装。
/// </para>
/// </summary>
[UsedImplicitly]
public class PartSlotResource
{
    /// <summary>
    /// <para>Stable slot identifier, unique inside the owning part.</para>
    /// <para>稳定的插槽标识，在拥有者部件内唯一。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("id")]
    public string Id { get; set; } = "slot";

    /// <summary>
    /// <para>
    /// Anchor on the owner rectangle: <c>center</c>, <c>top</c>, <c>bottom</c>, <c>left</c>,
    /// <c>right</c>, <c>top_left</c>, <c>top_right</c>, <c>bottom_left</c> or <c>bottom_right</c>.
    /// </para>
    /// <para>
    /// 拥有者矩形上的锚点：<c>center</c>、<c>top</c>、<c>bottom</c>、<c>left</c>、
    /// <c>right</c>、<c>top_left</c>、<c>top_right</c>、<c>bottom_left</c> 或 <c>bottom_right</c>。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("anchor")]
    public string Anchor { get; set; } = "center";

    /// <summary>
    /// <para>Offset from the anchor point, in pixels.</para>
    /// <para>相对锚点的偏移，单位为像素。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("offset_x")]
    public float OffsetX { get; set; }

    [UsedImplicitly]
    [TomlPropertyName("offset_y")]
    public float OffsetY { get; set; }

    /// <summary>
    /// <para>Tags accepted by this slot. An empty list accepts any part.</para>
    /// <para>该插槽接受的标签。空列表表示接受任意部件。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("accepts")]
    public List<string> Accepts { get; set; } = [];

    /// <summary>
    /// <para>Part installed into this slot by default. Empty slots can be filled at runtime.</para>
    /// <para>默认安装到该插槽的部件。空插槽可以在运行时装配。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("equipped")]
    public ResourceRef Equipped { get; set; } = new();

    public bool AcceptsPart(PartResource part)
    {
        if (Accepts.Count == 0)
        {
            return true;
        }

        foreach (var accepted in Accepts)
        {
            var expected = accepted?.Trim();
            if (string.IsNullOrEmpty(expected))
            {
                continue;
            }

            if (expected == "*")
            {
                return true;
            }

            if (string.Equals(expected, part.ResourceId, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            foreach (var tag in part.Tags)
            {
                if (string.Equals(expected, tag?.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
        }

        return false;
    }
}

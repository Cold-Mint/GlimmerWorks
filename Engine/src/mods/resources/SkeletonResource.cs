using GlimmerWorks.Engine.Attributes;
using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Engine.Mods.Resources;

/// <summary>
/// <para>
/// A data-driven skeleton used to draw a rectangular creature. The skeleton itself has a
/// root offset and a set of named slots; slots can hold materials for future vanity items.
/// </para>
/// <para>
/// 用于绘制矩形生物的数据驱动骨架。骨架本身有根偏移和一组命名插槽；插槽可以放置材质，
/// 供未来的时装物品使用。
/// </para>
/// </summary>
[UsedImplicitly]
[DataPackResource("skeleton")]
public class SkeletonResource : Resource
{
    /// <summary>
    /// <para>Root offset applied to every slot, in pixels.</para>
    /// <para>应用到所有插槽的根偏移，单位为像素。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("offset_x")]
    public float OffsetX { get; set; }

    [UsedImplicitly]
    [TomlPropertyName("offset_y")]
    public float OffsetY { get; set; }

    /// <summary>
    /// <para>The named draw slots of this skeleton.</para>
    /// <para>该骨架的命名绘制插槽。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("slots")]
    public List<SkeletonSlotResource> Slots { get; set; } = [];

    public override void BeforeRegister(string selfPackId)
    {
        base.BeforeRegister(selfPackId);
        foreach (var slot in Slots)
        {
            if (!string.IsNullOrEmpty(slot.Material.ResourceType) ||
                !string.IsNullOrEmpty(slot.Material.ResourceId))
            {
                slot.Material.RequesterPackId = selfPackId;
            }
        }
    }
}

/// <summary>
/// <para>One named slot on a skeleton.</para>
/// <para>骨架上的一个命名插槽。</para>
/// </summary>
[UsedImplicitly]
public class SkeletonSlotResource
{
    /// <summary>
    /// <para>Stable slot identifier, for example <c>hat</c>, <c>body</c> or <c>cape</c>.</para>
    /// <para>稳定的插槽标识，例如 <c>hat</c>、<c>body</c> 或 <c>cape</c>。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("id")]
    public string Id { get; set; } = "slot";

    /// <summary>
    /// <para>Offset from the skeleton root, in pixels.</para>
    /// <para>相对骨架根的偏移，单位为像素。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("offset_x")]
    public float OffsetX { get; set; }

    [UsedImplicitly]
    [TomlPropertyName("offset_y")]
    public float OffsetY { get; set; }

    /// <summary>
    /// <para>Sprite width in pixels. Falls back to the entity sprite width when not positive.</para>
    /// <para>精灵宽度，单位为像素。不为正时回退到实体精灵宽度。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("sprite_width")]
    public float SpriteWidth { get; set; }

    [UsedImplicitly]
    [TomlPropertyName("sprite_height")]
    public float SpriteHeight { get; set; }

    /// <summary>
    /// <para>Sprite color in hexadecimal form. Empty inherits the entity sprite color.</para>
    /// <para>精灵颜色，十六进制格式。为空时继承实体精灵颜色。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("sprite_color")]
    public string SpriteColor { get; set; } = string.Empty;

    /// <summary>
    /// <para>Sprite draw order. Smaller values are drawn first.</para>
    /// <para>精灵绘制顺序，数值越小越先绘制。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("sprite_z_order")]
    public int SpriteZOrder { get; set; } = 10;

    /// <summary>
    /// <para>Default material for this slot. Empty means a solid-color sprite.</para>
    /// <para>该插槽的默认材质。为空表示使用纯色精灵。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("material")]
    public ResourceRef Material { get; set; } = new();

    /// <summary>
    /// <para>
    /// Material or item tags accepted by this slot. Empty accepts anything. This is used by
    /// future vanity items, for example a hat slot accepting the <c>hat</c> tag.
    /// </para>
    /// <para>
    /// 该插槽接受的材质或物品标签。空表示接受任意内容。未来的时装物品使用它，例如
    /// 帽子插槽接受 <c>hat</c> 标签。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("accepts")]
    public List<string> Accepts { get; set; } = [];
}

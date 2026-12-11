using GlimmerWorks.Engine.Attributes;
using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Engine.Mods.Resources;

/// <summary>
/// <para>
/// Shared data for creatures and the player. The player uses the same resource as any other
/// creature, but additionally receives a player controller component at runtime.
/// </para>
/// <para>
/// 生物和玩家共用的数据资源。玩家与其他生物使用同一种资源，但运行时额外获得玩家控制器组件。
/// </para>
/// </summary>
[UsedImplicitly]
[DataPackResource("entity")]
public class EntityResource : Resource
{
    /// <summary>
    /// <para>
    /// Controller type. Use <c>player</c> for the player entity and <c>none</c> for a
    /// data-driven creature without a built-in controller.
    /// </para>
    /// <para>
    /// 控制器类型。玩家实体使用 <c>player</c>，没有内置控制器的数据生物使用 <c>none</c>。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("controller")]
    public string Controller { get; set; } = "none";

    /// <summary>
    /// <para>Maximum health.</para>
    /// <para>最大生命值。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("max_health")]
    public float MaxHealth { get; set; } = 100.0F;

    /// <summary>
    /// <para>Horizontal movement speed in pixels per second.</para>
    /// <para>水平移动速度，单位为像素/秒。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("move_speed")]
    public float MoveSpeed { get; set; } = 220.0F;

    /// <summary>
    /// <para>Jump speed in pixels per second.</para>
    /// <para>跳跃速度，单位为像素/秒。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("jump_speed")]
    public float JumpSpeed { get; set; } = 430.0F;

    /// <summary>
    /// <para>Gravity acceleration in pixels per second squared.</para>
    /// <para>重力加速度，单位为像素/秒²。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("gravity")]
    public float Gravity { get; set; } = 1200.0F;

    /// <summary>
    /// <para>Maximum falling speed in pixels per second.</para>
    /// <para>最大下落速度，单位为像素/秒。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("max_fall_speed")]
    public float MaxFallSpeed { get; set; } = 900.0F;

    /// <summary>
    /// <para>Collision body size in pixels.</para>
    /// <para>碰撞体尺寸，单位为像素。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("body_size")]
    public Vector2DResource BodySize { get; set; } = new() { X = 12.0F, Y = 28.0F };

    /// <summary>
    /// <para>Sprite size in pixels. Falls back to the body size when either axis is not positive.</para>
    /// <para>精灵尺寸，单位为像素。任一轴不为正时回退到碰撞体尺寸。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("sprite_size")]
    public Vector2DResource SpriteSize { get; set; } = new() { X = 12.0F, Y = 28.0F };

    /// <summary>
    /// <para>Sprite draw order. Smaller values are drawn first.</para>
    /// <para>精灵绘制顺序，数值越小越先绘制。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("sprite_z_order")]
    public int SpriteZOrder { get; set; } = 10;

    /// <summary>
    /// <para>Sprite color in hexadecimal form, for example <c>#58B4FF</c>.</para>
    /// <para>精灵颜色，十六进制格式，例如 <c>#58B4FF</c>。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("sprite_color")]
    public string SpriteColor { get; set; } = "#FFFFFF";

    /// <summary>
    /// <para>Whether this entity may be chosen by the test creature spawner.</para>
    /// <para>该实体是否可以被测试生物生成器选中。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("spawnable")]
    public bool Spawnable { get; set; } = true;

    /// <summary>
    /// <para>Sound played when this creature is hit.</para>
    /// <para>该生物被击中时播放的音效。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("hurt_sound")]
    public ResourceRef HurtSound { get; set; } = new();

    /// <summary>
    /// <para>Sound played when this creature dies.</para>
    /// <para>该生物死亡时播放的音效。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("death_sound")]
    public ResourceRef DeathSound { get; set; } = new();

    /// <summary>
    /// <para>
    /// Rectangular body parts. When empty, the whole body is treated as one part.
    /// </para>
    /// <para>
    /// 矩形身体组件。为空时整个身体视为一个组件。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("parts")]
    public List<EntityPartResource> Parts { get; set; } = [];

    /// <summary>
    /// <para>Whether this entity is controlled by the player controller.</para>
    /// <para>该实体是否由玩家控制器控制。</para>
    /// </summary>
    public bool IsPlayerController =>
        string.Equals(Controller?.Trim(), "player", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// <para>Parse the sprite color. Invalid values fall back to white.</para>
    /// <para>解析精灵颜色。无效值回退为白色。</para>
    /// </summary>
    public Color GetSpriteColor()
    {
        return PartResource.ParseColor(SpriteColor, new Color(255, 255, 255, 255));
    }

    public override void BeforeRegister(string selfPackId)
    {
        base.BeforeRegister(selfPackId);
        foreach (var part in Parts)
        {
            SetRequesterPackId(part.Item, selfPackId);
            if (part.Material != null)
            {
                SetRequesterPackId(part.Material, selfPackId);
            }

            foreach (var slot in part.Slots)
            {
                SetRequesterPackId(slot.Equipped, selfPackId);
            }
        }

        SetRequesterPackId(HurtSound, selfPackId);
        SetRequesterPackId(DeathSound, selfPackId);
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
/// <para>One rectangular body part of an entity.</para>
/// <para>实体的一个矩形身体组件。</para>
/// </summary>
[UsedImplicitly]
public class EntityPartResource
{
    /// <summary>
    /// <para>Stable part identifier, such as head, body, arm_left or leg_right.</para>
    /// <para>稳定的组件标识，例如 head、body、arm_left、leg_right。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("id")]
    public string Id { get; set; } = "body";

    /// <summary>
    /// <para>Optional item associated with this part. It is dropped when the part is destroyed.</para>
    /// <para>该组件关联的可选物品。部件被摧毁时会掉落该物品。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("item")]
    public ResourceRef Item { get; set; } = new();

    /// <summary>
    /// <para>Tags used by slot matching, for example <c>arm</c>, <c>leg</c> or <c>head</c>.</para>
    /// <para>用于插槽匹配的标签，例如 <c>arm</c>、<c>leg</c> 或 <c>head</c>。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("tags")]
    public List<string> Tags { get; set; } = [];

    /// <summary>
    /// <para>Parent part id when this part is installed into a slot of another part.</para>
    /// <para>当该部件安装到另一个部件的插槽时，父部件的 id。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("parent")]
    public string Parent { get; set; } = string.Empty;

    /// <summary>
    /// <para>Slot id on the parent part. Required when <see cref="Parent"/> is set.</para>
    /// <para>父部件上的插槽 id。<see cref="Parent"/> 非空时必填。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("slot")]
    public string Slot { get; set; } = string.Empty;

    /// <summary>
    /// <para>Slots provided by this part. Slots may be empty or equip another part.</para>
    /// <para>该部件提供的插槽。插槽可以为空，也可以装配另一个部件。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("slots")]
    public List<PartSlotResource> Slots { get; set; } = [];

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
    /// <para>Sprite color in hexadecimal form. Empty inherits the owning entity color.</para>
    /// <para>精灵颜色，十六进制格式。为空时继承所属实体的颜色。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("sprite_color")]
    public string SpriteColor { get; set; } = string.Empty;

    /// <summary>
    /// <para>Sprite draw order. When omitted, the owning entity order is used.</para>
    /// <para>精灵绘制顺序。省略时使用所属实体的顺序。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("sprite_z_order")]
    public int? SpriteZOrder { get; set; }

    /// <summary>
    /// <para>Optional material used to draw this part.</para>
    /// <para>绘制该部件时使用的可选材质。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("material")]
    public ResourceRef? Material { get; set; }

    public bool HasParent => !string.IsNullOrWhiteSpace(Parent);

    /// <summary>
    /// <para>Part center offset from the creature center, in pixels.</para>
    /// <para>组件中心相对生物中心的偏移，单位为像素。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("offset_x")]
    public float OffsetX { get; set; }

    [UsedImplicitly]
    [TomlPropertyName("offset_y")]
    public float OffsetY { get; set; }

    /// <summary>
    /// <para>Part rectangle width in pixels.</para>
    /// <para>组件矩形宽度，单位为像素。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("width")]
    public float Width { get; set; } = 12.0F;

    /// <summary>
    /// <para>Part rectangle height in pixels.</para>
    /// <para>组件矩形高度，单位为像素。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("height")]
    public float Height { get; set; } = 12.0F;

    /// <summary>
    /// <para>Maximum health of this part.</para>
    /// <para>该组件的最大生命值。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("max_health")]
    public float MaxHealth { get; set; } = 10.0F;

    /// <summary>
    /// <para>Whether destroying this part can kill the creature.</para>
    /// <para>摧毁该组件是否可能导致生物死亡。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("vital")]
    public bool Vital { get; set; }

    /// <summary>
    /// <para>Hit priority. Higher priority parts are selected first when rectangles overlap.</para>
    /// <para>命中优先级。矩形重叠时优先选择数值更高的组件。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("priority")]
    public int Priority { get; set; }
}

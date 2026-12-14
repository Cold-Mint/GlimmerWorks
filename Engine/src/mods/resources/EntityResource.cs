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
    /// <para>Maximum hunger. Set to 0 to disable hunger for this creature.</para>
    /// <para>最大饥饿度。设为 0 表示该生物不启用饥饿。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("max_hunger")]
    public float MaxHunger { get; set; } = 100.0F;

    /// <summary>
    /// <para>Hunger points lost per second while the creature is moving.</para>
    /// <para>生物移动时每秒损失的饥饿度。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("hunger_drain_per_second")]
    public float HungerDrainPerSecond { get; set; } = 1.0F;

    /// <summary>
    /// <para>Health lost per second while hunger is zero.</para>
    /// <para>饥饿度为零时每秒损失的生命值。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("starvation_damage_per_second")]
    public float StarvationDamagePerSecond { get; set; } = 1.0F;

    /// <summary>
    /// <para>Maximum magic. Set to 0 to disable magic for this creature.</para>
    /// <para>最大法术值。设为 0 表示该生物不启用法术。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("max_magic")]
    public float MaxMagic { get; set; } = 100.0F;

    /// <summary>
    /// <para>Magic restored per second.</para>
    /// <para>每秒恢复的法术值。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("magic_regen_per_second")]
    public float MagicRegenPerSecond { get; set; } = 2.0F;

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
    /// <para>Loot table rolled when this creature dies.</para>
    /// <para>该生物死亡时使用的战利品表。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("loot_table")]
    public ResourceRef LootTable { get; set; } = new();

    /// <summary>
    /// <para>Skeleton used to draw this entity. Empty means a single rectangular sprite.</para>
    /// <para>用于绘制该实体的骨架。为空时使用单个矩形精灵。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("skeleton")]
    public ResourceRef Skeleton { get; set; } = new();

    /// <summary>
    /// <para>Skeletal animation used by this entity. Empty means no animation.</para>
    /// <para>该实体使用的骨骼动画。为空表示不播放动画。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("skeletal_animation")]
    public ResourceRef SkeletalAnimation { get; set; } = new();

    /// <summary>
    /// <para>Inline light emission for this entity. When omitted, the entity inherits its material light.</para>
    /// <para>该实体的内联光照。省略时继承其材质光照。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("light")]
    public LightEmissionDefinition Light { get; set; } = new();

    /// <summary>
    /// <para>Optional reference to a reusable light asset in an assets pack.</para>
    /// <para>可选：引用资产包中的可复用 light 资产。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("light_ref")]
    public ResourceRef LightRef { get; set; } = new();

    /// <summary>
    /// <para>
    /// Item used when this creature has no held item, or when the held item does not handle
    /// the use action. The player uses this to punch or mine with bare hands.
    /// </para>
    /// <para>
    /// 生物没有手持物品，或手持物品未处理本次使用时采用的物品。玩家用它在空手时进行
    /// 徒手挖掘。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("empty_use_item")]
    public ResourceRef EmptyUseItem { get; set; } = new();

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
        return ColorParser.Parse(SpriteColor, new Color(255, 255, 255, 255));
    }

    public override void BeforeRegister(string selfPackId)
    {
        base.BeforeRegister(selfPackId);
        SetRequesterPackId(Skeleton, selfPackId);
        SetRequesterPackId(SkeletalAnimation, selfPackId);
        SetRequesterPackId(HurtSound, selfPackId);
        SetRequesterPackId(DeathSound, selfPackId);
        SetRequesterPackId(LootTable, selfPackId);
        SetRequesterPackId(EmptyUseItem, selfPackId);
        if (!string.IsNullOrEmpty(LightRef.ResourceType) || !string.IsNullOrEmpty(LightRef.ResourceId))
        {
            LightRef.RequesterPackId = selfPackId;
            if (string.IsNullOrEmpty(LightRef.ResourceType))
            {
                LightRef.ResourceType = ResourceType.Light;
            }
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

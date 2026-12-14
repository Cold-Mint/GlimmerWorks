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
    /// <para>
    /// Multiplier applied to landing fall damage. 0 makes this entity immune to fall
    /// damage, 1.0 takes normal damage, and 2.0 takes double damage.
    /// </para>
    /// <para>
    /// 坠落伤害倍率。0 表示该生物不受坠落伤害，1.0 表示正常伤害，2.0 表示双倍伤害。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("fall_damage_multiplier")]
    public float FallDamageMultiplier { get; set; } = 1.0F;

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
    /// <para>Whether spawn rules may create this entity automatically.</para>
    /// <para>生成规则是否允许自动生成该实体。</para>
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
    /// <para>
    /// Optional item held by an AI creature. The generic AI can use any item resource here:
    /// guns, melee weapons, magic items, tools and so on.
    /// </para>
    /// <para>
    /// AI 生物持有的可选物品。通用 AI 可以使用任意物品资源：枪械、近战武器、魔法物品、工具等。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("held_item")]
    public ResourceRef HeldItem { get; set; } = new();

    /// <summary>
    /// <para>
    /// Action used for the held item. <c>main</c> is the default; use <c>secondary</c>
    /// for items such as food that only respond to the secondary action.
    /// </para>
    /// <para>
    /// 持有物品使用的操作。<c>main</c> 为默认值；食物等只响应次要操作的物品可使用 <c>secondary</c>。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("held_item_action")]
    public string HeldItemAction { get; set; } = "main";

    /// <summary>
    /// <para>
    /// Factions this entity belongs to. An entity may belong to several factions, and
    /// faction resources define how those factions treat each other.
    /// </para>
    /// <para>
    /// 该实体所属的阵营。一个实体可以属于多个阵营，阵营资源定义这些阵营之间的关系。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("factions")]
    public List<ResourceRef> Factions { get; set; } = [];

    /// <summary>
    /// <para>
    /// Optional data-driven AI settings. Disabled by default, so existing entities keep
    /// their current behaviour unless the data pack opts in.
    /// </para>
    /// <para>
    /// 可选的数据驱动 AI 配置。默认关闭，因此现有生物会保持当前行为，除非数据包主动启用。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("ai")]
    public CreatureAiResource Ai { get; set; } = new();

    /// <summary>
    /// <para>
    /// Optional time-of-day damage. While the world time is inside the configured window,
    /// the creature continuously loses health. This is useful for creatures that should
    /// not survive sunrise or sunset.
    /// </para>
    /// <para>
    /// 可选的时间段伤害。世界时间位于配置窗口内时，生物会持续损失生命值。适用于不该在
    /// 日出或日落之后继续存活的生物。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("time_damage")]
    public CreatureTimeDamageResource TimeDamage { get; set; } = new();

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
        SetRequesterPackId(HeldItem, selfPackId);
        foreach (var faction in Factions)
        {
            if (string.IsNullOrEmpty(faction.ResourceType) &&
                !string.IsNullOrEmpty(faction.ResourceId))
            {
                faction.ResourceType = "faction";
            }

            SetRequesterPackId(faction, selfPackId);
        }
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

/// <summary>
/// <para>
/// Data-driven hostile creature behaviour. The runtime AI reads these values, so a data pack
/// can create a new chasing creature without adding another C# system.
/// </para>
/// <para>
/// 数据驱动的敌对生物行为。运行时 AI 会读取这些值，因此数据包可以在不新增 C# 系统的情况下
/// 创建新的追击型生物。
/// </para>
/// </summary>
[UsedImplicitly]
public sealed class CreatureAiResource
{
    /// <summary>
    /// <para>Whether the data-driven AI is enabled for this entity.</para>
    /// <para>该实体是否启用了数据驱动 AI。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("enabled")]
    public bool Enabled { get; set; }

    /// <summary>
    /// <para>Distance in tiles at which the creature notices the player.</para>
    /// <para>生物发现玩家的距离（瓦片）。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("target_range_tiles")]
    public float TargetRangeTiles { get; set; } = 10.0F;

    /// <summary>
    /// <para>
    /// Whether the creature can select and chase a target without a clear line of sight.
    /// When false, blocking tiles prevent the creature from noticing or attacking the player.
    /// </para>
    /// <para>
    /// 生物是否能在没有清晰视线时锁定并追击目标。为 false 时，阻挡瓦片会阻止生物发现或攻击玩家。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("can_chase_through_walls")]
    public bool CanChaseThroughWalls { get; set; }

    /// <summary>
    /// <para>Center-to-center distance in tiles at which the creature can attack.</para>
    /// <para>生物可以攻击玩家的中心距离（瓦片）。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("attack_range_tiles")]
    public float AttackRangeTiles { get; set; } = 1.0F;

    /// <summary>
    /// <para>
    /// Maximum center-to-center distance in tiles for an unarmed contact attack.
    /// Held items use their own hitboxes and ranges.
    /// </para>
    /// <para>
    /// 无武器接触攻击的最大中心距离（瓦片）。持有物品使用自身的命中范围。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("contact_attack_range_tiles")]
    public float ContactAttackRangeTiles { get; set; } = 1.0F;

    /// <summary>
    /// <para>Damage dealt by one successful unarmed attack.</para>
    /// <para>每次成功徒手攻击造成的伤害。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("attack_damage")]
    public float AttackDamage { get; set; } = 5.0F;

    /// <summary>
    /// <para>Damage category dealt by an unarmed attack.</para>
    /// <para>徒手攻击造成的伤害类型。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("attack_damage_type")]
    public DamageType AttackDamageType { get; set; } = DamageType.Physical;

    /// <summary>
    /// <para>Minimum number of ticks between two attacks.</para>
    /// <para>两次攻击之间至少间隔的 Tick 数。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("attack_cooldown_ticks")]
    public int AttackCooldownTicks { get; set; } = 25;

    /// <summary>
    /// <para>
    /// Movement style. <c>hop</c> jumps toward the target in intervals; <c>walk</c> moves
    /// horizontally and can jump when blocked.
    /// </para>
    /// <para>
    /// 移动方式。<c>hop</c> 按间隔朝目标跳跃；<c>walk</c> 水平移动，并在被阻挡时跳跃。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("movement")]
    public string Movement { get; set; } = "walk";

    /// <summary>
    /// <para>Minimum number of ticks between two hops when movement is <c>hop</c>.</para>
    /// <para>移动方式为 <c>hop</c> 时，两次跳跃之间至少间隔的 Tick 数。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("hop_interval_ticks")]
    public int HopIntervalTicks { get; set; } = 25;

    /// <summary>
    /// <para>Whether a walking creature jumps when a wall blocks its path.</para>
    /// <para>行走型生物被墙挡住时是否跳跃。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("jump_when_blocked")]
    public bool JumpWhenBlocked { get; set; } = true;

    /// <summary>
    /// <para>
    /// Optional ramming/charging attack. When enabled, the creature periodically charges at
    /// its target, damages the player on contact and smashes blocking tiles in its path.
    /// </para>
    /// <para>
    /// 可选的冲撞攻击。启用后，生物会周期性朝目标冲锋，接触玩家时造成伤害，并撞碎
    /// 挡在路径上的瓦片。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("ram")]
    public CreatureRamResource Ram { get; set; } = new();
}

/// <summary>
/// <para>
/// Data-driven ramming attack settings. Ramming works together with
/// <c>can_chase_through_walls</c>: a creature that can track the player through walls can
/// also charge at walls and break through them.
/// </para>
/// <para>
/// 数据驱动的冲撞攻击设置。冲撞可与 <c>can_chase_through_walls</c> 配合使用：能隔墙
/// 锁定玩家的生物也可以冲撞墙体并将其撞穿。
/// </para>
/// </summary>
[UsedImplicitly]
public sealed class CreatureRamResource
{
    /// <summary>
    /// <para>Whether the ram attack is enabled.</para>
    /// <para>是否启用冲撞攻击。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("enabled")]
    public bool Enabled { get; set; }

    /// <summary>
    /// <para>Distance in tiles at which the creature starts a charge.</para>
    /// <para>生物开始冲锋的距离（瓦片）。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("start_range_tiles")]
    public float StartRangeTiles { get; set; } = 8.0F;

    /// <summary>
    /// <para>Horizontal speed in pixels per second while charging.</para>
    /// <para>冲锋时的水平速度，单位为像素/秒。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("speed")]
    public float Speed { get; set; } = 420.0F;

    /// <summary>
    /// <para>Maximum number of ticks one charge can last.</para>
    /// <para>一次冲锋最多持续的 Tick 数。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("max_ticks")]
    public int MaxTicks { get; set; } = 18;

    /// <summary>
    /// <para>Damage dealt to the player when the charge connects.</para>
    /// <para>冲锋命中玩家时造成的伤害。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("damage")]
    public float Damage { get; set; } = 16.0F;

    /// <summary>
    /// <para>Damage category dealt by a connecting charge.</para>
    /// <para>冲锋命中时造成的伤害类型。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("damage_type")]
    public DamageType DamageType { get; set; } = DamageType.Physical;

    /// <summary>
    /// <para>Minimum number of ticks between two charges.</para>
    /// <para>两次冲锋之间至少间隔的 Tick 数。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("cooldown_ticks")]
    public int CooldownTicks { get; set; } = 90;

    /// <summary>
    /// <para>Damage applied to each blocking tile hit by a charge.</para>
    /// <para>每次冲锋对阻挡瓦片造成的伤害。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("tile_damage")]
    public float TileDamage { get; set; } = 100.0F;

    /// <summary>
    /// <para>
    /// How many contiguous tile columns in front of the creature may be damaged by one
    /// impact. Higher values let the creature smash thicker walls.
    /// </para>
    /// <para>
    /// 一次撞击最多可伤害前方多少个连续瓦片列。数值越高，越能撞穿更厚的墙。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("break_depth_tiles")]
    public int BreakDepthTiles { get; set; } = 1;

    /// <summary>
    /// <para>Minimum number of ticks between two tile impacts while a charge is blocked.</para>
    /// <para>冲锋被阻挡时，两次瓦片撞击之间至少间隔的 Tick 数。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("tile_hit_interval_ticks")]
    public int TileHitIntervalTicks { get; set; } = 6;
}

/// <summary>
/// <para>
/// Data-driven time-of-day damage. The creature loses health while the normalized world
/// time is inside [start_time, end_time]. The window may wrap past midnight.
/// </para>
/// <para>
/// 数据驱动的时间段伤害。归一化世界时间位于 [start_time, end_time] 内时，生物持续损失
/// 生命值。时间段可以跨过午夜。
/// </para>
/// </summary>
[UsedImplicitly]
public sealed class CreatureTimeDamageResource
{
    /// <summary>
    /// <para>
    /// Health lost per second while inside the damage window. Zero disables time damage.
    /// </para>
    /// <para>
    /// 位于伤害时间段内时每秒损失的生命值。为零表示禁用时间段伤害。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("damage_per_second")]
    public float DamagePerSecond { get; set; }

    /// <summary>
    /// <para>Damage category applied by time-of-day damage.</para>
    /// <para>时间段伤害造成的伤害类型。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("damage_type")]
    public DamageType DamageType { get; set; } = DamageType.Physical;

    /// <summary>
    /// <para>
    /// Start of the damage window as normalized time of day. 0 is midnight and 0.5 is noon.
    /// </para>
    /// <para>
    /// 伤害时间段起点，使用归一化一天中的时间。0 为午夜，0.5 为中午。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("start_time")]
    public float StartTime { get; set; }

    /// <summary>
    /// <para>
    /// End of the damage window. When start_time is greater than end_time the window wraps
    /// past midnight. A full 0 to 1 window damages all day.
    /// </para>
    /// <para>
    /// 伤害时间段终点。start_time 大于 end_time 时窗口跨过午夜。0 到 1 的完整窗口表示全天
    /// 持续受伤。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("end_time")]
    public float EndTime { get; set; } = 1.0F;
}

using GlimmerWorks.Engine.Attributes;
using GlimmerWorks.Engine.Mods;
using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Engine.Mods.Resources;

/// <summary>
/// <para>
/// Data-driven monster spawn rule. A rule selects one entity type, how many may be alive,
/// where it can spawn around the player, and its light/biome/time-of-day requirements.
/// </para>
/// <para>
/// 数据驱动的怪物生成规则。每条规则选择一个实体类型、最大存活数量、玩家周围的可生成范围，
/// 以及亮度、生物群系与时间段要求。
/// </para>
/// </summary>
[UsedImplicitly]
[DataPackResource("spawn_rule")]
public class SpawnRuleResource : Resource
{
    /// <summary>
    /// <para>Entity resource to spawn.</para>
    /// <para>要生成的实体资源。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("entity")]
    public ResourceRef Entity { get; set; } = new();

    /// <summary>
    /// <para>Maximum number of living creatures spawned by this rule.</para>
    /// <para>该规则最多维持的存活生物数量。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("max_alive")]
    public int MaxAlive { get; set; } = 4;

    /// <summary>
    /// <para>Ticks between spawn attempts.</para>
    /// <para>两次生成尝试之间的 Tick 数。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("spawn_interval_ticks")]
    public int SpawnIntervalTicks { get; set; } = 250;

    /// <summary>
    /// <para>Minimum number of creatures spawned in one attempt.</para>
    /// <para>单次尝试生成的最少数量。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("group_min")]
    public int GroupMin { get; set; } = 1;

    /// <summary>
    /// <para>Maximum number of creatures spawned in one attempt.</para>
    /// <para>单次尝试生成的最多数量。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("group_max")]
    public int GroupMax { get; set; } = 1;

    /// <summary>
    /// <para>Minimum light level required at the spawn cell, in the range [0, 15].</para>
    /// <para>生成格要求的最低光照等级，范围 [0, 15]。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("min_light")]
    public int MinLight { get; set; }

    /// <summary>
    /// <para>Maximum light level allowed at the spawn cell, in the range [0, 15].</para>
    /// <para>生成格允许的最高光照等级，范围 [0, 15]。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("max_light")]
    public int MaxLight { get; set; } = LightEmissionDefinition.MaxLevel;

    /// <summary>
    /// <para>
    /// Start of the allowed normalized time-of-day window, in [0, 1). 0 is midnight and
    /// 0.5 is noon. When MinTime is greater than MaxTime the window wraps past midnight
    /// (for example 0.75 to 0.25 means night).
    /// </para>
    /// <para>
    /// 允许生成的归一化时间段起点，范围 [0, 1)。0 为午夜，0.5 为中午。当 MinTime 大于
    /// MaxTime 时窗口跨过午夜（例如 0.75 到 0.25 表示夜晚）。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("min_time")]
    public float MinTime { get; set; }

    /// <summary>
    /// <para>
    /// End of the allowed normalized time-of-day window. The default 0 to 1 window allows
    /// spawning at any time of day.
    /// </para>
    /// <para>
    /// 允许生成的归一化时间段终点。默认的 0 到 1 窗口允许全天生成。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("max_time")]
    public float MaxTime { get; set; } = 1.0F;

    /// <summary>
    /// <para>Allowed biomes. Empty means any biome.</para>
    /// <para>允许的生物群系。为空表示任意群系。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("biomes")]
    public List<ResourceRef> Biomes { get; set; } = [];

    /// <summary>
    /// <para>Minimum distance from the player, in tiles.</para>
    /// <para>与玩家的最小距离（瓦片）。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("min_player_distance_tiles")]
    public float MinPlayerDistanceTiles { get; set; } = 8.0F;

    /// <summary>
    /// <para>Maximum distance from the player, in tiles.</para>
    /// <para>与玩家的最大距离（瓦片）。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("max_player_distance_tiles")]
    public float MaxPlayerDistanceTiles { get; set; } = 24.0F;

    /// <summary>
    /// <para>Vertical search range around the player, in tiles.</para>
    /// <para>玩家周围的垂直搜索范围（瓦片）。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("vertical_range_tiles")]
    public int VerticalRangeTiles { get; set; } = 8;

    public override void BeforeRegister(string selfPackId)
    {
        base.BeforeRegister(selfPackId);
        SetRequesterPackId(Entity, selfPackId);
        foreach (var biome in Biomes)
        {
            SetRequesterPackId(biome, selfPackId);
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

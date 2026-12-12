using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Engine.Mods.Resources;

/// <summary>
/// <para>Per-dimension day/night and sky light configuration.</para>
/// <para>维度级的昼夜与天空光配置。</para>
/// </summary>
[UsedImplicitly]
public sealed class DimensionLightingResource
{
    /// <summary>
    /// <para>Whether lighting is enabled for this dimension.</para>
    /// <para>该维度是否启用光照。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("enabled")]
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// <para>Whether sky light is emitted. Dimensions such as caves can disable it.</para>
    /// <para>是否播撒天空光。洞穴类维度可以关闭。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("sky_light_enabled")]
    public bool SkyLightEnabled { get; set; } = true;

    /// <summary>
    /// <para>Length of one full day in seconds. Zero freezes the time of day.</para>
    /// <para>一整天持续的秒数。为 0 时世界时间停止。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("day_length_seconds")]
    public float DayLengthSeconds { get; set; } = 1200.0F;

    /// <summary>
    /// <para>Start time normalized to [0, 1). 0 is midnight and 0.5 is noon.</para>
    /// <para>起始时间，归一化到 [0, 1)。0 为午夜，0.5 为中午。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("start_time")]
    public float StartTime { get; set; } = 0.25F;

    /// <summary>
    /// <para>
    /// Sky light keyframes. When empty the runtime uses a default day/night cycle.
    /// </para>
    /// <para>天空光关键帧。为空时运行时使用默认昼夜循环。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("sky")]
    public List<SkyLightKeyframeResource> Sky { get; set; } = [];
}

/// <summary>
/// <para>One sky light keyframe. Times are normalized to [0, 1).</para>
/// <para>一个天空光关键帧。时间归一化到 [0, 1)。</para>
/// </summary>
[UsedImplicitly]
public sealed class SkyLightKeyframeResource
{
    /// <summary>
    /// <para>Normalized time of day in [0, 1).</para>
    /// <para>归一化的一天中的时间，范围 [0, 1)。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("time")]
    public float Time { get; set; }

    [UsedImplicitly]
    [TomlPropertyName("r")]
    public int R { get; set; } = 255;

    [UsedImplicitly]
    [TomlPropertyName("g")]
    public int G { get; set; } = 255;

    [UsedImplicitly]
    [TomlPropertyName("b")]
    public int B { get; set; } = 255;

    /// <summary>
    /// <para>Minimum ambient light in [0, 1]. Prevents caves from becoming pure black.</para>
    /// <para>最低环境光，范围 [0, 1]。避免洞穴完全变黑。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("ambient")]
    public float Ambient { get; set; } = 0.02F;
}

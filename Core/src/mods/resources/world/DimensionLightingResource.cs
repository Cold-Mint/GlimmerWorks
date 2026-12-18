using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Core.Mods.Resources.World;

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

    /// <summary>
    /// <para>
    /// Optional visible sky-gradient keyframes. When empty the game uses a default
    /// day/night sky palette.
    /// </para>
    /// <para>
    /// 可选的可见天空渐变关键帧。为空时游戏使用默认昼夜天空色板。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("sky_gradient")]
    public List<SkyGradientKeyframeResource> SkyGradient { get; set; } = [];
}

/// <summary>
/// <para>
/// One visible sky-gradient keyframe. The top color fills the upper screen and the bottom
/// color fills the horizon area.
/// </para>
/// <para>
/// 一个可见天空渐变关键帧。顶部颜色填充屏幕上方，底部颜色填充地平线附近。
/// </para>
/// </summary>
[UsedImplicitly]
public sealed class SkyGradientKeyframeResource
{
    /// <summary>
    /// <para>Normalized time of day in [0, 1).</para>
    /// <para>归一化的一天中的时间，范围 [0, 1)。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("time")]
    public float Time { get; set; }

    [UsedImplicitly]
    [TomlPropertyName("top_r")]
    public int TopR { get; set; } = 62;

    [UsedImplicitly]
    [TomlPropertyName("top_g")]
    public int TopG { get; set; } = 130;

    [UsedImplicitly]
    [TomlPropertyName("top_b")]
    public int TopB { get; set; } = 200;

    [UsedImplicitly]
    [TomlPropertyName("bottom_r")]
    public int BottomR { get; set; } = 148;

    [UsedImplicitly]
    [TomlPropertyName("bottom_g")]
    public int BottomG { get; set; } = 199;

    [UsedImplicitly]
    [TomlPropertyName("bottom_b")]
    public int BottomB { get; set; } = 226;

    /// <summary>
    /// <para>
    /// How strongly stars and the moon are visible at this time. 0 is full daylight,
    /// 1 is deep night.
    /// </para>
    /// <para>
    /// 该时间点星星与月亮的可见程度。0 为白昼，1 为深夜。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("night_factor")]
    public float NightFactor { get; set; }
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

using GlimmerWorks.Engine.Attributes;
using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Engine.Mods.Resources;

/// <summary>
/// <para>
/// A reusable particle effect definition composed of one or more particle emitters.
/// </para>
/// <para>
/// 可复用的粒子效果定义，由一个或多个粒子发射器组成。
/// </para>
/// </summary>
[UsedImplicitly]
[DataPackResource("particle_effect")]
public class ParticleEffectResource : Resource
{
    /// <summary>
    /// <para>The emitters that make up this effect.</para>
    /// <para>组成该效果的粒子发射器列表。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("emitters")]
    public List<ParticleEmitterResource> Emitters { get; set; } = [];

    public override void BeforeRegister(string selfPackId)
    {
        base.BeforeRegister(selfPackId);
        foreach (var emitter in Emitters)
        {
            if (!string.IsNullOrEmpty(emitter.Material.ResourceType) ||
                !string.IsNullOrEmpty(emitter.Material.ResourceId))
            {
                emitter.Material.RequesterPackId = selfPackId;
            }
        }
    }
}

/// <summary>
/// <para>One particle emitter inside a particle effect.</para>
/// <para>粒子效果中的一个粒子发射器。</para>
/// </summary>
[UsedImplicitly]
public class ParticleEmitterResource
{
    /// <summary>
    /// <para>Material asset used to draw particles from this emitter.</para>
    /// <para>绘制该发射器粒子所使用的材质资产。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("material")]
    public ResourceRef Material { get; set; } = new();

    /// <summary>
    /// <para>Minimum number of particles spawned by one emit call.</para>
    /// <para>单次发射生成的最小粒子数量。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("count_min")]
    public int CountMin { get; set; } = 1;

    /// <summary>
    /// <para>Maximum number of particles spawned by one emit call.</para>
    /// <para>单次发射生成的最大粒子数量。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("count_max")]
    public int CountMax { get; set; } = 1;

    /// <summary>
    /// <para>Minimum particle lifetime in seconds.</para>
    /// <para>粒子最短存在时间（秒）。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("lifetime_seconds_min")]
    public float LifetimeSecondsMin { get; set; } = 0.4F;

    /// <summary>
    /// <para>Maximum particle lifetime in seconds.</para>
    /// <para>粒子最长存在时间（秒）。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("lifetime_seconds_max")]
    public float LifetimeSecondsMax { get; set; } = 0.4F;

    /// <summary>
    /// <para>Minimum initial speed in pixels per second.</para>
    /// <para>最小初始速度（像素/秒）。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("speed_min")]
    public float SpeedMin { get; set; } = 60.0F;

    /// <summary>
    /// <para>Maximum initial speed in pixels per second.</para>
    /// <para>最大初始速度（像素/秒）。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("speed_max")]
    public float SpeedMax { get; set; } = 60.0F;

    /// <summary>
    /// <para>Total emission spread angle in degrees around the supplied direction.</para>
    /// <para>围绕传入方向的散射总角度（度）。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("direction_spread_degrees")]
    public float DirectionSpreadDegrees { get; set; } = 360.0F;

    /// <summary>
    /// <para>Maximum random spawn-position offset radius in pixels.</para>
    /// <para>生成位置随机偏移的最大半径（像素）。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("position_spread_pixels")]
    public float PositionSpreadPixels { get; set; }

    /// <summary>
    /// <para>Downward acceleration in pixels per second squared.</para>
    /// <para>向下加速度（像素/秒²）。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("gravity")]
    public float Gravity { get; set; }

    /// <summary>
    /// <para>Velocity damping per second. Zero means no drag.</para>
    /// <para>每秒速度阻尼，零表示无阻力。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("drag")]
    public float Drag { get; set; }

    /// <summary>
    /// <para>Minimum starting visual scale.</para>
    /// <para>最小初始视觉缩放。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("scale_start_min")]
    public float ScaleStartMin { get; set; } = 1.0F;

    /// <summary>
    /// <para>Maximum starting visual scale.</para>
    /// <para>最大初始视觉缩放。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("scale_start_max")]
    public float ScaleStartMax { get; set; } = 1.0F;

    /// <summary>
    /// <para>Minimum ending visual scale.</para>
    /// <para>最小结束视觉缩放。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("scale_end_min")]
    public float ScaleEndMin { get; set; }

    /// <summary>
    /// <para>Maximum ending visual scale.</para>
    /// <para>最大结束视觉缩放。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("scale_end_max")]
    public float ScaleEndMax { get; set; }

    /// <summary>
    /// <para>Minimum initial rotation in degrees.</para>
    /// <para>最小初始旋转角度（度）。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("rotation_degrees_min")]
    public float RotationDegreesMin { get; set; }

    /// <summary>
    /// <para>Maximum initial rotation in degrees.</para>
    /// <para>最大初始旋转角度（度）。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("rotation_degrees_max")]
    public float RotationDegreesMax { get; set; }

    /// <summary>
    /// <para>Minimum spin speed in degrees per second.</para>
    /// <para>最小自转速度（度/秒）。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("spin_degrees_per_second_min")]
    public float SpinDegreesPerSecondMin { get; set; }

    /// <summary>
    /// <para>Maximum spin speed in degrees per second.</para>
    /// <para>最大自转速度（度/秒）。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("spin_degrees_per_second_max")]
    public float SpinDegreesPerSecondMax { get; set; }

    /// <summary>
    /// <para>Starting color in RGBA hex format.</para>
    /// <para>初始颜色，RGBA 十六进制格式。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("start_color")]
    public string StartColor { get; set; } = "#FFFFFFFF";

    /// <summary>
    /// <para>Ending color in RGBA hex format.</para>
    /// <para>结束颜色，RGBA 十六进制格式。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("end_color")]
    public string EndColor { get; set; } = "#FFFFFF00";
}

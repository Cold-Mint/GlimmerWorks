using GlimmerWorks.Shared.Attributes;
using GlimmerWorks.Shared.Resources;
using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Core.Mods.Resources;

/// <summary>
/// <para>BiomeResource</para>
/// <para>群系资源。群系由五个气候目标值、五个严格度系数与装饰器列表组成。</para>
/// </summary>
/// <remarks>
/// <para>All climate targets are normalized to [0,1].</para>
/// <para>所有气候目标值都归一化到 [0,1]。</para>
/// </remarks>
[UsedImplicitly]
[DataPackResource("biome")]
public class BiomeResource : Resource
{
    /// <summary>
    /// <para>Expected normalized humidity</para>
    /// <para>预期湿度归一值</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("humidity")]
    public float HumidityNormalized { get; set; } = 0.5F;

    /// <summary>
    /// <para>Expected normalized temperature</para>
    /// <para>预期温度归一值</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("temperature")]
    public float TemperatureNormalized { get; set; } = 0.5F;

    /// <summary>
    /// <para>Expected normalized weirdness</para>
    /// <para>预期怪异度归一值</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("weirdness")]
    public float WeirdnessNormalized { get; set; } = 0.5F;

    /// <summary>
    /// <para>Expected surface proximity</para>
    /// <para>预期地表贴近度</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("surface_proximity")]
    public float SurfaceProximity { get; set; } = 0.5F;

    /// <summary>
    /// <para>Expected normalized elevation</para>
    /// <para>预期海拔归一值</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("elevation")]
    public float ElevationNormalized { get; set; } = 0.5F;

    /// <summary>
    /// <para>Strictness weight for humidity. The default 1.0 is the standard weight.</para>
    /// <para>湿度严格度系数。默认 1.0 表示标准权重。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("strictness_humidity")]
    public float StrictnessHumidity { get; set; } = 1.0F;

    /// <summary>
    /// <para>Strictness weight for temperature</para>
    /// <para>温度严格度系数</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("strictness_temperature")]
    public float StrictnessTemperature { get; set; } = 1.0F;

    /// <summary>
    /// <para>Strictness weight for weirdness</para>
    /// <para>怪异度严格度系数</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("strictness_weirdness")]
    public float StrictnessWeirdness { get; set; } = 1.0F;

    /// <summary>
    /// <para>Strictness weight for surface proximity</para>
    /// <para>地表贴近度严格度系数</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("strictness_surface_proximity")]
    public float StrictnessSurfaceProximity { get; set; } = 1.0F;

    /// <summary>
    /// <para>Strictness weight for elevation</para>
    /// <para>海拔严格度系数</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("strictness_elevation")]
    public float StrictnessElevation { get; set; } = 1.0F;

    /// <summary>
    /// <para>DecoratorList</para>
    /// <para>装饰器列表</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("biome_decorator_list")]
    public List<ResourceRef> BiomeDecoratorList { get; set; } = [];
}
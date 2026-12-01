using GlimmerWorks.Engine.Attributes;
using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Engine.Mods.Resources;

/// <summary>
/// <para>DimensionResource</para>
/// <para>维度资源。描述一套独立的地形边界、噪声配置、群系集合、时间流速和区块存储。</para>
/// </summary>
[UsedImplicitly]
[DataPackResource("dimension")]
public class DimensionResource : Resource
{
    /// <summary>
    /// <para>AllowAsStarting</para>
    /// <para>是否可以作为新世界的起始维度</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("allow_as_starting")]
    public bool AllowAsStarting { get; set; }

    /// <summary>
    /// <para>The percentage of the lowest point of the mountain range</para>
    /// <para>山脉最低点的百分比</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("min_peak_ratio")]
    public float MinPeakRatio { get; set; }
    
    /// <summary>
    /// <para>The percentage of the highest point of the mountain range</para>
    /// <para>山脉最高点的百分比</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("max_peak_ratio")]
    public float MaxPeakRatio { get; set; }

    /// <summary>
    /// <para>Continental height noise. Sampled once per column to produce the surface height.</para>
    /// <para>大陆高度噪声。每列采样一次，用于生成地表高度。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("elevation_noise")]
    public ResourceRef ElevationNoise { get; set; } = new();

    /// <summary>
    /// <para>Humidity noise</para>
    /// <para>湿度噪声</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("humidity_noise")]
    public ResourceRef HumidityNoise { get; set; } = new();

    /// <summary>
    /// <para>Temperature noise</para>
    /// <para>温度噪声</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("temperature_noise")]
    public ResourceRef TemperatureNoise { get; set; } = new();

    /// <summary>
    /// <para>Weirdness noise</para>
    /// <para>怪异度噪声</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("weirdness_noise")]
    public ResourceRef WeirdnessNoise { get; set; } = new();

    /// <summary>
    /// <para>Erosion noise</para>
    /// <para>侵蚀度噪声</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("erosion_noise")]
    public ResourceRef ErosionNoise { get; set; } = new();

    /// <summary>
    /// <para>Biomes available in this dimension.</para>
    /// <para>该维度可用的群系列表。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("biomes")]
    public List<ResourceRef> Biomes { get; set; } = [];


    public override void BeforeRegister(string selfPackId)
    {
        base.BeforeRegister(selfPackId);
        ElevationNoise.RequesterPackId = selfPackId;
        HumidityNoise.RequesterPackId = selfPackId;
        TemperatureNoise.RequesterPackId = selfPackId;
        WeirdnessNoise.RequesterPackId = selfPackId;
        ErosionNoise.RequesterPackId = selfPackId;
        foreach (var biome in Biomes)
        {
            biome.RequesterPackId = selfPackId;
        }
    }
}
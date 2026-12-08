using GlimmerWorks.Engine.Attributes;
using GlimmerWorks.Engine.World;
using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Engine.Mods.Resources;

/// <summary>
/// <para>Biome decorator data.</para>
/// <para>生物群系装饰器数据。</para>
/// </summary>
[UsedImplicitly]
[DataPackResource("biome_decorator")]
public class BiomeDecoratorResource : Resource
{
    /// <summary>
    /// <para>Decorator implementation type: fill, random or noise_threshold.</para>
    /// <para>装饰器实现类型：fill、random 或 noise_threshold。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("type")]
    public string DecoratorType { get; set; } = "fill";

    /// <summary>
    /// <para>Target tile layer.</para>
    /// <para>目标瓦片图层。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("layer")]
    public TileLayerType Layer { get; set; } = TileLayerType.Ground;

    /// <summary>
    /// <para>Tile used by the fill decorator.</para>
    /// <para>填充装饰器使用的瓦片。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("tile")]
    public ResourceRef Tile { get; set; } = new();

    /// <summary>
    /// <para>Tile list used by the random decorator.</para>
    /// <para>随机装饰器使用的瓦片列表。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("tiles")]
    public List<ResourceRef> Tiles { get; set; } = [];

    /// <summary>
    /// <para>Optional seed offset for the random decorator.</para>
    /// <para>随机装饰器的可选种子偏移。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("seed_offset")]
    public int SeedOffset { get; set; }

    /// <summary>
    /// <para>Noise field sampled by the noise_threshold decorator. Empty uses a deterministic default noise.</para>
    /// <para>noise_threshold 装饰器采样的噪声场。为空时使用确定性的默认噪声。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("noise")]
    public ResourceRef Noise { get; set; } = new();

    /// <summary>
    /// <para>Normalized noise threshold in [0,1]. The tile is placed when the sample reaches it.</para>
    /// <para>归一化噪声阈值，范围 [0,1]。采样值达到该阈值时放置瓦片。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("threshold")]
    public float Threshold { get; set; } = 0.5F;

    /// <summary>
    /// <para>When true, the tile is placed when the sample is below the threshold instead of above it.</para>
    /// <para>为 true 时，采样值低于阈值才放置瓦片，而不是高于阈值。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("invert")]
    public bool Invert { get; set; }

    public override void BeforeRegister(string selfPackId)
    {
        base.BeforeRegister(selfPackId);
        SetRequesterPackId(Tile, selfPackId);
        SetRequesterPackId(Noise, selfPackId);
        foreach (var tile in Tiles)
        {
            SetRequesterPackId(tile, selfPackId);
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

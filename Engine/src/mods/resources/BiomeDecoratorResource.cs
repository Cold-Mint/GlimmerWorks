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
    /// <para>Decorator implementation type: fill or random.</para>
    /// <para>装饰器实现类型：fill 或 random。</para>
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

    public override void BeforeRegister(string selfPackId)
    {
        base.BeforeRegister(selfPackId);
        SetRequesterPackId(Tile, selfPackId);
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

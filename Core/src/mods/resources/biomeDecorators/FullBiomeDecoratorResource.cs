using GlimmerWorks.Core.Mods.Resources.BiomeDecorators;
using GlimmerWorks.Shared.Attributes;
using GlimmerWorks.Shared.Resources;
using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Core.Mods.Resources.biomeDecorators;

/// <summary>
/// <para>FullBiomeDecoratorResource</para>
/// <para>填充装饰器资源</para>
/// </summary>
[UsedImplicitly]
[DataPackResource("full_biome_decorator")]
public class FullBiomeDecoratorResource : BaseBiomeDecoratorResource
{
    /// <summary>
    /// <para>TileResourceRef</para>
    /// <para>要填充的瓦片</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("tile_layer_type")]
    public ResourceRef? TileResourceRef { get; set; }
}
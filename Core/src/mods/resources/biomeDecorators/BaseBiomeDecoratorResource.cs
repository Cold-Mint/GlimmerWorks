using GlimmerWorks.Core.World.Ecs;
using GlimmerWorks.Shared.Resources;
using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Core.Mods.Resources.BiomeDecorators;

/// <summary>
/// <para>BiomeDecoratorResource</para>
/// <para>生物群系装饰器资源</para>
/// </summary>
public abstract class BaseBiomeDecoratorResource : Resource
{
    /// <summary>
    /// <para>The layer on which the decorator acts</para>
    /// <para>装饰器作用的图层</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("tile_layer_type")]
    public TileLayerType TileLayerType { set; get; } = TileLayerType.BackGround;
}
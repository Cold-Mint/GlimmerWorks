using GlimmerWorks.Engine.Attributes;
using GlimmerWorks.Engine.World;
using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Engine.Mods.Resources;

/// <summary>
/// <para>TileResource</para>
/// <para>瓦片资源。描述一种方块/墙体/装饰的静态属性；具体格子上的动态状态由瓦片状态保存。</para>
/// </summary>
/// <remarks>
/// <para>A tile resource is shared by every cell that uses it. Never store per-cell data here.</para>
/// <para>瓦片资源是共享的。任何与具体格子相关的内容都必须放在瓦片状态中。</para>
/// </remarks>
[DataPackResource("tile")]
public class TileResource : Resource
{
    /// <summary>
    /// <para>MaterialList</para>
    /// <para>瓦片的材质列表</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("material_list")]
    public List<ResourceRef> MaterialList { get; set; } = [];

    /// <summary>
    /// <para>Width</para>
    /// <para>瓦片的宽度</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("width")]
    public int Width { get; set; } = 1;

    /// <summary>
    /// <para>Height</para>
    /// <para>瓦片的高度</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("height")]
    public int Height { get; set; } = 1;
    
    /// <summary>
    /// <para>TileLayerType</para>
    /// <para>瓦片图层</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("tile_layer_type")]
    public TileLayerType TileLayerType { get; set; } = TileLayerType.BackGroud;

    /// <inheritdoc />
    public override void BeforeRegister(string selfPackId)
    {
        base.BeforeRegister(selfPackId);
        foreach (var material in MaterialList)
        {
            if (string.IsNullOrEmpty(material.RequesterPackId))
            {
                material.RequesterPackId = selfPackId;
            }
        }
    }
}
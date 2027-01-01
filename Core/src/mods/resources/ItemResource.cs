using GlimmerWorks.Shared.Resources;
using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Core.Mods.Resources;

/// <summary>
/// <para>ItemResource</para>
/// <para>物品资源。</para>
/// </summary>
[UsedImplicitly]
public abstract class ItemResource : Resource
{
    /// <summary>
    /// <para>Material layers used to draw the item, in draw order.</para>
    /// <para>用于绘制物品的材质图层，按绘制顺序排列。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("material_layers")]
    public List<MaterialLayer> MaterialLayerList { get; set; } = [];
}
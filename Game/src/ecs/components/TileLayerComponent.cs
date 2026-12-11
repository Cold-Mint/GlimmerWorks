using GlimmerWorks.Engine.World;
using GlimmerWorks.Engine.World.Ecs;

namespace GlimmerWorks.Game.Ecs.Components;

/// <summary>
/// <para>TileLayerComponent</para>
/// <para>一个可渲染的瓦片图层。每个图层对应一个实体，区块数据由世界上下文统一管理。</para>
/// </summary>
public struct TileLayerComponent : IComponent
{
    /// <summary>
    /// <para>The layer to render.</para>
    /// <para>要渲染的瓦片图层。</para>
    /// </summary>
    public TileLayerTypes Layer { get; set; }

    /// <summary>
    /// <para>Draw order inside the tile layer group. Smaller values are drawn first.</para>
    /// <para>瓦片图层组内的绘制顺序，数值越小越先绘制。</para>
    /// </summary>
    public int ZOrder { get; set; }
}

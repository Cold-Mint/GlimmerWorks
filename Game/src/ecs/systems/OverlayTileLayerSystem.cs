using GlimmerWorks.Engine.World;
using JetBrains.Annotations;

namespace GlimmerWorks.Game.Ecs.systems;

/// <summary>
/// <para>
/// Draws Signal and Circuit overlay layers after the lighting composite so wires and
/// circuit devices are never darkened by the world light map.
/// </para>
/// <para>
/// 在光照合成之后绘制 Signal 与 Circuit 覆盖层，使导线和电路设备不受世界光照变暗。
/// </para>
/// </summary>
[UsedImplicitly]
public class OverlayTileLayerSystem : TileLayerSystem
{
    public override int Order => 710;

    protected override bool ShouldDrawLayer(TileLayerTypes layer)
    {
        return layer is TileLayerTypes.Signal or TileLayerTypes.Circuit;
    }
}

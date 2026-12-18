using GlimmerWorks.Core.Attributes;
using GlimmerWorks.Core.Items;
using GlimmerWorks.Core.World;
using JetBrains.Annotations;
using Tomlyn.Serialization;
using GlimmerWorks.Core.World.Tile;

namespace GlimmerWorks.Core.Mods.Resources.Item;

/// <summary>
/// <para>An item that instantly removes wire tiles from one overlay layer.</para>
/// <para>用于瞬间拆除某个覆盖层上导线的物品。</para>
/// </summary>
[UsedImplicitly]
[DataPackResource("wire_cutter")]
public class WireCutterItemResource : ItemResource
{
    public WireCutterItemResource()
    {
        Action = ItemActions.Main;
    }

    /// <summary>
    /// <para>The overlay layer this cutter can remove wires from.</para>
    /// <para>该钳子可以拆除导线的覆盖层。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("cut_layer")]
    public TileLayerTypes CutLayer { get; set; } = TileLayerTypes.Signal;

    /// <summary>
    /// <para>Whether only devices whose circuit kind is Wire may be cut.</para>
    /// <para>是否只允许剪断电路类型为 Wire 的设备。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("require_wire")]
    public bool RequireWire { get; set; } = true;

    /// <summary>
    /// <para>Maximum cutting distance in tiles.</para>
    /// <para>最大剪切距离（瓦片）。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("cut_range")]
    public float CutRange { get; set; } = 6.0F;
}

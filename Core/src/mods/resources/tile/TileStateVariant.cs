using JetBrains.Annotations;
using Tomlyn.Serialization;
using GlimmerWorks.Core.World;
using GlimmerWorks.Core.World.Tile;

namespace GlimmerWorks.Core.Mods.Resources.Tile;

/// <summary>
/// <para>
/// One appearance variant of a rule tile. The variant is selected from the
/// neighbour connection mask and replaces the tile's default material layers.
/// </para>
/// <para>
/// 规则瓦片的一种外观变体。根据邻居连接掩码选择，并替换瓦片默认材质图层。
/// </para>
/// </summary>
[UsedImplicitly]
public class TileStateVariant
{
    /// <summary>
    /// <para>Required connection bits. Bits use TileConnectionMask: Left=1, Right=2, Top=4, Bottom=8.</para>
    /// <para>需要连接的位。位值使用 TileConnectionMask：左=1，右=2，上=4，下=8。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("mask")]
    public int Mask { get; set; }

    /// <summary>
    /// <para>Connection bits that must not be present.</para>
    /// <para>必须不存在的连接位。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("exclude_mask")]
    public int ExcludeMask { get; set; }

    /// <summary>
    /// <para>Whether the whole four-bit mask must equal <see cref="Mask"/> exactly.</para>
    /// <para>是否要求四位掩码与 <see cref="Mask"/> 完全相等。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("exact")]
    public bool Exact { get; set; }

    /// <summary>
    /// <para>Optional signal on/off condition for this variant.</para>
    /// <para>该变体可选的信号开/关条件。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("signal_state")]
    public TileSignalState SignalState { get; set; } = TileSignalState.Any;

    /// <summary>
    /// <para>Material layers used when this variant is selected.</para>
    /// <para>选择该变体时使用的材质图层。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("material_layers")]
    public List<MaterialLayer> MaterialLayerList { get; set; } = [];
}

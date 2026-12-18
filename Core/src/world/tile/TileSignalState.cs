namespace GlimmerWorks.Core.World.Tile;

/// <summary>
/// <para>Optional signal condition for a rule-tile appearance variant.</para>
/// <para>规则瓦片外观变体可选的信号条件。</para>
/// </summary>
public enum TileSignalState
{
    /// <summary>
    /// <para>The variant does not care about the signal state.</para>
    /// <para>该变体不关心信号状态。</para>
    /// </summary>
    Any,

    /// <summary>
    /// <para>The variant is used when the tile has no signal.</para>
    /// <para>瓦片无信号时使用该变体。</para>
    /// </summary>
    Off,

    /// <summary>
    /// <para>The variant is used when the tile has an active signal.</para>
    /// <para>瓦片有信号时使用该变体。</para>
    /// </summary>
    On
}

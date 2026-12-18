namespace GlimmerWorks.Core.World.Tile;

/// <summary>
/// <para>
/// World-space neighbour mask used by rule-tile appearance variants. Left = 1,
/// Right = 2, Top = 4, Bottom = 8.
/// </para>
/// <para>
/// 规则瓦片外观变体使用的世界空间邻居掩码。左=1，右=2，上=4，下=8。
/// </para>
/// </summary>
[Flags]
public enum TileConnectionMask
{
    None = 0,
    Left = 1 << 0,
    Right = 1 << 1,
    Top = 1 << 2,
    Bottom = 1 << 3,

    All = Left | Right | Top | Bottom
}

namespace GlimmerWorks.Core.World.Tile;

/// <summary>
/// <para>Per-side collision flags of a tile.</para>
/// <para>瓦片的逐面碰撞标记。</para>
/// </summary>
[Flags]
public enum TileCollisionMask
{
    None = 0,

    /// <summary>
    /// <para>Bit 1: the top side blocks movement, so the player can stand on it.</para>
    /// <para>第 1 位：上方阻挡，玩家可以站在上面。</para>
    /// </summary>
    Top = 1 << 0,

    /// <summary>
    /// <para>Bit 2: the bottom side blocks movement, so the player cannot move up through it.</para>
    /// <para>第 2 位：下方阻挡，玩家不能从下方穿过。</para>
    /// </summary>
    Bottom = 1 << 1,

    /// <summary>
    /// <para>Bit 3: the left side blocks movement.</para>
    /// <para>第 3 位：左侧阻挡。</para>
    /// </summary>
    Left = 1 << 2,

    /// <summary>
    /// <para>Bit 4: the right side blocks movement.</para>
    /// <para>第 4 位：右侧阻挡。</para>
    /// </summary>
    Right = 1 << 3,

    /// <summary>
    /// <para>All four sides block movement.</para>
    /// <para>四个方向都阻挡。</para>
    /// </summary>
    All = Top | Bottom | Left | Right
}

namespace GlimmerWorks.Core.World.Tile;

/// <summary>
/// <para>Flags that identify the tile layers a tile can occupy.</para>
/// <para>表示瓦片可占用图层的标志枚举。</para>
/// </summary>
[Flags]
public enum TileLayerTypes
{
    /// <summary>
    /// <para>The background layer.</para>
    /// <para>背景层。</para>
    /// </summary>
    BackGroud = 1 << 0,

    /// <summary>
    /// <para>The background decoration layer.</para>
    /// <para>背景装饰层。</para>
    /// </summary>
    BackgroundDecoration = 1 << 2,

    /// <summary>
    /// <para>The ground layer.</para>
    /// <para>地面层。</para>
    /// </summary>
    Ground = 1 << 3,

    /// <summary>
    /// <para>An overlay layer for signal wires, logic gates and automation devices.</para>
    /// <para>用于信号导线、逻辑门和自动化设备的覆盖层。</para>
    /// </summary>
    Signal = 1 << 4,

    /// <summary>
    /// <para>An overlay layer for power/electric circuit devices.</para>
    /// <para>用于电力/电路设备的覆盖层。</para>
    /// </summary>
    Circuit = 1 << 5
}

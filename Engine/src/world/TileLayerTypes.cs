namespace GlimmerWorks.Engine.World;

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
    Ground = 1 << 3
}

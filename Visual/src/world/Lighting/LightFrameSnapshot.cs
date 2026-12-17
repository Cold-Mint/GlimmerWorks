namespace GlimmerWorks.Visual.World.Lighting;

/// <summary>
/// <para>
/// An immutable CPU light map published to the render thread. Pixels are RGBA8,
/// row-major from the top row of <see cref="OriginTileY"/> + <see cref="HeightTiles"/> - 1
/// down to <see cref="OriginTileY"/>.
/// </para>
/// <para>
/// 发布给渲染线程的不可变 CPU 光照图。像素为 RGBA8，行优先，从
/// <see cref="OriginTileY"/> + <see cref="HeightTiles"/> - 1 的顶行向下排列。
/// </para>
/// </summary>
public sealed class LightFrameSnapshot
{
    /// <summary>
    /// <para>An empty light frame.</para>
    /// <para>空光照帧。</para>
    /// </summary>
    public static LightFrameSnapshot Empty { get; } = new() { Version = -1 };

    /// <summary>
    /// <para>The leftmost tile covered by this frame.</para>
    /// <para>该帧覆盖的最左侧瓦片。</para>
    /// </summary>
    public int OriginTileX { get; set; }

    /// <summary>
    /// <para>The bottom-most tile covered by this frame.</para>
    /// <para>该帧覆盖的最底部瓦片。</para>
    /// </summary>
    public int OriginTileY { get; set; }

    /// <summary>
    /// <para>Width in tiles.</para>
    /// <para>宽度（瓦片）。</para>
    /// </summary>
    public int WidthTiles { get; set; }

    /// <summary>
    /// <para>Height in tiles.</para>
    /// <para>高度（瓦片）。</para>
    /// </summary>
    public int HeightTiles { get; set; }

    /// <summary>
    /// <para>
    /// RGBA8 pixels in top-to-bottom row order. These pixels are used by the render-side
    /// light composite; open-sky cells are left white so the sky is not darkened twice.
    /// </para>
    /// <para>
    /// 按从上到下排列的 RGBA8 像素。这些像素供渲染侧光照合成使用；开阔天空格保持白色，
    /// 避免天空被二次压暗。
    /// </para>
    /// </summary>
    public byte[] Pixels { get; set; } = [];

    /// <summary>
    /// <para>
    /// RGBA8 pixels used for gameplay light queries, such as monster spawn light checks.
    /// Unlike <see cref="Pixels"/>, open-sky cells keep their real day/night light level.
    /// </para>
    /// <para>
    /// 供玩法光照查询使用的 RGBA8 像素，例如怪物生成的光照检查。与 <see cref="Pixels"/>
    /// 不同，开阔天空格保留真实的昼夜光照等级。
    /// </para>
    /// </summary>
    public byte[] GameplayPixels { get; set; } = [];

    /// <summary>
    /// <para>Monotonically increasing frame version.</para>
    /// <para>单调递增的帧版本号。</para>
    /// </summary>
    public long Version { get; set; }

    /// <summary>
    /// <para>Whether this frame has no usable pixels.</para>
    /// <para>该帧是否没有可用像素。</para>
    /// </summary>
    public bool IsEmpty => WidthTiles <= 0 || HeightTiles <= 0 ||
                           Pixels.Length < WidthTiles * HeightTiles * 4 ||
                           GameplayPixels.Length < WidthTiles * HeightTiles * 4;
}

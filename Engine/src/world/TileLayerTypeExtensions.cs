namespace GlimmerWorks.Engine.World;

/// <summary>
/// <para>Helpers for <see cref="TileLayerType"/>.</para>
/// <para><see cref="TileLayerType"/> 的辅助方法。</para>
/// </summary>
public static class TileLayerTypeExtensions
{
    /// <summary>
    /// <para>Whether the value names exactly one layer, rather than a combination of flags.</para>
    /// <para>该值是否只表示一个图层，而不是多个图层的组合。</para>
    /// </summary>
    public static bool IsSingleLayer(this TileLayerType layer)
    {
        return layer is TileLayerType.BackGroud or TileLayerType.BackgroundDecoration or TileLayerType.Ground;
    }
}

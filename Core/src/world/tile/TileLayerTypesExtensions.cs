namespace GlimmerWorks.Core.World.Tile;

/// <summary>
/// <para>Helpers for <see cref="TileLayerTypes"/>.</para>
/// <para><see cref="TileLayerTypes"/> 的辅助方法。</para>
/// </summary>
public static class TileLayerTypesExtensions
{
    private static readonly TileLayerTypes[] LayerValues = Enum.GetValues<TileLayerTypes>();

    /// <summary>
    /// <para>Whether the value names exactly one layer, rather than a combination of flags.</para>
    /// <para>该值是否只表示一个图层，而不是多个图层的组合。</para>
    /// </summary>
    public static bool IsSingleLayer(this TileLayerTypes layer)
    {
        return LayerValues.Contains(layer);
    }
}

using GlimmerWorks.Core.Mods;
using GlimmerWorks.Core.Mods.Resources;
using GlimmerWorks.Core.Mods.Resources.Item;

namespace GlimmerWorks.Core.Items;

/// <summary>
/// <para>Helpers for converting item resources into runtime item forms.</para>
/// <para>把物品资源转换为运行时物品形式的辅助方法。</para>
/// </summary>
public static class ItemResourceExtensions
{
    private const string TileItemSuffix = "_item";

    /// <summary>
    /// <para>
    /// Resolve the tile placed by a tile item. Tile items use the tile resource id
    /// directly, or the tile resource id with a trailing <c>_item</c> suffix.
    /// </para>
    /// <para>
    /// 解析瓦片物品会放置的瓦片。瓦片物品直接使用瓦片资源 ID，或使用带
    /// <c>_item</c> 后缀的瓦片资源 ID。
    /// </para>
    /// </summary>
    public static ResourceRef? GetTileReference(this ItemResource item)
    {
        var tileId = item.ResourceId.EndsWith(TileItemSuffix, StringComparison.Ordinal)
            ? item.ResourceId[..^TileItemSuffix.Length]
            : item.ResourceId;
        if (string.IsNullOrEmpty(tileId))
        {
            return null;
        }

        return new ResourceRef
        {
            RequesterPackId = item.PackId,
            TargetPackId = item.PackId,
            ResourceType = "tile",
            ResourceId = tileId
        };
    }
}

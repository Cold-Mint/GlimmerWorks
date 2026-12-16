using GlimmerWorks.Engine.Attributes;
using GlimmerWorks.Engine.Items;
using JetBrains.Annotations;

namespace GlimmerWorks.Engine.Mods.Resources;

/// <summary>
/// <para>An item definition that places a tile when used.</para>
/// <para>使用时放置瓦片的物品定义。</para>
/// </summary>
[UsedImplicitly]
[DataPackResource("tile_item")]
public class TileItemResource : ItemResource
{
    public TileItemResource()
    {
        // Placing a tile consumes the placed item unless data explicitly opts out.
        // 放置瓦片默认消耗一个物品，除非数据显式关闭。
        Consumable = true;
        Action = ItemActions.Secondary;
    }
}

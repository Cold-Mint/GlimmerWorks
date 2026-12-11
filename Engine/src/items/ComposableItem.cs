using GlimmerWorks.Engine.Mods.Resources;

namespace GlimmerWorks.Engine.Items;

/// <summary>
/// <para>An item that can contain ability items.</para>
/// <para>可以容纳能力物品的可组合物品。</para>
/// </summary>
public class ComposableItem(ItemResource resource, ItemStatus itemStatus)
    : BaseItem<ItemResource>(resource, itemStatus)
{
}

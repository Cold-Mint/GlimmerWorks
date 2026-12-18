using GlimmerWorks.Core.Mods.Resources;
using GlimmerWorks.Core.Mods.Resources.Item;

namespace GlimmerWorks.Core.Items.Types;

/// <summary>
/// <para>A runtime item for data-driven item definitions without a specialised runtime type.</para>
/// <para>没有专用运行时类型的数据驱动物品所使用的运行时物品。</para>
/// </summary>
internal class BasicItem(ItemResource resource, ItemStatus itemStatus)
    : BaseItem<ItemResource>(resource, itemStatus)
{
}

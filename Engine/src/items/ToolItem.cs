using GlimmerWorks.Engine.Mods.Resources;

namespace GlimmerWorks.Engine.Items;

/// <summary>
/// <para>A runtime item for tool resources that need no special behaviour.</para>
/// <para>不需要特殊行为的工具资源对应的运行时物品。</para>
/// </summary>
public class ToolItem(ToolItemResource resource, ItemStatus itemStatus)
    : BaseItem<ToolItemResource>(resource, itemStatus)
{
}

using GlimmerWorks.Core.Attributes;
using GlimmerWorks.Core.Items;
using GlimmerWorks.Core.Items.Abilities;
using GlimmerWorks.Core.Mods.Resources;
using GlimmerWorks.Core.Mods.Resources.Item;

namespace GlimmerWorks.Core.Items.Types;

/// <summary>
/// <para>FoodItem</para>
/// <para>可使用物品</para>
/// </summary>
/// <param name="resource"></param>
/// <param name="itemStatus"></param>
[Item<FoodItemResource>]
internal class FoodItem(FoodItemResource resource, ItemStatus itemStatus)
    : AbilityItem<FoodItemResource>(resource, itemStatus)
{

    protected override bool DoAbilityUse(AppContext appContext, ItemUseContext context)
    {
        return false;
    }
}
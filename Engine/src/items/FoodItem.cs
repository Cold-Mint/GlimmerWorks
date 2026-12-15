using GlimmerWorks.Engine.Items.Abilities;
using GlimmerWorks.Engine.Mods.Resources;

namespace GlimmerWorks.Engine.Items;

/// <summary>
/// <para>FoodItem</para>
/// <para>可使用物品</para>
/// </summary>
/// <param name="resource"></param>
/// <param name="itemStatus"></param>
public class FoodItem(FoodItemResource resource, ItemStatus itemStatus)
    : AbilityItem<FoodItemResource>(resource, itemStatus)
{
    protected override ItemActions GetFocusedItemActions()
    {
        return ItemActions.Secondary;
    }


    protected override bool DoAbilityUse(AppContext appContext, ItemUseContext context)
    {
        return false;
    }
}
using GlimmerWorks.Core.Attributes;
using GlimmerWorks.Core.Items;
using JetBrains.Annotations;

namespace GlimmerWorks.Core.Mods.Resources.Item;

/// <summary>
/// <para>An edible item that restores hunger when used.</para>
/// <para>可食用物品，使用后恢复饥饿度。</para>
/// </summary>
[UsedImplicitly]
[DataPackResource("food_item")]
public class FoodItemResource : AbilityItemResource
{
    public FoodItemResource()
    {
        MaxDurability = 0.0F;
        Action = ItemActions.Secondary;
    }
}

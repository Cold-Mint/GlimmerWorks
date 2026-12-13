using GlimmerWorks.Engine.Log;
using GlimmerWorks.Engine.Mods.Resources;

namespace GlimmerWorks.Engine.Items;

/// <summary>
/// <para>A runtime edible item. It asks the game layer to restore the user's hunger and
/// consumes one item when at least some hunger was restored.</para>
/// <para>可食用物品的运行时实例。它请求游戏层恢复使用者的饥饿度，并在实际恢复后消耗一个物品。</para>
/// </summary>
public class FoodItem(FoodItemResource resource, ItemStatus itemStatus)
    : BaseItem<FoodItemResource>(resource, itemStatus)
{
    protected override bool DoUse(AppContext appContext, ItemUseContext context)
    {
        if (!context.MainAction)
        {
            return false;
        }

        // Eating is a continuous action while the use button is held, so respect the
        // item's cooldown instead of consuming the whole stack in a few ticks.
        // 按住使用键时吃食物会持续触发，因此需要遵守冷却，避免几 Tick 内吃掉整组。
        if (context.TryUseCooldown != null &&
            !context.TryUseCooldown(System.Math.Max(0, Resource.EatCooldownTicks)))
        {
            return false;
        }

        var restored = context.AdjustHunger?.Invoke(MathF.Max(0.0F, Resource.HungerRestore)) ?? 0.0F;
        if (restored <= 0.0F)
        {
            // The creature is full, so the food is not consumed.
            // 生物已经吃饱，因此不消耗食物。
            return false;
        }

        // Inventory removal is handled by the generic Consumable flag.
        // 物品栏移除由通用的 Consumable 标记处理。
        LogCat.Info($"[Food] ate item={Definition.ResourceId} hunger+{restored:F1}");
        return true;
    }
}

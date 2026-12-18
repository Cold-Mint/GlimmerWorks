using GlimmerWorks.Core.Mods.Resources;
using GlimmerWorks.Core.Mods.Resources.Item;

namespace GlimmerWorks.Core.Items.Abilities;

/// <summary>
/// <para>Non-generic base for runtime items that provide an ability.</para>
/// <para>提供能力的运行时物品的非泛型基类。</para>
/// </summary>
internal abstract class AbilityItem(AbilityItemResource resource, ItemStatus itemStatus)
    : BaseItem<AbilityItemResource>(resource, itemStatus)
{
    protected sealed override bool DoUse(AppContext appContext, ItemUseContext context)
    {
        if (!ItemResource.CanUseAlone)
        {
            return false;
        }

        return DoAbilityUse(appContext, context);
    }


    /// <summary>
    /// <para>Use this ability while it is inserted into a composable item.</para>
    /// <para>在该能力物品被放入可组合物品后使用它。</para>
    /// </summary>
    /// <summary>
    /// <para>Run the concrete ability effect after the common checks passed.</para>
    /// <para>通用检查通过后执行具体能力效果。</para>
    /// </summary>
    protected abstract bool DoAbilityUse(AppContext appContext, ItemUseContext context);

    public sealed override bool OnComposedUse(AppContext appContext, ItemUseContext context)
    {
        //No cooling check is needed here. Once an ability item is placed inside a composable item, the item’s cooling is determined by the composable item.
        //这里不需要检查冷却，当能力物品被放入可组合物品内后，物品的冷却由可组合物品决定。
        if (!CheckItemStatus(context))
        {
            return false;
        }

        if (!DoAbilityUse(appContext, context))
        {
            return false;
        }

        if (HasDurability)
        {
            ConsumeDurability(ItemResource.DurabilityPerUse, context.GlobalTick);
        }

        return true;
    }
}

/// <summary>
/// <para>Strongly typed base for runtime items that provide an ability.</para>
/// <para>提供能力的运行时物品的强类型基类。</para>
/// </summary>
internal abstract class AbilityItem<T>(T resource, ItemStatus itemStatus)
    : AbilityItem(resource, itemStatus) where T : AbilityItemResource
{
    /// <summary>
    /// <para>The strongly typed ability definition.</para>
    /// <para>强类型的能力定义。</para>
    /// </summary>
    protected T Resource => (T)Definition;
}
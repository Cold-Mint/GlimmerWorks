using GlimmerWorks.Engine.Mods.Resources;

namespace GlimmerWorks.Engine.Items.Abilities;

/// <summary>
/// <para>Non-generic base for runtime items that provide an ability.</para>
/// <para>提供能力的运行时物品的非泛型基类。</para>
/// </summary>
public abstract class AbilityItem(AbilityItemResource resource, ItemStatus itemStatus)
    : BaseItem<AbilityItemResource>(resource, itemStatus)
{
    protected override bool DoUse(AppContext appContext, ItemUseContext context)
    {
        if (!Resource.CanUseAlone)
        {
            return false;
        }

        if (context.Cooldowns == null ||
            !context.Cooldowns.TryUse(this, context.CurrentTick, Resource.CooldownTicks))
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

    public override bool OnComposedUse(AppContext appContext, ItemUseContext context)
    {
        if (ItemStatus.Count <= 0 ||
            (HasDurability && Durability <= 0.0F))
        {
            return false;
        }

        if (!GetFocusedItemActions().HasFlag(context.ItemAction))
        {
            return false;
        }

        if (context.Cooldowns == null ||
            !context.Cooldowns.TryUse(this, context.CurrentTick, Resource.CooldownTicks))
        {
            return false;
        }

        if (!DoAbilityUse(appContext, context))
        {
            return false;
        }

        if (HasDurability)
        {
            ConsumeDurability(Resource.DurabilityPerUse, context.CurrentTick);
        }

        return true;
    }
}

/// <summary>
/// <para>Strongly typed base for runtime items that provide an ability.</para>
/// <para>提供能力的运行时物品的强类型基类。</para>
/// </summary>
public abstract class AbilityItem<T>(T resource, ItemStatus itemStatus)
    : AbilityItem(resource, itemStatus) where T : AbilityItemResource
{
    /// <summary>
    /// <para>The strongly typed ability definition.</para>
    /// <para>强类型的能力定义。</para>
    /// </summary>
    protected new T Resource => (T)Definition;
}
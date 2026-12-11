using GlimmerWorks.Engine.Mods.Resources;

namespace GlimmerWorks.Engine.Items;

/// <summary>
/// <para>Base runtime item for resources that provide an ability.</para>
/// <para>提供能力的资源所对应的运行时物品基类。</para>
/// </summary>
public abstract class AbilityItem<T>(T resource, ItemStatus itemStatus)
    : BaseItem<T>(resource, itemStatus) where T : AbilityItemResource
{
    /// <summary>
    /// <para>
    /// Apply common ability rules before delegating to the concrete ability.
    /// </para>
    /// <para>
    /// 在交给具体能力实现之前应用通用能力规则。
    /// </para>
    /// </summary>
    protected sealed override bool DoUse(AppContext appContext, ItemUseContext context)
    {
        if (!Resource.CanUseAlone)
        {
            return false;
        }

        if (context.TryUseCooldown?.Invoke(Resource.CooldownTicks) != true)
        {
            return false;
        }

        return DoAbilityUse(appContext, context);
    }

    /// <summary>
    /// <para>Run the concrete ability effect after the common checks passed.</para>
    /// <para>通用检查通过后执行具体能力效果。</para>
    /// </summary>
    protected abstract bool DoAbilityUse(AppContext appContext, ItemUseContext context);
}

using GlimmerWorks.Engine.Mods.Resources;

namespace GlimmerWorks.Engine.Items;

/// <summary>
/// <para>
/// Base runtime item for passive ability modules. Passive modules contribute data to
/// active modules in the same composable item and never trigger an effect on their own.
/// </para>
/// <para>
/// 被动能力模块的运行时基类。被动模块为同一可组合物品中的主动模块提供数据，自己不会
/// 触发效果。
/// </para>
/// </summary>
public abstract class PassiveAbilityItem(AbilityItemResource resource, ItemStatus itemStatus)
    : AbilityItem(resource, itemStatus)
{
    protected override bool DoUse(AppContext appContext, ItemUseContext context)
    {
        return false;
    }

    protected override bool DoAbilityUse(AppContext appContext, ItemUseContext context)
    {
        return false;
    }

    public override bool OnComposedUse(AppContext appContext, ItemUseContext context)
    {
        return false;
    }
}

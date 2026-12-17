using GlimmerWorks.Engine.Mods.Resources;

namespace GlimmerWorks.Engine.Items.Abilities.Control;

/// <summary>
/// <para>EndScopeAbility</para>
/// <para>结束作用域能力</para>
/// </summary>
/// <param name="resource"></param>
/// <param name="itemStatus"></param>
public class EndScopeAbility(EndScopeResource resource, ItemStatus itemStatus)
    : AbilityItem<EndScopeResource>(resource, itemStatus)
{
    protected override bool DoAbilityUse(AppContext appContext, ItemUseContext context)
    {
        var stack = context.DecorationAbilityItem;
        if (stack.Count <= 1)
        {
            return false;
        }
        stack.Pop();
        return true;
    }
}
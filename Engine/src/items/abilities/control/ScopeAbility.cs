using GlimmerWorks.Engine.Mods.Resources;

namespace GlimmerWorks.Engine.Items.Abilities.Control;

/// <summary>
/// <para>ScopeAbility</para>
/// <para>作用域能力</para>
/// </summary>
/// <param name="resource"></param>
/// <param name="itemStatus"></param>
public class ScopeAbility(ScopeResource resource, ItemStatus itemStatus)
    : AbilityItem<ScopeResource>(resource, itemStatus)
{
    protected override bool DoAbilityUse(AppContext appContext, ItemUseContext context)
    {
        var stack = context.DecorationAbilityItem;
        stack.Push([]);
        return true;
    }
}
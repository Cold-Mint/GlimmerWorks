using GlimmerWorks.Engine.Items;
using GlimmerWorks.Engine.Items.Abilities;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Game.World;
using AppContext = GlimmerWorks.Engine.AppContext;

namespace GlimmerWorks.Game.Items;

/// <summary>
/// <para>Passive runtime ability item that plays its configured sound when the composable item is used successfully.</para>
/// <para>被动运行时能力物品，在其所属可组合物品成功使用时播放配置的音效。</para>
/// </summary>
public sealed class UseSoundAbilityItem(UseSoundAbilityResource resource, ItemStatus itemStatus)
    : AbilityItem<UseSoundAbilityResource>(resource, itemStatus)
{
    public new UseSoundAbilityResource Resource => (UseSoundAbilityResource)Definition;

    protected override ItemActions GetFocusedItemActions()
    {
        return Resource.Action;
    }

    protected override bool DoAbilityUse(AppContext appContext, ItemUseContext context)
    {
        if (Resource.Sound.IsValid && context.World is GameWorldContext world)
        {
            world.Audio.PlaySound2D(Resource.Sound);
        }

        return true;
    }
}
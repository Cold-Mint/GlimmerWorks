using System.Numerics;
using GlimmerWorks.Core.Log;
using GlimmerWorks.Core.Math;
using GlimmerWorks.Core.Mods;
using GlimmerWorks.Core.Mods.Resources;
using GlimmerWorks.Core.Mods.Resources.Projectile;

namespace GlimmerWorks.Core.Items.Abilities;

/// <summary>
/// <para>A runtime projectile ability item, such as a pistol.</para>
/// <para>运行时远程能力物品，例如手枪。</para>
/// </summary>
internal class LauncherAbilityItem(LauncherAbilityItemResource resource, ItemStatus itemStatus)
    : AbilityItem<LauncherAbilityItemResource>(resource, itemStatus)
{
    protected override bool DoAbilityUse(AppContext appContext, ItemUseContext context)
    {
        return false;
    }
}
using GlimmerWorks.Engine.Items;
using GlimmerWorks.Engine.Mods.Resources;

namespace GlimmerWorks.Game.Items;

/// <summary>
/// <para>Runtime passive module that plays a sound when its composable item is used.</para>
/// <para>可组合物品使用时播放音效的运行时被动模块。</para>
/// </summary>
public sealed class UseSoundModuleItem(UseSoundModuleItemResource resource, ItemStatus itemStatus)
    : PassiveAbilityItem(resource, itemStatus)
{
    public new UseSoundModuleItemResource Resource => (UseSoundModuleItemResource)Definition;
}

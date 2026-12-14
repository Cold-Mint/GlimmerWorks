using GlimmerWorks.Engine.Items;
using GlimmerWorks.Game.World;

namespace GlimmerWorks.Game.Items;

/// <summary>
/// <para>Plays every use-sound module installed in the currently used composable item.</para>
/// <para>播放当前使用的可组合物品中安装的全部使用时音效模块。</para>
/// </summary>
public static class ItemUseSoundService
{
    public static void Play(GameWorldContext world, ItemUseContext context)
    {
        foreach (var module in context.ComposedAbilities.OfType<UseSoundModuleItem>())
        {
            if (module.Resource.Sound.IsValid)
            {
                world.Audio.PlaySound2D(module.Resource.Sound);
            }
        }
    }
}

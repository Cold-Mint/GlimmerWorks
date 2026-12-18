using GlimmerWorks.Core.Mods.Resources;
using GlimmerWorks.Core.Mods.Resources.Item;

namespace GlimmerWorks.Core.Items.Types;
/// <summary>
/// <para>Instantly removes wire tiles from the configured overlay layer and rolls their loot.</para>
/// <para>瞬间拆除指定覆盖层上的导线，并生成其战利品掉落。</para>
/// </summary>
internal class WireCutterItem(WireCutterItemResource resource, ItemStatus itemStatus)
    : BaseItem<WireCutterItemResource>(resource, itemStatus)
{
    protected override int GetUseCooldownTicks()
    {
        return 2;
    }

    protected override bool DoUse(AppContext appContext, ItemUseContext context)
    {
        throw new NotImplementedException();
    }

}
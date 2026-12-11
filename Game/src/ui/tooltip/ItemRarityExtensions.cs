using GlimmerWorks.Engine.Mods.Resources;

namespace GlimmerWorks.Game.Ui.Tooltip;

/// <summary>
/// <para>Maps engine item rarity to tooltip text styles.</para>
/// <para>把引擎的物品稀有度映射为 Tooltip 文本样式。</para>
/// </summary>
public static class ItemRarityExtensions
{
    public static TooltipTextStyle ToTooltipTextStyle(this ItemRarity rarity)
    {
        return rarity switch
        {
            ItemRarity.Poor => TooltipTextStyle.Poor,
            ItemRarity.Common => TooltipTextStyle.Common,
            ItemRarity.Uncommon => TooltipTextStyle.Uncommon,
            ItemRarity.Rare => TooltipTextStyle.Rare,
            ItemRarity.Epic => TooltipTextStyle.Epic,
            ItemRarity.Legendary => TooltipTextStyle.Legendary,
            ItemRarity.Mythic => TooltipTextStyle.Mythic,
            _ => TooltipTextStyle.Normal
        };
    }
}

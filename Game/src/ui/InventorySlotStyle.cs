using FontStashSharp;

namespace GlimmerWorks.Game.Ui;

/// <summary>
/// <para>Shared sizing and colors for hotbar/backpack slots.</para>
/// <para>快捷栏与背包槽位共用的尺寸和颜色。</para>
/// </summary>
public static class InventorySlotStyle
{
    public const int SlotSize = 56;
    public const int SlotSpacing = 8;
    public const int IconSize = 30;

    public static FSColor SlotBackground => new(0, 0, 0, 160);
}

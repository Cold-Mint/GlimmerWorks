using FontStashSharp;
using GlimmerWorks.Game.Items;
using GlimmerWorks.Game.Ui;
using GlimmerWorks.Game.Ui.Theme;
using GlimmerWorks.Game.Ui.Tooltip;
using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;
using GlimmerWorks.Engine.Items;

namespace GlimmerWorks.Game.Widgets;

/// <summary>
/// <para>
/// One reusable inventory slot widget: background, item icon, count label, tooltip and
/// optional drag-and-drop registration.
/// </para>
/// <para>
/// 可复用的物品槽控件：背景、物品图标、数量、Tooltip，以及可选的拖拽注册。
/// </para>
/// </summary>
public sealed class ItemSlot : Panel
{
    private readonly GameTheme _theme;
    private readonly Panel _iconHost;
    private readonly Label _countLabel;

    public ItemSlot(GameTheme theme)
    {
        _theme = theme;
        Width = theme.SlotSize;
        Height = theme.SlotSize;
        Background = new SolidBrush(theme.SlotBackground);
        MouseCursor = MouseCursorType.Hand;

        _iconHost = new Panel
        {
            Width = theme.SlotIconSize,
            Height = theme.SlotIconSize,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        _countLabel = new Label(theme)
        {
            Text = string.Empty,
            Font = theme.GetFont(ThemeFontKind.Tiny),
            TextColor = new FSColor(255, 255, 255),
            MinHeight = 0,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(0, 0, 4, 1)
        };

        Widgets.Add(_iconHost);
        Widgets.Add(_countLabel);
    }

    /// <summary>
    /// <para>Update the icon, count and tooltip from an item stack.</para>
    /// <para>根据物品堆叠更新图标、数量和 Tooltip。</para>
    /// </summary>
    public void SetStack(GameAppContext appContext, ItemStack? stack)
    {
        _iconHost.Widgets.Clear();
        var icon = ItemIconFactory.Create(appContext, stack, _theme.SlotIconSize);
        if (icon != null)
        {
            _iconHost.Widgets.Add(icon);
        }

        _countLabel.Text = stack is { Count: > 1 } ? $"x{stack.Count}" : string.Empty;
        if (stack == null)
        {
            _countLabel.Tooltip = string.Empty;
            _iconHost.Tooltip = string.Empty;
            Tooltip = string.Empty;
        }
        else
        {
            var itemResource = stack.Resolve(appContext);
            if (itemResource == null)
            {
                _countLabel.Tooltip = string.Empty;
                _iconHost.Tooltip = string.Empty;
                Tooltip = string.Empty;
                return;
            }

            var advancedTooltipData = new AdvancedTooltipData();
            advancedTooltipData.AdvancedTooltipItemList.Add(new AdvancedTooltipItem
            {
                Text = itemResource.GetDisplayName(appContext),
                Style = itemResource.ItemRarity.ToTooltipTextStyle()
            });
            var toolTip = advancedTooltipData.ToToolTip();
            _countLabel.Tooltip = toolTip;
            _iconHost.Tooltip = toolTip;
            Tooltip = toolTip;
        }
    }

    /// <summary>
    /// <para>Register this widget as a drag source/target for a slot reference.</para>
    /// <para>把该控件注册为某个槽位引用的拖拽源/目标。</para>
    /// </summary>
    public void Bind(InventoryDragController dragController, InventorySlotRef slotRef)
    {
        dragController.RegisterSlot(slotRef, this);
        TouchDown += (_, _) => dragController.BeginDrag(slotRef);
        TouchUp += (_, _) => dragController.EndDrag();
    }

    /// <summary>
    /// <para>Remove this widget from the drag controller.</para>
    /// <para>从拖拽控制器中移除该控件。</para>
    /// </summary>
    public void Unbind(InventoryDragController dragController, InventorySlotRef slotRef)
    {
        dragController.UnregisterSlot(slotRef, this);
    }

    /// <summary>
    /// <para>Apply the hotbar selected-state colors.</para>
    /// <para>应用快捷栏选中状态的颜色。</para>
    /// </summary>
    public void SetSelected(FSColor background, FSColor countColor)
    {
        Background = new SolidBrush(background);
        _countLabel.TextColor = countColor;
    }
}

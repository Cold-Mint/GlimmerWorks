using FontStashSharp;
using GlimmerWorks.Game.Items;
using GlimmerWorks.Game.Ui;
using GlimmerWorks.Game.Ui.Theme;
using GlimmerWorks.Game.Ui.Tooltip;
using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;
using GlimmerWorks.Engine.Items;
using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Engine.Mods.Resources;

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
    private readonly Panel _durabilityBar;
    private readonly Panel _durabilityFill;
    private BaseItem? _stack;
    private float _lastDurabilityRatio = -1.0F;

    private static readonly SolidBrush DurabilityHighBrush = new(new FSColor(80, 220, 100));
    private static readonly SolidBrush DurabilityMediumBrush = new(new FSColor(255, 200, 60));
    private static readonly SolidBrush DurabilityLowBrush = new(new FSColor(255, 80, 80));
    private static readonly SolidBrush DurabilityBackgroundBrush = new(new FSColor(0, 0, 0, 180));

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
            Margin = new Thickness(0, 0, 4, 7)
        };

        _durabilityBar = new Panel
        {
            Width = Math.Max(1, theme.SlotSize - 10),
            Height = 4,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(0, 0, 0, 3),
            Background = DurabilityBackgroundBrush,
            Visible = false
        };
        _durabilityFill = new Panel
        {
            Width = 0,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Stretch,
            Background = DurabilityHighBrush
        };
        _durabilityBar.Widgets.Add(_durabilityFill);

        Widgets.Add(_iconHost);
        Widgets.Add(_countLabel);
        Widgets.Add(_durabilityBar);
    }

    /// <summary>
    /// <para>Update the icon, count and tooltip from an item stack.</para>
    /// <para>根据物品堆叠更新图标、数量和 Tooltip。</para>
    /// </summary>
    public void SetStack(GameAppContext appContext, BaseItem? stack)
    {
        SetStack(appContext, stack, stack?.GetMaterialLayers());
    }

    /// <summary>
    /// <para>Update the icon, count and tooltip, optionally overriding the icon layers.</para>
    /// <para>更新图标、数量和 Tooltip，可以覆盖图标使用的材质图层。</para>
    /// </summary>
    public void SetStack(GameAppContext appContext, BaseItem? item,
        IReadOnlyList<MaterialLayer>? materialLayers)
    {
        _stack = item;
        _lastDurabilityRatio = -1.0F;
        _iconHost.Widgets.Clear();
        var icon = item == null
            ? null
            : ItemIconFactory.Create(appContext, materialLayers ?? item.GetMaterialLayers(),
                _theme.SlotIconSize);
        if (icon != null)
        {
            _iconHost.Widgets.Add(icon);
        }

        _countLabel.Text = item is { Count: > 1 } ? $"x{item.Count}" : string.Empty;
        if (item == null)
        {
            _countLabel.Tooltip = string.Empty;
            _iconHost.Tooltip = string.Empty;
            Tooltip = string.Empty;
        }
        else
        {
            var itemResource = item.Definition;
            var advancedTooltipData = new AdvancedTooltipData();
            advancedTooltipData.AdvancedTooltipItemList.Add(new AdvancedTooltipItem
            {
                Text = item.GetDisplayName(appContext),
                Style = itemResource.ItemRarity.ToTooltipTextStyle(),
                LineBreak = true
            });
            AddDescriptionLine(appContext, advancedTooltipData, itemResource);
            AddDurabilityLine(advancedTooltipData, item);
            AddTagLine(appContext, advancedTooltipData, itemResource);
            if (item is ComposableItem composableItem)
            {
                foreach (var abilityItem in composableItem.Abilities)
                {
                    var abilityItemResource = abilityItem.Definition;
                    advancedTooltipData.AdvancedTooltipItemList.Add(new AdvancedTooltipItem
                    {
                        Text = abilityItem.GetDisplayName(appContext),
                        Style = abilityItemResource.ItemRarity.ToTooltipTextStyle(),
                        Size = ThemeFontKind.Tiny,
                        LineBreak = true
                    });
                    AddDescriptionLine(appContext, advancedTooltipData, abilityItemResource);
                    AddDurabilityLine(advancedTooltipData, abilityItem);
                    AddTagLine(appContext, advancedTooltipData, abilityItemResource);
                }
            }

            var toolTip = advancedTooltipData.ToToolTip();
            _countLabel.Tooltip = toolTip;
            _iconHost.Tooltip = toolTip;
            Tooltip = toolTip;
        }

        UpdateDurability();
    }

    /// <summary>
    /// <para>Refresh only the durability bar from the current stack.</para>
    /// <para>仅根据当前堆叠刷新耐久度条。</para>
    /// </summary>
    public void UpdateDurability()
    {
        if (_stack is not { HasDurability: true } || _stack.MaxDurability <= 0.0F)
        {
            _durabilityBar.Visible = false;
            _lastDurabilityRatio = -1.0F;
            return;
        }

        var ratio = Math.Clamp(_stack.Durability / _stack.MaxDurability, 0.0F, 1.0F);
        if (MathF.Abs(ratio - _lastDurabilityRatio) <= 0.0001F &&
            _durabilityBar.Visible)
        {
            return;
        }

        _lastDurabilityRatio = ratio;
        var innerWidth = Math.Max(1, _theme.SlotSize - 10);
        _durabilityBar.Visible = true;
        _durabilityFill.Width = Math.Max(1, (int)MathF.Round(innerWidth * ratio));
        _durabilityFill.Background = GetDurabilityBrush(ratio);
    }

    private static void AddDescriptionLine(GameAppContext appContext, AdvancedTooltipData tooltipData,
        ItemResource itemResource)
    {
        if (!itemResource.Description.IsValid)
        {
            return;
        }

        var description = appContext.DataRepository.Get<StringResource>(itemResource.Description);
        if (description == null || string.IsNullOrWhiteSpace(description.Value))
        {
            return;
        }

        tooltipData.AdvancedTooltipItemList.Add(new AdvancedTooltipItem
        {
            Text = description.Value,
            Style = TooltipTextStyle.Normal,
            Size = ThemeFontKind.Tiny,
            LineBreak = true
        });
    }

    private static void AddDurabilityLine(AdvancedTooltipData tooltipData, BaseItem item)
    {
        if (!item.HasDurability)
        {
            return;
        }

        var ratio = item.MaxDurability <= 0.0F
            ? 0.0F
            : Math.Clamp(item.Durability / item.MaxDurability, 0.0F, 1.0F);
        tooltipData.AdvancedTooltipItemList.Add(new AdvancedTooltipItem
        {
            Text = $"{MathF.Round(ratio * 100.0F):0}%",
            Style = TooltipTextStyle.Poor,
            Size = ThemeFontKind.Tiny,
            LineBreak = true
        });
    }

    private static SolidBrush GetDurabilityBrush(float ratio)
    {
        return ratio switch
        {
            > 0.5F => DurabilityHighBrush,
            > 0.25F => DurabilityMediumBrush,
            _ => DurabilityLowBrush
        };
    }

    /// <summary>
    /// <para>Append a small gray line listing the item's tags.</para>
    /// <para>追加一行显示物品标签的小号灰色文本。</para>
    /// </summary>
    private static void AddTagLine(GameAppContext appContext, AdvancedTooltipData tooltipData,
        ItemResource itemResource)
    {
        if (itemResource.Tags.Count == 0)
        {
            return;
        }

        var tags = string.Join(", ", itemResource.Tags
            .Where(static tag => !string.IsNullOrWhiteSpace(tag))
            .Select(tag => appContext.GetTagDisplayName(tag)));
        if (tags.Length == 0)
        {
            return;
        }

        tooltipData.AdvancedTooltipItemList.Add(new AdvancedTooltipItem
        {
            Text = appContext.Localizer["item.tags", tags].Value,
            Style = TooltipTextStyle.Poor,
            Size = ThemeFontKind.Tiny,
            LineBreak = true
        });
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
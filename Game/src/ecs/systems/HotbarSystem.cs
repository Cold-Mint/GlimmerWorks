using FontStashSharp;
using GlimmerWorks.Game.Graphics.Rendering;
using GlimmerWorks.Game.Items;
using GlimmerWorks.Game.Ui;
using GlimmerWorks.Game.Ui.Theme;
using GlimmerWorks.Game.Widgets;
using GlimmerWorks.Game.World;
using JetBrains.Annotations;
using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;
using Label = GlimmerWorks.Game.Widgets.Label;

namespace GlimmerWorks.Game.Ecs.systems;

/// <summary>
/// <para>HotbarSystem</para>
/// <para>显示左上角的 9 格方形快捷栏，并在悬停时显示物品提示。</para>
/// </summary>
[UsedImplicitly]
public class HotbarSystem : GameSystem
{
    private readonly List<Panel> _slotPanels = [];
    private readonly List<Label> _countLabels = [];

    private Panel? _overlay;
    private HorizontalStackPanel? _slotStack;
    private int _revision = -1;
    private int _selectedIndex = -1;

    public override int Order => 950;

    public Widget? Overlay => _overlay;

    public override void OnAttach(GlimmerWorks.Engine.World.WorldContext worldContext)
    {
        base.OnAttach(worldContext);
        if (_overlay != null)
        {
            return;
        }

        _overlay = new PassthroughPanel
        {
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(16, 16, 0, 0)
        };
        _slotStack = new HorizontalStackPanel
        {
            Spacing = InventorySlotStyle.SlotSpacing,
            HorizontalAlignment = HorizontalAlignment.Left
        };
        _overlay.Widgets.Add(_slotStack);
        GameWorld.DragController.SetAreaVisible(InventoryArea.Hotbar, true);
    }

    public override void OnDraw(Renderer2D renderer)
    {
        if (_slotStack == null)
        {
            return;
        }

        var inventory = GameWorld.Inventory;
        if (_revision != inventory.Revision)
        {
            Rebuild(inventory);
        }

        if (_selectedIndex != inventory.SelectedIndex)
        {
            UpdateSelection(inventory.SelectedIndex);
        }
    }

    private void Rebuild(PlayerInventory inventory)
    {
        if (_slotStack == null)
        {
            return;
        }

        _slotStack.Widgets.Clear();
        _slotPanels.Clear();
        _countLabels.Clear();
        GameWorld.DragController.UnregisterArea(InventoryArea.Hotbar);

        var snapshot = inventory.GetHotbarSnapshot();
        for (var index = 0; index < PlayerInventory.HotbarSize; index++)
        {
            var stack = snapshot[index];
            var item = stack?.Resolve(AppContext);
            var name = item?.GetDisplayName(AppContext) ?? string.Empty;

            var icon = ItemIconFactory.Create(AppContext, stack, InventorySlotStyle.IconSize);

            var count = new Label(AppContext.Theme)
            {
                Text = stack is { Count: > 1 } ? $"x{stack.Count}" : string.Empty,
                Font = AppContext.Theme.GetFont(ThemeFontKind.Tiny),
                TextColor = new FSColor(255, 255, 255),
                MinHeight = 0,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0, 0, 4, 1)
            };

            var panel = new Panel
            {
                Width = InventorySlotStyle.SlotSize,
                Height = InventorySlotStyle.SlotSize,
                Background = new SolidBrush(InventorySlotStyle.SlotBackground)
            };
            var tooltip = stack != null && !string.IsNullOrEmpty(name)
                ? stack.Count > 1 ? $"{name} x{stack.Count}" : name
                : null;
            if (icon != null)
            {
                icon.Tooltip = tooltip;
                panel.Widgets.Add(icon);
            }

            count.Tooltip = tooltip;
            panel.Widgets.Add(count);
            panel.Tooltip = tooltip;

            var slotRef = new InventorySlotRef(InventoryArea.Hotbar, index);
            GameWorld.DragController.RegisterSlot(slotRef, panel);
            panel.TouchDown += (_, _) => GameWorld.DragController.BeginDrag(slotRef);
            panel.TouchUp += (_, _) => GameWorld.DragController.EndDrag();

            _slotStack.Widgets.Add(panel);
            _slotPanels.Add(panel);
            _countLabels.Add(count);
        }

        _revision = inventory.Revision;
        _selectedIndex = -1;
        UpdateSelection(inventory.SelectedIndex);
    }

    private void UpdateSelection(int selectedIndex)
    {
        for (var index = 0; index < _slotPanels.Count; index++)
        {
            var selected = index == selectedIndex;
            _slotPanels[index].Background = new SolidBrush(selected
                ? AppContext.Theme.Primary
                : InventorySlotStyle.SlotBackground);
            _countLabels[index].TextColor = selected
                ? AppContext.Theme.OnPrimary
                : new FSColor(255, 255, 255);
        }

        _selectedIndex = selectedIndex;
    }
}

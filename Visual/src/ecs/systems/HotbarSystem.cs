using FontStashSharp;
using GlimmerWorks.Visual.Graphics.Rendering;
using GlimmerWorks.Visual.Items;
using GlimmerWorks.Visual.Ui;
using GlimmerWorks.Visual.Ui.Theme;
using GlimmerWorks.Visual.Widgets;
using GlimmerWorks.Visual.World;
using JetBrains.Annotations;
using Myra.Graphics2D;
using Myra.Graphics2D.UI;

namespace GlimmerWorks.Visual.Ecs.systems;

/// <summary>
/// <para>HotbarSystem</para>
/// <para>显示左上角的 9 格方形快捷栏，并在悬停时显示物品提示。</para>
/// </summary>
[UsedImplicitly]
public class HotbarSystem : GameSystem
{
    private readonly List<ItemSlot> _slots = [];

    private Panel? _overlay;
    private HorizontalStackPanel? _slotStack;
    private int _revision = -1;
    private int _selectedIndex = -1;

    public override int Order => 950;

    public Widget? Overlay => _overlay;

    public override void OnAttach(GlimmerWorks.Core.World.WorldContext worldContext)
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
            Spacing = AppContext.Theme.SlotSpacing,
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

        foreach (var slot in _slots)
        {
            slot.UpdateDurability();
        }
    }

    private void Rebuild(PlayerInventory inventory)
    {
        if (_slotStack == null)
        {
            return;
        }

        _slotStack.Widgets.Clear();
        _slots.Clear();
        GameWorld.DragController.UnregisterArea(InventoryArea.Hotbar);

        var snapshot = inventory.GetHotbarSnapshot();
        for (var index = 0; index < PlayerInventory.HotbarSize; index++)
        {
            var slotRef = new InventorySlotRef(InventoryArea.Hotbar, index);
            var slot = new ItemSlot(AppContext.Theme);
            slot.Bind(GameWorld.DragController, slotRef);
            slot.SetStack(AppContext, snapshot[index]);

            _slotStack.Widgets.Add(slot);
            _slots.Add(slot);
        }

        _revision = inventory.Revision;
        _selectedIndex = -1;
        UpdateSelection(inventory.SelectedIndex);
    }

    private void UpdateSelection(int selectedIndex)
    {
        for (var index = 0; index < _slots.Count; index++)
        {
            var selected = index == selectedIndex;
            _slots[index].SetSelected(
                selected ? AppContext.Theme.Primary : AppContext.Theme.SlotBackground,
                selected ? AppContext.Theme.OnPrimary : new FSColor(255, 255, 255));
        }

        _selectedIndex = selectedIndex;
    }
}

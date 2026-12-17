using FontStashSharp;
using GlimmerWorks.Core.Mods.Resources;
using GlimmerWorks.Visual.Items;
using GlimmerWorks.Visual.Ui.Theme;
using GlimmerWorks.Visual.Widgets;
using GlimmerWorks.Visual.World;
using Myra.Graphics2D.UI;
using Label = GlimmerWorks.Visual.Widgets.Label;

namespace GlimmerWorks.Visual.Ui.Tools;

/// <summary>
/// <para>
/// The backpack page owns both its page grid and the player-inventory footer grid used by
/// the tool window. The grid construction logic lives here instead of in a separate
/// inventory-grid class.
/// </para>
/// <para>
/// 背包页同时持有页面网格和工具窗口底栏使用的玩家物品栏网格。网格构建逻辑直接放在
/// 这里，不再使用独立的物品网格类。
/// </para>
/// </summary>
public sealed class BackpackPage : IToolPage
{
    private readonly SlotGrid _pageGrid;
    private readonly SlotGrid _footerGrid;
    private readonly GameWorldContext _world;

    public BackpackPage(GameWorldContext world, GameAppContext appContext, string title, string hint)
    {
        _world = world;
        _pageGrid = new SlotGrid(world, appContext,
            includeHotbar: false, includeBackpack: true);
        _footerGrid = new SlotGrid(world, appContext,
            includeHotbar: true, includeBackpack: true);

        var content = new VerticalStackPanel { Spacing = 8 };
        content.Widgets.Add(new Label(appContext.Theme)
        {
            Text = hint,
            Font = appContext.Theme.GetFont(ThemeFontKind.Small),
            TextColor = new FSColor(190, 190, 190),
            MinHeight = 0,
            HorizontalAlignment = HorizontalAlignment.Left
        });
        content.Widgets.Add(_pageGrid.Root);

        Title = title;
        Content = content;
    }

    public string Id => "backpack";

    public string Title { get; }

    public int Order => 0;

    public Widget Content { get; }

    public IReadOnlyList<MaterialLayer> IconMaterialLayers => PageIcons.Backpack;

    public bool ShowInventoryFooter => false;

    public void OnShown()
    {
        ItemDurabilityService.UpdateBackpack(_world, _world.GlobalTick);
        _pageGrid.Update(force: true);
        _footerGrid.Update(force: true);
    }

    public void Update()
    {
        _pageGrid.Update();
    }

    /// <summary>
    /// <para>Create the footer grid shown by the tool window on non-backpack pages.</para>
    /// <para>创建工具窗口在非背包页显示的底部物品栏网格。</para>
    /// </summary>
    public Widget CreateFooter()
    {
        return _footerGrid.Root;
    }

    /// <summary>
    /// <para>Refresh the footer grid when its inventory revision changes.</para>
    /// <para>物品栏版本变化时刷新底部网格。</para>
    /// </summary>
    public void UpdateFooter()
    {
        _footerGrid.Update();
    }

    private sealed class SlotGrid
    {
        private readonly GameWorldContext _world;
        private readonly GameAppContext _appContext;
        private readonly List<ItemSlot> _slots = [];
        private readonly List<InventorySlotRef> _slotRefs = [];
        private int _revision = -1;

        public SlotGrid(GameWorldContext world, GameAppContext appContext,
            bool includeHotbar, bool includeBackpack)
        {
            _world = world;
            _appContext = appContext;

            Root = new VerticalStackPanel { Spacing = _appContext.Theme.SlotSpacing };

            if (includeHotbar)
            {
                AddRow(InventoryArea.Hotbar, 0, PlayerInventory.HotbarSize);
            }

            if (includeBackpack)
            {
                for (var row = 0; row < PlayerInventory.BackpackSize / 9; row++)
                {
                    AddRow(InventoryArea.Backpack, row * 9, 9);
                }
            }

            Update(force: true);
        }

        public VerticalStackPanel Root { get; }

        public void Update(bool force = false)
        {
            var revision = _world.Inventory.Revision;
            if (!force && revision == _revision)
            {
                return;
            }

            for (var index = 0; index < _slotRefs.Count; index++)
            {
                var slotRef = _slotRefs[index];
                var stack = _world.Inventory.GetSlot(slotRef);
                _slots[index].SetStack(_appContext, stack);
            }

            _revision = revision;
        }

        private void AddRow(InventoryArea area, int start, int count)
        {
            var rowPanel = new HorizontalStackPanel { Spacing = _appContext.Theme.SlotSpacing };
            for (var offset = 0; offset < count; offset++)
            {
                var slotRef = new InventorySlotRef(area, start + offset);
                var slot = new ItemSlot(_appContext.Theme);
                slot.Bind(_world.DragController, slotRef);

                rowPanel.Widgets.Add(slot);
                _slots.Add(slot);
                _slotRefs.Add(slotRef);
            }

            Root.Widgets.Add(rowPanel);
        }
    }
}

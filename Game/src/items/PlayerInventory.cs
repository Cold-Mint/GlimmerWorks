using GlimmerWorks.Engine.Items;
using GlimmerWorks.Engine.Mods.Resources;

namespace GlimmerWorks.Game.Items;

/// <summary>
/// <para>The player's 9-slot hotbar and 27-slot backpack.</para>
/// <para>玩家的 9 格快捷栏与 27 格背包。</para>
/// </summary>
public sealed class PlayerInventory : IItemStore
{
    public const int HotbarSize = 9;
    public const int BackpackSize = 27;

    private readonly object _sync = new();
    private readonly ItemContainer _hotbar = new(HotbarSize);
    private readonly ItemContainer _backpack = new(BackpackSize);

    private int _selectedIndex;
    private int _revision;

    /// <summary>
    /// <para>Increments whenever the slot contents change.</para>
    /// <para>槽位内容发生变化时递增。</para>
    /// </summary>
    public int Revision => Volatile.Read(ref _revision);

    public IReadOnlyList<BaseItem> GetStacks()
    {
        lock (_sync)
        {
            var result = new List<BaseItem>(HotbarSize + BackpackSize);
            result.AddRange(_hotbar.GetStacks());
            result.AddRange(_backpack.GetStacks());
            return result;
        }
    }

    /// <summary>
    /// <para>Selected hotbar slot, 0..8. Key 1..9 selects slots 0..8.</para>
    /// <para>当前快捷栏槽位，范围 0..8。数字键 1..9 对应槽位 0..8。</para>
    /// </summary>
    public int SelectedIndex
    {
        get => Volatile.Read(ref _selectedIndex);
        set => Volatile.Write(ref _selectedIndex, Math.Clamp(value, 0, HotbarSize - 1));
    }

    /// <summary>
    /// <para>The selected hotbar item stack, or <c>null</c> when the slot is empty.</para>
    /// <para>当前选中的快捷栏物品，空槽时返回 <c>null</c>。</para>
    /// </summary>
    public BaseItem? SelectedItem
    {
        get
        {
            lock (_sync)
            {
                return _hotbar.GetSlot(SelectedIndex);
            }
        }
    }

    public void Clear()
    {
        lock (_sync)
        {
            _hotbar.Clear();
            _backpack.Clear();
            Volatile.Write(ref _selectedIndex, 0);
            IncrementRevision();
        }
    }

    public void SetHotbarSlot(int index, BaseItem? stack)
    {
        if (index is < 0 or >= HotbarSize)
        {
            return;
        }

        lock (_sync)
        {
            _hotbar.SetSlot(index, stack);
            IncrementRevision();
        }
    }

    public void SetBackpackSlot(int index, BaseItem? stack)
    {
        if (index is < 0 or >= BackpackSize)
        {
            return;
        }

        lock (_sync)
        {
            _backpack.SetSlot(index, stack);
            IncrementRevision();
        }
    }

    /// <summary>
    /// <para>Add an item stack to the backpack. Identical non-composable stacks are merged.</para>
    /// <para>把物品加入背包。相同的非可组合物品会合并堆叠。</para>
    /// </summary>
    /// <returns>
    /// <para>True when the item was accepted; false when the backpack is full.</para>
    /// <para>成功放入时返回 true；背包已满时返回 false。</para>
    /// </returns>
    public bool TryAddToBackpack(BaseItem stack)
    {
        lock (_sync)
        {
            if (!_backpack.TryAddItem(stack))
            {
                return false;
            }

            IncrementRevision();
            return true;
        }
    }

    /// <summary>
    /// <para>Add a picked-up item, preferring the hotbar and then the backpack.</para>
    /// <para>加入拾取物品，优先放入快捷栏，快捷栏满后再放入背包。</para>
    /// </summary>
    public bool TryAddItem(BaseItem stack)
    {
        lock (_sync)
        {
            // Merge into an existing matching stack anywhere in the inventory before
            // taking an empty hotbar slot, so crafted items stack with backpack items.
            // 先合并到快捷栏或背包中已有的同类堆叠，再考虑占用空的快捷栏槽位，
            // 避免合成产物跑到快捷栏而背包里的同类物品数量不变。
            if (_hotbar.TryMergeIntoExisting(stack) || _backpack.TryMergeIntoExisting(stack))
            {
                IncrementRevision();
                return true;
            }

            if (!_hotbar.TryAddToEmptySlot(stack) && !_backpack.TryAddToEmptySlot(stack))
            {
                return false;
            }

            IncrementRevision();
            return true;
        }
    }

    /// <summary>
    /// <para>Consume items from the selected hotbar slot. The slot is cleared when its count reaches zero.</para>
    /// <para>从当前快捷栏槽位消耗物品。数量降到零时清空该槽位。</para>
    /// </summary>
    public bool ConsumeSelectedItem(int amount = 1)
    {
        if (amount <= 0)
        {
            return false;
        }

        lock (_sync)
        {
            var index = SelectedIndex;
            var stack = _hotbar.GetSlot(index);
            if (stack == null || stack.Count < amount)
            {
                return false;
            }

            stack.Count -= amount;
            if (stack.Count <= 0)
            {
                _hotbar.SetSlot(index, null);
            }

            IncrementRevision();
            return true;
        }
    }

    /// <summary>
    /// <para>Consume the exact items required by a recipe. Nothing is consumed when inputs are missing.</para>
    /// <para>消耗配方所需的物品。输入不足时不会消耗任何物品。</para>
    /// </summary>
    public bool TryConsumeRecipeInputs(GameAppContext appContext, RecipeResource recipe)
    {
        lock (_sync)
        {
            var items = GetStacks();
            if (!RecipeService.TryBuildConsumptionPlan(appContext, recipe, items, out var consumption))
            {
                return false;
            }

            foreach (var entry in consumption)
            {
                entry.Stack.Count -= entry.Count;
            }

            _hotbar.RemoveEmptySlots();
            _backpack.RemoveEmptySlots();
            IncrementRevision();
            return true;
        }
    }

    /// <summary>
    /// <para>Take a snapshot of the hotbar for rendering.</para>
    /// <para>获取快捷栏快照，供渲染使用。</para>
    /// </summary>
    public BaseItem?[] GetHotbarSnapshot()
    {
        lock (_sync)
        {
            return _hotbar.GetSlotSnapshot();
        }
    }

    /// <summary>
    /// <para>Take a snapshot of the backpack for rendering.</para>
    /// <para>获取背包快照，供渲染使用。</para>
    /// </summary>
    public BaseItem?[] GetBackpackSnapshot()
    {
        lock (_sync)
        {
            return _backpack.GetSlotSnapshot();
        }
    }

    /// <summary>
    /// <para>Swap a backpack slot with the selected hotbar slot.</para>
    /// <para>把背包槽位与当前选中的快捷栏槽位交换。</para>
    /// </summary>
    public void SwapBackpackWithSelectedHotbar(int backpackIndex)
    {
        if (backpackIndex is < 0 or >= BackpackSize)
        {
            return;
        }

        lock (_sync)
        {
            var hotbarIndex = SelectedIndex;
            var hotbarStack = _hotbar.GetSlot(hotbarIndex);
            var backpackStack = _backpack.GetSlot(backpackIndex);
            _hotbar.SetSlot(hotbarIndex, backpackStack);
            _backpack.SetSlot(backpackIndex, hotbarStack);
            IncrementRevision();
        }
    }

    /// <summary>
    /// <para>Get the stack in one slot.</para>
    /// <para>获取一个槽位中的物品堆叠。</para>
    /// </summary>
    public BaseItem? GetSlot(InventorySlotRef slot)
    {
        lock (_sync)
        {
            return GetContainer(slot.Area)?.GetSlot(slot.Index);
        }
    }

    /// <summary>
    /// <para>Set the stack in one hotbar/backpack slot.</para>
    /// <para>设置快捷栏或背包某个槽位的物品。</para>
    /// </summary>
    public void SetSlot(InventorySlotRef slot, BaseItem? stack)
    {
        lock (_sync)
        {
            var container = GetContainer(slot.Area);
            if (container == null || !container.IsValidIndex(slot.Index))
            {
                return;
            }

            container.SetSlot(slot.Index, stack);
            IncrementRevision();
        }
    }

    /// <summary>
    /// <para>Swap the contents of two slots, even across the hotbar and backpack.</para>
    /// <para>交换两个槽位的内容，支持快捷栏与背包之间交换。</para>
    /// </summary>
    public void SwapSlots(InventorySlotRef first, InventorySlotRef second)
    {
        if (first == second)
        {
            return;
        }

        lock (_sync)
        {
            var firstContainer = GetContainer(first.Area);
            var secondContainer = GetContainer(second.Area);
            if (firstContainer == null || secondContainer == null ||
                !firstContainer.IsValidIndex(first.Index) ||
                !secondContainer.IsValidIndex(second.Index))
            {
                return;
            }

            var firstStack = firstContainer.GetSlot(first.Index);
            var secondStack = secondContainer.GetSlot(second.Index);
            firstContainer.SetSlot(first.Index, secondStack);
            secondContainer.SetSlot(second.Index, firstStack);
            IncrementRevision();
        }
    }

    private ItemContainer? GetContainer(InventoryArea area)
    {
        return area switch
        {
            InventoryArea.Hotbar => _hotbar,
            InventoryArea.Backpack => _backpack,
            _ => null
        };
    }

    private void IncrementRevision()
    {
        Volatile.Write(ref _revision, _revision + 1);
    }
}

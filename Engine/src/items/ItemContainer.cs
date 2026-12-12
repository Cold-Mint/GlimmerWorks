using GlimmerWorks.Engine.Mods;

namespace GlimmerWorks.Engine.Items;

/// <summary>
/// <para>
/// A fixed-size, thread-safe item container. It only knows about indexed item stacks,
/// so chests, stations, player inventories and other systems can share the same API
/// without depending on any UI or game-specific recipe logic.
/// </para>
/// <para>
/// 固定大小、线程安全的物品容器。它只负责按索引保存物品堆叠，因此箱子、加工站、
/// 玩家物品栏等系统可以共用同一套 API，而不依赖任何界面或游戏配方逻辑。
/// </para>
/// </summary>
public class ItemContainer
{
    private readonly object _sync = new();
    private readonly BaseItem?[] _slots;
    private int _revision;

    public ItemContainer(int slotCount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(slotCount);
        _slots = new BaseItem?[slotCount];
    }

    /// <summary>
    /// <para>Increments whenever the slot contents change.</para>
    /// <para>槽位内容发生变化时递增的版本号。</para>
    /// </summary>
    public int Revision => Volatile.Read(ref _revision);

    /// <summary>
    /// <para>The lock shared by derived containers that need multi-slot operations.</para>
    /// <para>供派生容器执行多槽位操作时使用的锁。</para>
    /// </summary>
    protected object SyncRoot => _sync;

    /// <summary>
    /// <para>The raw slot array. Derived containers may access it while holding <see cref="SyncRoot"/>.</para>
    /// <para>原始槽位数组。派生容器可以在持有 <see cref="SyncRoot"/> 时访问它。</para>
    /// </summary>
    protected BaseItem?[] Slots => _slots;

    /// <summary>
    /// <para>Whether an index points at a slot in this container.</para>
    /// <para>索引是否指向该容器中的槽位。</para>
    /// </summary>
    public bool IsValidIndex(int index)
    {
        return index >= 0 && index < _slots.Length;
    }

    /// <summary>
    /// <para>Whether a stack can be placed into a slot. Base containers accept every slot.</para>
    /// <para>物品是否可以放入某个槽位。基础容器接受所有槽位。</para>
    /// </summary>
    public virtual bool CanAccept(int index, BaseItem? stack)
    {
        return IsValidIndex(index);
    }

    /// <summary>
    /// <para>Get the stack in one slot, or <c>null</c> when the slot is empty.</para>
    /// <para>获取一个槽位中的物品堆叠；空槽返回 <c>null</c>。</para>
    /// </summary>
    public virtual BaseItem? GetSlot(int index)
    {
        lock (_sync)
        {
            return IsValidIndex(index) ? _slots[index] : null;
        }
    }

    /// <summary>
    /// <para>Place a stack into one slot. Pass <c>null</c> to clear the slot.</para>
    /// <para>把物品堆叠放入一个槽位。传入 <c>null</c> 表示清空槽位。</para>
    /// </summary>
    /// <returns>
    /// <para>True when the slot changed.</para>
    /// <para>槽位内容发生变化时返回 true。</para>
    /// </returns>
    public virtual bool SetSlot(int index, BaseItem? stack)
    {
        lock (_sync)
        {
            return SetSlotCore(index, stack, checkAccept: true);
        }
    }

    /// <summary>
    /// <para>Swap the stacks in two slots.</para>
    /// <para>交换两个槽位中的物品堆叠。</para>
    /// </summary>
    public virtual bool SwapSlots(int first, int second)
    {
        if (first == second)
        {
            return false;
        }

        lock (_sync)
        {
            if (!IsValidIndex(first) || !IsValidIndex(second))
            {
                return false;
            }

            var firstStack = _slots[first];
            var secondStack = _slots[second];
            if (!CanAccept(first, secondStack) || !CanAccept(second, firstStack))
            {
                return false;
            }

            _slots[first] = secondStack;
            _slots[second] = firstStack;
            IncrementRevision();
            return true;
        }
    }

    /// <summary>
    /// <para>Snapshot of the non-empty stacks in this container.</para>
    /// <para>容器中非空物品堆叠的快照。</para>
    /// </summary>
    public virtual IReadOnlyList<BaseItem> GetStacks()
    {
        lock (_sync)
        {
            var result = new List<BaseItem>(_slots.Length);
            foreach (var stack in _slots)
            {
                if (stack is { Count: > 0 })
                {
                    result.Add(stack);
                }
            }

            return result;
        }
    }

    /// <summary>
    /// <para>Take a snapshot of the raw slot array.</para>
    /// <para>获取原始槽位数组的快照。</para>
    /// </summary>
    public BaseItem?[] GetSlotSnapshot()
    {
        lock (_sync)
        {
            return (BaseItem?[])_slots.Clone();
        }
    }

    /// <summary>
    /// <para>Replace every slot with a previously captured snapshot.</para>
    /// <para>用之前捕获的快照替换所有槽位。</para>
    /// </summary>
    public virtual void RestoreSnapshot(IReadOnlyList<BaseItem?> slots)
    {
        lock (_sync)
        {
            var count = System.Math.Min(_slots.Length, slots.Count);
            for (var index = 0; index < count; index++)
            {
                _slots[index] = slots[index];
            }

            for (var index = count; index < _slots.Length; index++)
            {
                _slots[index] = null;
            }

            IncrementRevision();
        }
    }

    /// <summary>
    /// <para>Add a stack, merging with an existing compatible stack when possible.</para>
    /// <para>加入物品堆叠，并尽量与已有的兼容堆叠合并。</para>
    /// </summary>
    public virtual bool TryAddItem(BaseItem stack)
    {
        lock (_sync)
        {
            if (TryMergeStackCore(stack))
            {
                IncrementRevision();
                return true;
            }

            for (var index = 0; index < _slots.Length; index++)
            {
                if (_slots[index] != null || !CanAccept(index, stack))
                {
                    continue;
                }

                _slots[index] = stack;
                IncrementRevision();
                return true;
            }

            return false;
        }
    }

    /// <summary>
    /// <para>Remove every slot whose stack count reached zero.</para>
    /// <para>移除所有数量已降到零的槽位。</para>
    /// </summary>
    public void RemoveEmptySlots()
    {
        lock (_sync)
        {
            var changed = false;
            for (var index = 0; index < _slots.Length; index++)
            {
                if (_slots[index] is not { Count: <= 0 })
                {
                    continue;
                }

                _slots[index] = null;
                changed = true;
            }

            if (changed)
            {
                IncrementRevision();
            }
        }
    }

    /// <summary>
    /// <para>Remove every stack from this container.</para>
    /// <para>清空容器中的所有物品。</para>
    /// </summary>
    public virtual void Clear()
    {
        lock (_sync)
        {
            Array.Clear(_slots);
            IncrementRevision();
        }
    }

    /// <summary>
    /// <para>Set a slot without checking whether the container accepts the stack.</para>
    /// <para>设置槽位，但不检查容器是否接受该物品。</para>
    /// </summary>
    protected bool SetSlotCore(int index, BaseItem? stack, bool checkAccept)
    {
        if (!IsValidIndex(index) || ReferenceEquals(_slots[index], stack) ||
            (checkAccept && !CanAccept(index, stack)))
        {
            return false;
        }

        _slots[index] = stack;
        IncrementRevision();
        return true;
    }

    /// <summary>
    /// <para>Whether two stacks may be merged into one slot.</para>
    /// <para>两个物品堆叠是否可以合并到同一个槽位。</para>
    /// </summary>
    protected virtual bool CanMerge(BaseItem existing, BaseItem incoming)
    {
        return !incoming.HasChildItems &&
               existing is { HasChildItems: false, CapturedCreature: null } &&
               incoming.CapturedCreature == null &&
               existing.DefinitionRef.TargetPackId == incoming.DefinitionRef.TargetPackId &&
               existing.DefinitionRef.ResourceType == incoming.DefinitionRef.ResourceType &&
               existing.DefinitionRef.ResourceId == incoming.DefinitionRef.ResourceId &&
               string.Equals(existing.CustomName, incoming.CustomName, StringComparison.Ordinal);
    }

    /// <summary>
    /// <para>Merge a stack into an existing compatible stack.</para>
    /// <para>把物品堆叠合并到已有的兼容堆叠中。</para>
    /// </summary>
    protected bool TryMergeStackCore(BaseItem stack)
    {
        foreach (var existing in _slots)
        {
            if (existing == null || !CanMerge(existing, stack))
            {
                continue;
            }

            existing.Count += stack.Count;
            return true;
        }

        return false;
    }

    /// <summary>
    /// <para>Increment the revision counter. Derived containers should call this after changing slots directly.</para>
    /// <para>递增版本号。派生容器直接修改槽位后应调用此方法。</para>
    /// </summary>
    protected void IncrementRevision()
    {
        Volatile.Write(ref _revision, _revision + 1);
    }
}

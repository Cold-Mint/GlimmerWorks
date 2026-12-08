using GlimmerWorks.Engine.Mods.Resources;

namespace GlimmerWorks.Game.Items;

/// <summary>
/// <para>A fixed-size item store used by chests and crafting stations.</para>
/// <para>箱子与加工站使用的固定大小物品存储。</para>
/// </summary>
public sealed class ItemContainer : IItemStore
{
    private readonly object _sync = new();
    private readonly ItemStack?[] _slots;
    private int _revision;

    public ItemContainer(int slotCount)
    {
        _slots = new ItemStack?[Math.Max(1, slotCount)];
    }

    public int SlotCount => _slots.Length;

    public int Revision => Volatile.Read(ref _revision);

    public ItemStack? GetSlot(int index)
    {
        lock (_sync)
        {
            return index >= 0 && index < _slots.Length ? _slots[index] : null;
        }
    }

    public void SetSlot(int index, ItemStack? stack)
    {
        lock (_sync)
        {
            if (index < 0 || index >= _slots.Length)
            {
                return;
            }

            _slots[index] = stack;
            IncrementRevision();
        }
    }

    public IReadOnlyList<ItemStack> GetStacks()
    {
        lock (_sync)
        {
            var result = new List<ItemStack>(_slots.Length);
            foreach (var stack in _slots)
            {
                if (stack != null)
                {
                    result.Add(stack);
                }
            }

            return result;
        }
    }

    public bool TryAddItem(ItemStack stack)
    {
        lock (_sync)
        {
            if (stack.Abilities.Count == 0)
            {
                for (var index = 0; index < _slots.Length; index++)
                {
                    var existing = _slots[index];
                    if (existing != null &&
                        existing.Abilities.Count == 0 &&
                        existing.Item.TargetPackId == stack.Item.TargetPackId &&
                        existing.Item.ResourceId == stack.Item.ResourceId)
                    {
                        existing.Count += stack.Count;
                        IncrementRevision();
                        return true;
                    }
                }
            }

            for (var index = 0; index < _slots.Length; index++)
            {
                if (_slots[index] != null)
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

    public bool TryConsumeRecipeInputs(GameAppContext appContext, RecipeResource recipe)
    {
        lock (_sync)
        {
            var items = new List<ItemStack>(_slots.Length);
            foreach (var stack in _slots)
            {
                if (stack != null)
                {
                    items.Add(stack);
                }
            }

            if (!RecipeService.TryBuildConsumptionPlan(appContext, recipe, items, out var consumption))
            {
                return false;
            }

            foreach (var entry in consumption)
            {
                entry.Stack.Count -= entry.Count;
            }

            for (var index = 0; index < _slots.Length; index++)
            {
                if (_slots[index] is { Count: <= 0 })
                {
                    _slots[index] = null;
                }
            }

            IncrementRevision();
            return true;
        }
    }

    public void SwapSlots(int first, int second)
    {
        if (first == second)
        {
            return;
        }

        lock (_sync)
        {
            if (first < 0 || first >= _slots.Length || second < 0 || second >= _slots.Length)
            {
                return;
            }

            (_slots[first], _slots[second]) = (_slots[second], _slots[first]);
            IncrementRevision();
        }
    }

    private void IncrementRevision()
    {
        Volatile.Write(ref _revision, _revision + 1);
    }
}

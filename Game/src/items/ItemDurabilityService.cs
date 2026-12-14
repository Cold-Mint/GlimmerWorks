using System.Numerics;
using GlimmerWorks.Engine.Items;
using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Game.Ecs.Components;
using GlimmerWorks.Game.World;

namespace GlimmerWorks.Game.Items;

/// <summary>
/// <para>
/// Applies time-based item durability decay and resolves items whose durability reaches zero.
/// Hotbar items decay continuously; backpack and container items are updated only when the
/// corresponding UI is opened.
/// </para>
/// <para>
/// 应用物品的时间耐久损耗，并处理耐久度归零的物品。快捷栏物品持续损耗；背包和容器
/// 物品只在对应界面打开时更新一次。
/// </para>
/// </summary>
public static class ItemDurabilityService
{
    /// <summary>
    /// <para>Apply time decay to every hotbar item.</para>
    /// <para>对快捷栏中的所有物品应用时间耐久损耗。</para>
    /// </summary>
    public static void UpdateHotbar(GameWorldContext world, long currentTick)
    {
        var inventory = world.Inventory;
        for (var index = 0; index < PlayerInventory.HotbarSize; index++)
        {
            var slot = new InventorySlotRef(InventoryArea.Hotbar, index);
            var item = inventory.GetSlot(slot);
            if (item == null || !UpdateItemTree(item, currentTick))
            {
                continue;
            }

            var (slotItem, extraItem) = ResolveBrokenItem(world, item);
            inventory.SetHotbarSlot(index, slotItem);
            GiveExtraItem(world, extraItem);
        }
    }

    /// <summary>
    /// <para>Apply time decay to every backpack item.</para>
    /// <para>对背包中的所有物品应用一次时间耐久损耗。</para>
    /// </summary>
    public static void UpdateBackpack(GameWorldContext world, long currentTick)
    {
        var inventory = world.Inventory;
        for (var index = 0; index < PlayerInventory.BackpackSize; index++)
        {
            var slot = new InventorySlotRef(InventoryArea.Backpack, index);
            var item = inventory.GetSlot(slot);
            if (item == null || !UpdateItemTree(item, currentTick))
            {
                continue;
            }

            var (slotItem, extraItem) = ResolveBrokenItem(world, item);
            inventory.SetBackpackSlot(index, slotItem);
            GiveExtraItem(world, extraItem);
        }
    }

    /// <summary>
    /// <para>Apply time decay to every item inside a container.</para>
    /// <para>对容器中的所有物品应用一次时间耐久损耗。</para>
    /// </summary>
    public static void UpdateContainer(GameWorldContext world, ItemContainer container,
        long currentTick)
    {
        var snapshot = container.GetSlotSnapshot();
        for (var index = 0; index < snapshot.Length; index++)
        {
            var item = snapshot[index];
            if (item == null || !UpdateItemTree(item, currentTick))
            {
                continue;
            }

            var (slotItem, extraItem) = ResolveBrokenItem(world, item);
            if (ReferenceEquals(slotItem, item))
            {
                // The stack itself remains; only its count or durability changed.
                // 物品本身仍在槽位中，只是数量或耐久度发生变化。
            }
            else if (!container.SetSlot(index, slotItem))
            {
                container.SetSlot(index, null);
                extraItem ??= slotItem;
            }

            if (extraItem != null)
            {
                if (!container.TryAddItem(extraItem))
                {
                    GiveExtraItem(world, extraItem);
                }
            }
        }
    }

    /// <summary>
    /// <para>
    /// Resolve a selected hotbar item whose durability was exhausted by use.
    /// </para>
    /// <para>
    /// 处理因使用而耐久度耗尽的当前快捷栏物品。
    /// </para>
    /// </summary>
    public static void HandleBrokenTopLevel(GameWorldContext world, PlayerInventory inventory,
        int hotbarIndex, BaseItem item)
    {
        var (slotItem, extraItem) = ResolveBrokenItem(world, item);
        inventory.SetHotbarSlot(hotbarIndex, slotItem);
        GiveExtraItem(world, extraItem);
    }

    /// <summary>
    /// <para>
    /// Apply time decay to an item and to the abilities inserted into it. Broken ability
    /// modules are removed. Returns true when the outer item itself is exhausted.
    /// </para>
    /// <para>
    /// 对物品及插入其中的能力应用时间耐久损耗。耗尽的能力模块会被移除。
    /// 最外层物品耗尽时返回 true。
    /// </para>
    /// </summary>
    private static bool UpdateItemTree(BaseItem item, long currentTick)
    {
        var exhausted = item.ApplyDurabilityDecay(currentTick);
        if (item is ComposableItem composable)
        {
            for (var index = composable.Abilities.Count - 1; index >= 0; index--)
            {
                var ability = composable.Abilities[index];
                ability.ApplyDurabilityDecay(currentTick);
                if (ability.IsDurabilityExhausted)
                {
                    composable.Abilities.RemoveAt(index);
                }
            }
        }

        return exhausted;
    }

    private static (BaseItem? SlotItem, BaseItem? ExtraItem) ResolveBrokenItem(
        GameWorldContext world, BaseItem item)
    {
        var target = item.Definition.DurabilityExhaustedTarget;
        var wholeStack = item.Definition.DurabilityExhaustedWholeStack;
        var replacement = target.IsValid
            ? ItemFactory.Create((GameAppContext)world.AppContext, target,
                wholeStack ? System.Math.Max(1, item.Count) : 1)
            : null;

        if (wholeStack)
        {
            // Convert or remove the entire stack at once.
            // 整组一次性转化或移除。
            return (replacement, null);
        }

        if (item.Count > 1)
        {
            item.Count--;

            // The remaining stack gets a fresh durability value so stackable items rot one
            // by one instead of converting the entire stack in consecutive ticks.
            // 剩余堆叠恢复满耐久，使可堆叠物品逐个腐烂，而不是连续 Tick 内整组转化。
            item.Durability = item.MaxDurability;
            return (item, replacement);
        }

        return (replacement, null);
    }

    private static void GiveExtraItem(GameWorldContext world, BaseItem? item)
    {
        if (item == null)
        {
            return;
        }

        if (world.Inventory.TryAddItem(item))
        {
            return;
        }

        var position = Vector2.Zero;
        if (world.PlayerEntity is { } player &&
            world.EntityManager.TryGetComponent<Transform2D>(player, out var transform))
        {
            position = transform.Position;
        }

        ItemDropFactory.Spawn(world, position, item);
    }
}

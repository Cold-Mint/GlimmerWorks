namespace GlimmerWorks.Visual.Items;

/// <summary>
/// <para>The inventory area that owns a slot.</para>
/// <para>槽位所属的物品栏区域。</para>
/// </summary>
public enum InventoryArea
{
    Hotbar,
    Backpack,
    Container
}

/// <summary>
/// <para>A stable reference to one inventory slot.</para>
/// <para>指向一个物品栏槽位的稳定引用。</para>
/// </summary>
public readonly record struct InventorySlotRef(InventoryArea Area, int Index);

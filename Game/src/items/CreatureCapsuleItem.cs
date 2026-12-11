using GlimmerWorks.Engine;
using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Game.Ecs.Components;
using GlimmerWorks.Engine.Items;

namespace GlimmerWorks.Game.Items;

/// <summary>
/// <para>
/// Behaviour wrapper for a creature capsule item. Items themselves are data-driven
/// <see cref="ItemResource"/> definitions; this class adds typed capsule behaviour on top
/// of the runtime <see cref="ItemStack"/>.
/// </para>
/// <para>
/// 生物胶囊物品的行为封装。物品本身是数据驱动的 <see cref="ItemResource"/> 定义，
/// 这个类在运行时 <see cref="ItemStack"/> 之上提供类型化的胶囊行为。
/// </para>
/// </summary>
public sealed class CreatureCapsuleItem
{
    public const string ItemTag = "creature_capsule";

    private readonly ItemStack _stack;

    private CreatureCapsuleItem(ItemStack stack)
    {
        _stack = stack;
    }

    /// <summary>
    /// <para>The runtime item stack holding the capsule.</para>
    /// <para>持有该胶囊的运行时物品堆叠。</para>
    /// </summary>
    public ItemStack Stack => _stack;

    public bool IsEmpty => _stack.CapturedCreature == null;

    public CapturedCreatureData? Captured => _stack.CapturedCreature;

    public static bool IsCapsule(GameAppContext appContext, ItemStack? stack)
    {
        return stack?.Resolve(appContext)?.HasTag(ItemTag) == true;
    }

    public static CreatureCapsuleItem? From(GameAppContext appContext, ItemStack? stack)
    {
        return IsCapsule(appContext, stack) ? new CreatureCapsuleItem(stack!) : null;
    }

    public void Store(CapturedCreatureData captured)
    {
        _stack.CapturedCreature = captured;
    }

    public void Clear()
    {
        _stack.CapturedCreature = null;
    }

    public CreatureComponent? Restore(DataRepository dataRepository)
    {
        return _stack.CapturedCreature == null
            ? null
            : CreatureCapture.Restore(_stack.CapturedCreature, dataRepository);
    }
}

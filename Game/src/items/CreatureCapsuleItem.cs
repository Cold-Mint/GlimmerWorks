using GlimmerWorks.Engine;
using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Game.Ecs.Components;
using GlimmerWorks.Engine.Items;

namespace GlimmerWorks.Game.Items;

/// <summary>
/// <para>
/// Behaviour wrapper for a creature capsule item. Items themselves are data-driven
/// <see cref="ItemResource"/> definitions; this class adds typed capsule behaviour on top
/// of the runtime <see cref="BaseItem"/>.
/// </para>
/// <para>
/// 生物胶囊物品的行为封装。物品本身是数据驱动的 <see cref="ItemResource"/> 定义，
/// 这个类在运行时 <see cref="BaseItem"/> 之上提供类型化的胶囊行为。
/// </para>
/// </summary>
public sealed class CreatureCapsuleItem
{
    public const string ItemTag = "creature_capsule";

    private readonly BaseItem _item;

    private CreatureCapsuleItem(BaseItem item)
    {
        _item = item;
    }

    /// <summary>
    /// <para>The runtime item holding the capsule.</para>
    /// <para>持有该胶囊的运行时物品。</para>
    /// </summary>
    public BaseItem Item => _item;

    public bool IsEmpty => _item.CapturedCreature == null;

    public CapturedCreatureData? Captured => _item.CapturedCreature;

    public static bool IsCapsule(BaseItem? item)
    {
        return item?.Definition.HasTag(ItemTag) == true;
    }

    public static CreatureCapsuleItem? From(BaseItem? item)
    {
        return IsCapsule(item) ? new CreatureCapsuleItem(item!) : null;
    }

    public void Store(CapturedCreatureData captured)
    {
        _item.CapturedCreature = captured;
    }

    public void Clear()
    {
        _item.CapturedCreature = null;
    }

    public CreatureComponent? Restore(DataRepository dataRepository)
    {
        return _item.CapturedCreature == null
            ? null
            : CreatureCapture.Restore(_item.CapturedCreature, dataRepository);
    }
}

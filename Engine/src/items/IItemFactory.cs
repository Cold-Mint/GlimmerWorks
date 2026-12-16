using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Engine.Mods.Resources;

namespace GlimmerWorks.Engine.Items;

/// <summary>
/// <para>
/// Engine-layer bridge for creating runtime item instances. Implementations live in the
/// game layer where the concrete runtime item types are defined.
/// </para>
/// <para>
/// 引擎层的运行时物品创建桥接接口。具体实现在定义具体运行时物品类型的游戏层。
/// </para>
/// </summary>
public interface IItemFactory
{
    /// <summary>
    /// <para>Resolve an item reference and create its runtime item instance.</para>
    /// <para>解析物品引用并创建对应的运行时物品实例。</para>
    /// </summary>
    BaseItem? Create(AppContext appContext, ResourceRef itemReference, int count = 1);

    /// <summary>
    /// <para>Create the runtime item instance for an item definition.</para>
    /// <para>为物品定义创建运行时物品实例。</para>
    /// </summary>
    BaseItem? Create(AppContext appContext, ItemResource resource, int count = 1);
}

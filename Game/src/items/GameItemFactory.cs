using GlimmerWorks.Engine.Items;
using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Engine.Mods.Resources;
using AppContext = GlimmerWorks.Engine.AppContext;

namespace GlimmerWorks.Game.Items;

/// <summary>
/// <para>Game-layer implementation of the engine item factory bridge.</para>
/// <para>引擎物品创建桥接接口的游戏层实现。</para>
/// </summary>
public sealed class GameItemFactory : IItemFactory
{
    public BaseItem? Create(AppContext appContext, ResourceRef itemReference, int count = 1)
    {
        return appContext is GameAppContext gameContext
            ? ItemFactory.Create(gameContext, itemReference, count)
            : null;
    }

    public BaseItem? Create(AppContext appContext, ItemResource resource, int count = 1)
    {
        return appContext is GameAppContext gameContext
            ? ItemFactory.Create(gameContext, resource, count)
            : null;
    }
}

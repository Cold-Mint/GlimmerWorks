using GlimmerWorks.Engine.Mods;

namespace GlimmerWorks.Engine.Items;

/// <summary>
/// <para>Item</para>
/// <para>物品基类</para>
/// </summary>
public class BaseItem<T>(T resource, ItemStatus itemStatus) where T : Resource
{
    /// <summary>
    /// <para>Get resources</para>
    /// <para>获取资源</para>
    /// </summary>
    public T Resource => resource;

    /// <summary>
    /// <para>Item status</para>
    /// <para>物品状态</para>
    /// </summary>
    public ItemStatus ItemStatus => itemStatus;


    /// <summary>
    /// <para>CheckItemStatus</para>
    /// <para>检查物品状态</para>
    /// </summary>
    /// <returns></returns>
    private bool CheckItemStatus()
    {
        if (ItemStatus.Count <= 0)
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// <para>OnUse</para>
    /// <para>当使用时</para>
    /// </summary>
    /// <param name="appContext"></param>
    /// <param name="context">
    /// <para>Runtime item use context.</para>
    /// <para>物品使用的运行时上下文。</para>
    /// </param>
    /// <returns>
    /// <para>如果返回true则表示事件已被处理</para>
    /// </returns>
    public bool OnUse(AppContext appContext, ItemUseContext context)
    {
        if (!CheckItemStatus())
        {
            return false;
        }

        return DoUse(appContext, context);
    }

    protected virtual bool DoUse(AppContext appContext, ItemUseContext context)
    {
        return false;
    }
}
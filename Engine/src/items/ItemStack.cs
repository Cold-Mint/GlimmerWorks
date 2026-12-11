using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Engine.Mods.Resources;

namespace GlimmerWorks.Engine.Items;

/// <summary>
/// <para>One inventory item instance. It references an item resource and optionally contains ability item references.</para>
/// <para>一个物品实例。它引用物品资源，并可包含能力物品引用。</para>
/// </summary>
public sealed class ItemStack
{
    /// <summary>
    /// <para>The item definition reference.</para>
    /// <para>物品定义引用。</para>
    /// </summary>
    public ResourceRef Item { get; init; } = new();

    /// <summary>
    /// <para>Stack size.</para>
    /// <para>堆叠数量。</para>
    /// </summary>
    public int Count { get; set; } = 1;

    /// <summary>
    /// <para>Ability item references stored inside a composable item.</para>
    /// <para>可组合物品内部保存的能力物品引用。</para>
    /// </summary>
    public List<ResourceRef> Abilities { get; } = [];

    /// <summary>
    /// <para>The creature stored in a capsule item, or <c>null</c> for an empty capsule.</para>
    /// <para>胶囊物品中保存的生物；空胶囊为 <c>null</c>。</para>
    /// </summary>
    public CapturedCreatureData? CapturedCreature { get; set; }

    /// <summary>
    /// <para>Resolve the item resource from a data repository.</para>
    /// <para>从数据仓库解析物品资源。</para>
    /// </summary>
    public ItemResource? Resolve(DataRepository dataRepository)
    {
        return dataRepository.Get<ItemResource>(Item);
    }

    /// <summary>
    /// <para>Resolve the item resource from an application context.</para>
    /// <para>从应用上下文解析物品资源。</para>
    /// </summary>
    public ItemResource? Resolve(AppContext appContext)
    {
        return Resolve(appContext.DataRepository);
    }
}

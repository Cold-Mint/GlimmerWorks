using GlimmerWorks.Engine.Items;
using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Engine.Mods.Resources;

namespace GlimmerWorks.Game.Items;

/// <summary>
/// <para>Creates runtime item instances from item definitions.</para>
/// <para>根据物品定义创建运行时物品实例。</para>
/// </summary>
public static class ItemFactory
{
    /// <summary>
    /// <para>Resolve an item reference and create its runtime item instance.</para>
    /// <para>解析物品引用并创建对应的运行时物品实例。</para>
    /// </summary>
    public static BaseItem? Create(GameAppContext appContext, ResourceRef itemReference, int count = 1)
    {
        var resource = appContext.DataRepository.Get<ItemResource>(itemReference);
        return resource == null ? null : Create(appContext, resource, count);
    }

    /// <summary>
    /// <para>Create the runtime item instance for an item definition.</para>
    /// <para>为物品定义创建运行时物品实例。</para>
    /// </summary>
    public static BaseItem Create(GameAppContext appContext, ItemResource resource, int count = 1)
    {
        var itemStatus = new ItemStatus { Count = Math.Max(0, count) };
        return resource switch
        {
            MiningAbilityItemResource mining => new MiningAbilityItem(mining, itemStatus),
            RangedAbilityItemResource ranged => new RangedAbilityItem(ranged, itemStatus),
            FoodItemResource food => new FoodItem(food, itemStatus),
            ComposableItemResource composable => new ComposableItem(composable, itemStatus),
            MaterialItemResource material => new MaterialItem(material, itemStatus),
            ToolItemResource tool => new ToolItem(tool, itemStatus),
            TileItemResource tile => CreateTileItem(appContext, tile, itemStatus),
            _ => new BasicItem(resource, itemStatus)
        };
    }

    private static BaseItem CreateTileItem(GameAppContext appContext, TileItemResource resource,
        ItemStatus itemStatus)
    {
        var tileReference = resource.GetTileReference();
        var tileResource = tileReference == null
            ? null
            : appContext.DataRepository.Get<TileResource>(tileReference);
        return tileResource == null
            ? new BasicItem(resource, itemStatus)
            : new TileItem(resource, tileResource, itemStatus);
    }
}

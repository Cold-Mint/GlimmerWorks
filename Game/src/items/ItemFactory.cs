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
        if (string.Equals(itemReference.ResourceType, "item_preset", StringComparison.OrdinalIgnoreCase))
        {
            var preset = appContext.DataRepository.Get<ItemPresetResource>(itemReference);
            return preset == null ? null : CreateFromPreset(appContext, preset);
        }

        var resource = appContext.DataRepository.Get<ItemResource>(itemReference);
        return resource == null ? null : Create(appContext, resource, count);
    }

    /// <summary>
    /// <para>
    /// Create a runtime item from a data-driven preset, including its inserted abilities.
    /// </para>
    /// <para>
    /// 根据数据预设创建运行时物品，并插入预设中的能力物品。
    /// </para>
    /// </summary>
    public static BaseItem? CreateFromPreset(GameAppContext appContext, ItemPresetResource preset)
    {
        var item = Create(appContext, preset.Item, Math.Max(1, preset.Count));
        if (item == null)
        {
            return null;
        }

        item.CustomName = preset.CustomName;
        if (item is not ComposableItem composable)
        {
            return item;
        }

        foreach (var abilityReference in preset.Abilities)
        {
            if (Create(appContext, abilityReference) is AbilityItem abilityItem)
            {
                composable.Abilities.Add(abilityItem);
            }
        }

        return item;
    }

    /// <summary>
    /// <para>Create the runtime item instance for an item definition.</para>
    /// <para>为物品定义创建运行时物品实例。</para>
    /// </summary>
    public static BaseItem Create(GameAppContext appContext, ItemResource resource, int count = 1)
    {
        var itemStatus = new ItemStatus
        {
            Count = Math.Max(0, count),
            Durability = MathF.Max(0.0F, resource.MaxDurability)
        };
        return resource switch
        {
            MiningAbilityItemResource mining => new MiningAbilityItem(mining, itemStatus),
            ProjectileAbilityItemResource projectileAbility =>
                new ProjectileAbilityItem(projectileAbility, itemStatus),
            UseSoundModuleItemResource useSound => new UseSoundModuleItem(useSound, itemStatus),
            ProjectileModuleItemResource projectile => new ProjectileModuleItem(projectile, itemStatus),
            DamageModuleItemResource damage => new DamageModuleItem(damage, itemStatus),
            ExplosionModuleItemResource explosion => new ExplosionModuleItem(explosion, itemStatus),
            SpreadAngleModuleItemResource spread => new SpreadAngleModuleItem(spread, itemStatus),
            ProjectileCountModuleItemResource projectileCount =>
                new ProjectileCountModuleItem(projectileCount, itemStatus),
            StickyModuleItemResource sticky => new StickyModuleItem(sticky, itemStatus),
            TimedExplosionModuleItemResource timedExplosion =>
                new TimedExplosionModuleItem(timedExplosion, itemStatus),
            MeleeAbilityItemResource melee => new MeleeAbilityItem(melee, itemStatus),
            FoodItemResource food => new FoodItem(food, itemStatus),
            ComposableItemResource composable => new ComposableItem(composable, itemStatus),
            MaterialItemResource material => new MaterialItem(material, itemStatus),
            WireCutterItemResource cutter => new WireCutterItem(cutter, itemStatus),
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
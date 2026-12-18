using GlimmerWorks.Core.Items.Abilities;
using GlimmerWorks.Core.Mods.Resources;
using GlimmerWorks.Core.Mods.Resources.Item;
using GlimmerWorks.Core.Mods.Resources.Tile;

namespace GlimmerWorks.Core.Items.Types;

/// <summary>
/// <para>An item that can contain ability items.</para>
/// <para>可以容纳能力物品的可组合物品。</para>
/// </summary>
internal class ComposableItem(ComposableItemResource resource, ItemStatus itemStatus)
    : BaseItem<ComposableItemResource>(resource, itemStatus)
{
    /// <summary>
    /// <para>The ability items inserted into this composable item.</para>
    /// <para>已放入该可组合物品的能力物品。</para>
    /// </summary>
    public List<AbilityItem> Abilities { get; } = [];

    private readonly Stack<List<DecorationAbilityItem>> _decorationAbilityItemStack = [];

    public override bool HasChildItems => Abilities.Count > 0;

    public override IReadOnlyList<MaterialLayer> GetMaterialLayers()
    {
        return GetMaterialLayers(Abilities);
    }

    /// <summary>
    /// <para>Get the composed appearance for a specific ability list.</para>
    /// <para>根据指定的能力物品列表获取组合后的外观。</para>
    /// </summary>
    public IReadOnlyList<MaterialLayer> GetMaterialLayers(IReadOnlyList<AbilityItem> abilities)
    {
        List<MaterialLayer> materialLayer = [.. Definition.MaterialLayerList];
        foreach (var abilityItem in abilities)
        {
            materialLayer.AddRange(abilityItem.ItemResource.AdditionalMaterialLayers);
        }

        return materialLayer;
    }

    protected override bool DoUse(AppContext appContext, ItemUseContext context)
    {
        return true;
        // var composedContext = context.WithComposedAbilities(Abilities);
        // _decorationAbilityItemStack.Clear();
        // _decorationAbilityItemStack.Push([]);
        // composedContext.DecorationAbilityItem = _decorationAbilityItemStack;
        // var handNumber = 0;
        // var errorNumber = 0;
        // for (var i = 0; i < composedContext.ComposedAbilities.Count; i++)
        // {
        //     var abilityItem = composedContext.ComposedAbilities[i];
        //     if (abilityItem is DecorationAbilityItem decorationAbilityItem)
        //     {
        //         _decorationAbilityItemStack.Peek().Add(decorationAbilityItem);
        //         continue;
        //     }
        //
        //     composedContext.AbilityItemIndex = i;
        //     if (!abilityItem.SupportsItemAction(composedContext.ItemAction))
        //     {
        //         continue;
        //     }
        //
        //     if (!abilityItem.OnComposedUse(appContext, composedContext))
        //     {
        //         //If you find that a module returns false, do not execute the subsequent modules.
        //         //发现一个模块返回了false，就不要执行后面的模块了。
        //         errorNumber++;
        //         break;
        //     }
        //
        //     handNumber++;
        // }
        //
        // if (handNumber == 0)
        // {
        //     //When no module is executed, errorNumber should be added.
        //     //当没有模块被执行时，要加errorNumber。
        //     errorNumber++;
        // }
        //
        // // Broken modules are removed from the composable item.
        // // 耐久度耗尽的能力模块会从可组合物品中移除。
        // for (var index = Abilities.Count - 1; index >= 0; index--)
        // {
        //     if (Abilities[index].IsDurabilityExhausted)
        //     {
        //         Abilities.RemoveAt(index);
        //     }
        // }
        //
        // if (errorNumber > 0)
        // {
        //     composedContext.PlaySound2D?.Invoke(ItemResource.ErrorSound);
        // }
        //
        // return errorNumber == 0;
    }

    /// <summary>
    /// <para>
    /// The composable item's own hunger delta plus the composed-use hunger delta of every
    /// inserted ability.
    /// </para>
    /// <para>
    /// 可组合物品自身的饥饿变化，加上所有已插入能力物品的可组合使用饥饿变化。
    /// </para>
    /// </summary>
    public override float GetUsingHungerDelta()
    {
        var total = base.GetUsingHungerDelta();
        foreach (var abilityItem in Abilities)
        {
            total += abilityItem.ItemResource.ComposedUsingHungerDelta;
        }

        return total;
    }

    /// <summary>
    /// <para>
    /// The composable item's own minimum hunger plus the minimum hunger of every inserted ability.
    /// </para>
    /// <para>
    /// 可组合物品自身的最小饥饿值，加上所有已插入能力物品的最小饥饿值。
    /// </para>
    /// </summary>
    public override float GetMinHunger()
    {
        var total = base.GetMinHunger();
        foreach (var abilityItem in Abilities)
        {
            total += abilityItem.GetMinHunger();
        }

        return total;
    }

    /// <summary>
    /// <para>
    /// The composable item's own minimum magic plus the minimum magic of every inserted ability.
    /// </para>
    /// <para>
    /// 可组合物品自身的最小法术值，加上所有已插入能力物品的最小法术值。
    /// </para>
    /// </summary>
    public override float GetMinMagic()
    {
        var total = base.GetMinMagic();
        foreach (var abilityItem in Abilities)
        {
            total += abilityItem.GetMinMagic();
        }

        return total;
    }

    /// <summary>
    /// <para>
    /// The composable item's own magic delta plus the composed-use magic delta of every
    /// inserted ability.
    /// </para>
    /// <para>
    /// 可组合物品自身的法术变化，加上所有已插入能力物品的可组合使用法术变化。
    /// </para>
    /// </summary>
    public override float GetUsingMagicDelta()
    {
        var total = base.GetUsingMagicDelta();
        foreach (var abilityItem in Abilities)
        {
            total += abilityItem.ItemResource.ComposedUsingMagicDelta;
        }

        return total;
    }
}
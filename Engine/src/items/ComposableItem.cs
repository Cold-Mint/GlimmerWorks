using GlimmerWorks.Engine.Items.Abilities;
using GlimmerWorks.Engine.Mods.Resources;

namespace GlimmerWorks.Engine.Items;

/// <summary>
/// <para>An item that can contain ability items.</para>
/// <para>可以容纳能力物品的可组合物品。</para>
/// </summary>
public class ComposableItem(ComposableItemResource resource, ItemStatus itemStatus)
    : BaseItem<ComposableItemResource>(resource, itemStatus)
{
    /// <summary>
    /// <para>The ability items inserted into this composable item.</para>
    /// <para>已放入该可组合物品的能力物品。</para>
    /// </summary>
    public List<AbilityItem> Abilities { get; } = [];

    private readonly List<DecorationAbilityItem> _decorationAbilityItems = [];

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
        var composedContext = context.WithComposedAbilities(Abilities);
        _decorationAbilityItems.Clear();
        var findError = false;
        var handledAny = false;
        for (var i = 0; i < composedContext.ComposedAbilities.Count; i++)
        {
            var abilityItem = composedContext.ComposedAbilities[i];
            if (abilityItem is DecorationAbilityItem decorationAbilityItem)
            {
                _decorationAbilityItems.Add(decorationAbilityItem);
                composedContext.DecorationAbilityItem = _decorationAbilityItems;
                composedContext.AbilityItemIndex = i;
                continue;
            }

            composedContext.DecorationAbilityItem = _decorationAbilityItems;
            composedContext.AbilityItemIndex = i;
            if (!abilityItem.SupportsItemAction(composedContext.ItemAction))
            {
                continue;
            }

            if (!abilityItem.OnComposedUse(appContext, composedContext))
            {
                //If you find that a module returns false, do not execute the subsequent modules.
                //发现一个模块返回了false，就不要执行后面的模块了。
                findError = true;
                break;
            }

            handledAny = true;
        }

        if (!handledAny)
        {
            findError = true;
        }

        // Broken modules are removed from the composable item.
        // 耐久度耗尽的能力模块会从可组合物品中移除。
        for (var index = Abilities.Count - 1; index >= 0; index--)
        {
            if (Abilities[index].IsDurabilityExhausted)
            {
                Abilities.RemoveAt(index);
            }
        }

        if (findError && ItemResource.ErrorSound.IsValid)
        {
            composedContext.PlaySound2D?.Invoke(ItemResource.ErrorSound);
        }

        return !findError;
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
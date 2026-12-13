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
            materialLayer.AddRange(abilityItem.Resource.AdditionalMaterialLayers);
        }
        return materialLayer;
    }

    protected override bool DoUse(AppContext appContext, ItemUseContext context)
    {
        var handled = false;
        foreach (var abilityItem in Abilities)
        {
            handled |= abilityItem.OnComposedUse(appContext, context);
        }

        return handled || base.DoUse(appContext, context);
    }

    /// <summary>
    /// <para>
    /// The composable item's own use cost plus the composed-use cost of every inserted ability.
    /// </para>
    /// <para>
    /// 可组合物品自身的使用消耗，加上所有已插入能力物品的可组合使用消耗。
    /// </para>
    /// </summary>
    public override float GetUsingHungerCost()
    {
        var total = base.GetUsingHungerCost();
        foreach (var abilityItem in Abilities)
        {
            total += MathF.Max(0.0F, abilityItem.Resource.ComposedUsingHungerCost);
        }

        return total;
    }

    /// <summary>
    /// <para>
    /// The composable item's own magic cost plus the composed-use magic cost of every
    /// inserted ability.
    /// </para>
    /// <para>
    /// 可组合物品自身的法术消耗，加上所有已插入能力物品的可组合使用法术消耗。
    /// </para>
    /// </summary>
    public override float GetUsingMagicCost()
    {
        var total = base.GetUsingMagicCost();
        foreach (var abilityItem in Abilities)
        {
            total += MathF.Max(0.0F, abilityItem.Resource.ComposedUsingMagicCost);
        }

        return total;
    }
}

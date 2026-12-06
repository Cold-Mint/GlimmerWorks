using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Engine.Mods.Resources;

namespace GlimmerWorks.Game.Items;

/// <summary>
/// <para>Creates and updates composable items. The assembly-table UI can call this service.</para>
/// <para>创建和更新可组合物品。装配台 UI 可以调用此服务。</para>
/// </summary>
public static class ItemAssembly
{
    /// <summary>
    /// <para>Insert an ability item into a composable item.</para>
    /// <para>把一个能力物品放入可组合物品。</para>
    /// </summary>
    /// <returns>
    /// <para>True when the ability was inserted.</para>
    /// <para>成功放入时返回 true。</para>
    /// </returns>
    public static bool TryInsertAbility(GameAppContext appContext, ItemStack composable, ResourceRef abilityItem)
    {
        var composableResource = composable.Resolve(appContext);
        if (composableResource?.GetItemKind() != ItemKind.Composable)
        {
            return false;
        }

        if (composable.Abilities.Count >= Math.Max(0, composableResource.MaxAbilitySlots))
        {
            return false;
        }

        var abilityResource = appContext.DataRepository.Get<ItemResource>(abilityItem);
        if (abilityResource?.GetItemKind() != ItemKind.Ability || abilityResource.Ability == null)
        {
            return false;
        }

        if (composable.Abilities.Any(existing =>
                existing.TargetPackId == abilityItem.TargetPackId &&
                existing.ResourceId == abilityItem.ResourceId))
        {
            return false;
        }

        composable.Abilities.Add(abilityItem.Clone());
        return true;
    }

    /// <summary>
    /// <para>Get the composed appearance. Ability items append their own materials to the base materials.</para>
    /// <para>获取组合后的外观。能力物品会把自己的材质追加到基础材质之后。</para>
    /// </summary>
    public static IReadOnlyList<ResourceRef> GetMaterialList(GameAppContext appContext, ItemStack stack)
    {
        var result = new List<ResourceRef>();
        var baseResource = stack.Resolve(appContext);
        if (baseResource == null)
        {
            return result;
        }

        result.AddRange(baseResource.MaterialList);
        if (baseResource.GetItemKind() != ItemKind.Composable)
        {
            return result;
        }

        foreach (var abilityRef in stack.Abilities)
        {
            var abilityResource = appContext.DataRepository.Get<ItemResource>(abilityRef);
            if (abilityResource == null)
            {
                continue;
            }

            result.AddRange(abilityResource.MaterialList);
        }

        return result;
    }
}

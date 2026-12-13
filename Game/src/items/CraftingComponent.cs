using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Game.World;
using GlimmerWorks.Engine.Items;

namespace GlimmerWorks.Game.Items;

/// <summary>
/// <para>
/// Shared crafting logic for every crafting UI: available-recipe filtering, input
/// consumption and output delivery for both player inventory and station containers.
/// </para>
/// <para>
/// 所有合成界面共享的合成逻辑：可用配方过滤、材料消耗与产物发放，支持玩家物品栏和加工站容器。
/// </para>
/// </summary>
public sealed class CraftingComponent(GameWorldContext world)
{
    private readonly GameAppContext _appContext = (GameAppContext)world.AppContext;

    /// <summary>
    /// <para>The player inventory revision used by UIs to detect changes.</para>
    /// <para>供界面检测玩家物品栏变化的版本号。</para>
    /// </summary>
    public int InventoryRevision => world.Inventory.Revision;

    /// <summary>
    /// <para>Collect the player's hotbar and backpack stacks.</para>
    /// <para>收集玩家快捷栏与背包中的物品。</para>
    /// </summary>
    public IReadOnlyList<BaseItem> GetInventoryItems()
    {
        return world.Inventory.GetStacks();
    }

    /// <summary>
    /// <para>Get the recipes in a group whose inputs are satisfied by the player inventory.</para>
    /// <para>获取玩家物品栏能够满足的某组配方。</para>
    /// </summary>
    public IReadOnlyList<RecipeResource> GetAvailableRecipes(string recipeGroup,
        RecipeResource? keepRecipe = null, bool allowDelayed = true)
    {
        return GetAvailableRecipes(world.Inventory, recipeGroup, keepRecipe, allowDelayed);
    }

    /// <summary>
    /// <para>Get the recipes in a group whose inputs are satisfied by a store.</para>
    /// <para>获取某个物品存储能够满足的某组配方。</para>
    /// </summary>
    public IReadOnlyList<RecipeResource> GetAvailableRecipes(IItemStore store, string recipeGroup,
        RecipeResource? keepRecipe = null, bool allowDelayed = true)
    {
        if (string.IsNullOrWhiteSpace(recipeGroup))
        {
            return Array.Empty<RecipeResource>();
        }

        var items = GetRecipeInputs(store);
        return RecipeService.GetRecipesForGroup(_appContext, recipeGroup)
            .Where(recipe => allowDelayed || !recipe.IsDelayed)
            .Where(recipe => ReferenceEquals(recipe, keepRecipe) ||
                             RecipeService.Matches(_appContext, recipe, items))
            .ToArray();
    }

    /// <summary>
    /// <para>Get the recipe a station should automatically use for the current inputs.</para>
    /// <para>获取加工站根据当前输入应自动使用的配方。</para>
    /// </summary>
    public RecipeResource? FindBestRecipe(IItemStore store, string recipeGroup)
    {
        return RecipeService.FindBestRecipe(_appContext, recipeGroup, GetRecipeInputs(store));
    }

    /// <summary>
    /// <para>Whether the player inventory satisfies a recipe.</para>
    /// <para>玩家物品栏是否满足某个配方。</para>
    /// </summary>
    public bool CanCraft(RecipeResource recipe)
    {
        return CanCraft(world.Inventory, recipe);
    }

    /// <summary>
    /// <para>Whether a store satisfies a recipe.</para>
    /// <para>某个物品存储是否满足某个配方。</para>
    /// </summary>
    public bool CanCraft(IItemStore store, RecipeResource recipe)
    {
        return RecipeService.Matches(_appContext, recipe, GetRecipeInputs(store));
    }

    /// <summary>
    /// <para>Consume inputs from the player inventory and grant outputs.</para>
    /// <para>从玩家物品栏消耗材料并发放产物。</para>
    /// </summary>
    public bool TryCraftInstant(RecipeResource recipe)
    {
        return TryCraftInstant(world.Inventory, recipe);
    }

    /// <summary>
    /// <para>Consume inputs from a store and grant outputs to the same store.</para>
    /// <para>从某个物品存储消耗材料，并把产物放回同一个存储。</para>
    /// </summary>
    public bool TryCraftInstant(IItemStore store, RecipeResource recipe)
    {
        if (store is StationStorage stationStorage)
        {
            return stationStorage.TryCraftInstant(recipe, stationStorage.Definition);
        }

        if (recipe.IsDelayed || !store.TryConsumeRecipeInputs(_appContext, recipe))
        {
            return false;
        }

        GiveOutputs(store, recipe);
        return true;
    }

    /// <summary>
    /// <para>Add a recipe's outputs to the player, dropping anything that does not fit.</para>
    /// <para>把配方产物加入玩家物品栏，放不下的掉落到世界中。</para>
    /// </summary>
    public void GiveOutputs(RecipeResource recipe)
    {
        GiveOutputs(world.Inventory, recipe);
    }

    /// <summary>
    /// <para>
    /// Add a recipe's outputs to a store. Station storage only accepts outputs when they
    /// fit; player inventory drops anything that does not fit.
    /// </para>
    /// <para>
    /// 把配方产物加入某个物品存储。加工站存储只在放得下时接收产物；玩家物品栏放不下的
    /// 物品会掉落到世界中。
    /// </para>
    /// </summary>
    public void GiveOutputs(IItemStore store, RecipeResource recipe)
    {
        var outputs = RecipeService.CreateOutputs(_appContext, recipe);
        if (outputs.Count == 0)
        {
            return;
        }

        if (store is StationStorage stationStorage)
        {
            stationStorage.TryAddRecipeOutputs(recipe);
            return;
        }

        var snapshot = world.RenderSnapshot.Current;
        var position = snapshot.HasPlayer ? snapshot.PlayerCurrent : System.Numerics.Vector2.Zero;
        foreach (var output in outputs)
        {
            if (!store.TryAddItem(output))
            {
                ItemDropFactory.Spawn(world, position, output);
            }
        }
    }

    /// <summary>
    /// <para>
    /// Get the item stacks a recipe may read. Station storage exposes only its input zones;
    /// the player inventory exposes the hotbar and backpack.
    /// </para>
    /// <para>
    /// 获取配方可以读取的物品堆叠。加工站存储只暴露输入区；玩家物品栏暴露快捷栏与背包。
    /// </para>
    /// </summary>
    public static IReadOnlyList<BaseItem> GetRecipeInputs(IItemStore store)
    {
        return store is StationStorage stationStorage
            ? stationStorage.GetRecipeInputStacks()
            : store.GetStacks();
    }
}

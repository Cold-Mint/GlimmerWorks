using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Engine.Items;

namespace GlimmerWorks.Game.Items;

/// <summary>
/// <para>Matches recipe inputs against item stacks and builds recipe outputs.</para>
/// <para>根据物品堆叠匹配配方输入，并构建配方产出。</para>
/// </summary>
public static class RecipeService
{
    /// <summary>
    /// <para>Get every recipe registered by the loaded data packs.</para>
    /// <para>获取所有已加载数据包注册的配方。</para>
    /// </summary>
    public static IReadOnlyList<RecipeResource> GetAllRecipes(GameAppContext appContext)
    {
        return appContext.DataRepository.GetResourceList<RecipeResource>().ToArray();
    }

    /// <summary>
    /// <para>Get every recipe that belongs to a recipe group.</para>
    /// <para>获取属于某个配方组的全部配方。</para>
    /// </summary>
    public static IReadOnlyList<RecipeResource> GetRecipesForGroup(GameAppContext appContext, string recipeGroup)
    {
        if (string.IsNullOrWhiteSpace(recipeGroup))
        {
            return Array.Empty<RecipeResource>();
        }

        return appContext.DataRepository.GetResourceList<RecipeResource>()
            .Where(recipe => MatchesGroup(recipe, recipeGroup))
            .OrderBy(recipe => recipe.ResourceId, StringComparer.Ordinal)
            .ToArray();
    }

    /// <summary>
    /// <para>Find every recipe whose tag inputs can be satisfied by the given items.</para>
    /// <para>查找所有输入标签能够被给定物品满足的配方。</para>
    /// </summary>
    public static IReadOnlyList<RecipeResource> FindMatchingRecipes(GameAppContext appContext,
        IEnumerable<ItemStack> items)
    {
        return FindMatchingRecipes(appContext, null, items);
    }

    /// <summary>
    /// <para>Find matching recipes inside one recipe group. Pass <c>null</c> to search all groups.</para>
    /// <para>在某个配方组内查找可用配方。传入 <c>null</c> 表示搜索所有配方组。</para>
    /// </summary>
    public static IReadOnlyList<RecipeResource> FindMatchingRecipes(GameAppContext appContext,
        string? recipeGroup, IEnumerable<ItemStack> items)
    {
        var itemList = items.ToArray();
        return appContext.DataRepository.GetResourceList<RecipeResource>()
            .Where(recipe => string.IsNullOrWhiteSpace(recipeGroup) || MatchesGroup(recipe, recipeGroup))
            .Where(recipe => Matches(appContext, recipe, itemList))
            .ToArray();
    }

    /// <summary>
    /// <para>
    /// Pick the best recipe in a group for automatic stations. Priority is considered
    /// first, then recipes with more distinct inputs, then larger total input counts,
    /// and finally the resource id for a stable result.
    /// </para>
    /// <para>
    /// 为自动加工站选择某个配方组中的最佳配方。先比较优先级，再比较输入种类数量、
    /// 总输入数量，最后按资源 ID 稳定排序。
    /// </para>
    /// </summary>
    public static RecipeResource? FindBestRecipe(GameAppContext appContext, string recipeGroup,
        IEnumerable<ItemStack> items)
    {
        if (string.IsNullOrWhiteSpace(recipeGroup))
        {
            return null;
        }

        var itemList = items as IReadOnlyList<ItemStack> ?? items.ToArray();
        return GetRecipesForGroup(appContext, recipeGroup)
            .Where(recipe => Matches(appContext, recipe, itemList))
            .OrderByDescending(recipe => recipe.Priority)
            .ThenByDescending(recipe => recipe.Inputs.Count)
            .ThenByDescending(recipe => recipe.Inputs.Sum(input => Math.Max(0, input.Count)))
            .ThenBy(recipe => recipe.ResourceId, StringComparer.Ordinal)
            .FirstOrDefault();
    }

    /// <summary>
    /// <para>Whether the given item stacks satisfy every input of a recipe.</para>
    /// <para>给定物品堆叠是否满足配方的全部输入。</para>
    /// </summary>
    public static bool Matches(GameAppContext appContext, RecipeResource recipe, IEnumerable<ItemStack> items)
    {
        var itemList = items as IReadOnlyList<ItemStack> ?? items.ToArray();
        return TryBuildConsumptionPlan(appContext, recipe, itemList, out _);
    }

    /// <summary>
    /// <para>Build the exact item stacks that a recipe would consume.</para>
    /// <para>构建配方将会消耗的具体物品堆叠。</para>
    /// </summary>
    public static bool TryBuildConsumptionPlan(GameAppContext appContext, RecipeResource recipe,
        IReadOnlyList<ItemStack> items, out IReadOnlyList<RecipeConsumption> consumption)
    {
        var available = new List<AvailableItem>();
        foreach (var stack in items)
        {
            if (stack.Count <= 0)
            {
                continue;
            }

            var item = stack.Resolve(appContext);
            if (item == null)
            {
                continue;
            }

            available.Add(new AvailableItem(stack, item, stack.Count));
        }

        foreach (var input in recipe.Inputs)
        {
            var remaining = Math.Max(0, input.Count);
            for (var index = 0; index < available.Count && remaining > 0; index++)
            {
                var entry = available[index];
                if (entry.Remaining <= 0 || !input.Matches(entry.Item))
                {
                    continue;
                }

                var used = Math.Min(remaining, entry.Remaining);
                entry.Remaining -= used;
                entry.Consumed += used;
                remaining -= used;
            }

            if (remaining > 0)
            {
                consumption = Array.Empty<RecipeConsumption>();
                return false;
            }
        }

        if (recipe.Inputs.Count == 0)
        {
            consumption = Array.Empty<RecipeConsumption>();
            return false;
        }

        consumption = available
            .Where(static entry => entry.Consumed > 0)
            .Select(static entry => new RecipeConsumption(entry.Stack, entry.Consumed))
            .ToArray();
        return true;
    }

    /// <summary>
    /// <para>Create the fixed item stacks produced by a recipe.</para>
    /// <para>创建配方产出的固定物品堆叠。</para>
    /// </summary>
    public static IReadOnlyList<ItemStack> CreateOutputs(RecipeResource recipe)
    {
        var result = new List<ItemStack>(recipe.Outputs.Count);
        foreach (var output in recipe.Outputs)
        {
            if (string.IsNullOrEmpty(output.Item.ResourceId))
            {
                continue;
            }

            result.Add(new ItemStack
            {
                Item = output.Item.Clone(),
                Count = Math.Max(1, output.Count)
            });
        }

        return result;
    }

    private static bool MatchesGroup(RecipeResource recipe, string recipeGroup)
    {
        return string.Equals(recipe.RecipeGroup, recipeGroup, StringComparison.OrdinalIgnoreCase);
    }

    private sealed class AvailableItem(ItemStack stack, ItemResource item, int remaining)
    {
        public ItemStack Stack { get; } = stack;

        public ItemResource Item { get; } = item;

        public int Remaining { get; set; } = remaining;

        public int Consumed { get; set; }
    }
}

/// <summary>
/// <para>How many items a recipe consumes from one specific stack.</para>
/// <para>配方从某一个具体物品堆叠中消耗的数量。</para>
/// </summary>
public readonly record struct RecipeConsumption(ItemStack Stack, int Count);

using GlimmerWorks.Engine.Mods.Resources;

namespace GlimmerWorks.Engine.Items;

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
    public static IReadOnlyList<RecipeResource> GetAllRecipes(AppContext appContext)
    {
        return appContext.DataRepository.GetResourceList<RecipeResource>().ToArray();
    }

    /// <summary>
    /// <para>Get every recipe that belongs to a recipe group.</para>
    /// <para>获取属于某个配方组的全部配方。</para>
    /// </summary>
    public static IReadOnlyList<RecipeResource> GetRecipesForGroup(AppContext appContext, string recipeGroup)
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
    /// <para>Find a recipe group definition by its group id.</para>
    /// <para>按组 ID 查找配方组定义。</para>
    /// </summary>
    public static RecipeGroupResource? FindRecipeGroup(AppContext appContext, string groupId)
    {
        if (string.IsNullOrWhiteSpace(groupId))
        {
            return null;
        }

        return appContext.DataRepository.GetResourceList<RecipeGroupResource>()
            .FirstOrDefault(group => string.Equals(group.GetGroupId(), groupId,
                StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// <para>Get the icon material layers of a recipe group.</para>
    /// <para>获取配方组的图标材质图层。</para>
    /// </summary>
    public static IReadOnlyList<MaterialLayer> GetGroupIconMaterialLayers(
        AppContext appContext, string groupId)
    {
        return FindRecipeGroup(appContext, groupId)?.MaterialLayerList ?? [];
    }

    /// <summary>
    /// <para>Find every recipe whose tag inputs can be satisfied by the given items.</para>
    /// <para>查找所有输入标签能够被给定物品满足的配方。</para>
    /// </summary>
    public static IReadOnlyList<RecipeResource> FindMatchingRecipes(AppContext appContext,
        IEnumerable<BaseItem> items)
    {
        return FindMatchingRecipes(appContext, null, items);
    }

    /// <summary>
    /// <para>Find matching recipes inside one recipe group. Pass <c>null</c> to search all groups.</para>
    /// <para>在某个配方组内查找可用配方。传入 <c>null</c> 表示搜索所有配方组。</para>
    /// </summary>
    public static IReadOnlyList<RecipeResource> FindMatchingRecipes(AppContext appContext,
        string? recipeGroup, IEnumerable<BaseItem> items)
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
    public static RecipeResource? FindBestRecipe(AppContext appContext, string recipeGroup,
        IEnumerable<BaseItem> items)
    {
        if (string.IsNullOrWhiteSpace(recipeGroup))
        {
            return null;
        }

        var itemList = items as IReadOnlyList<BaseItem> ?? items.ToArray();
        return GetRecipesForGroup(appContext, recipeGroup)
            .Where(recipe => Matches(appContext, recipe, itemList))
            .OrderByDescending(recipe => recipe.Priority)
            .ThenByDescending(recipe => recipe.Inputs.Count)
            .ThenByDescending(recipe => recipe.Inputs.Sum(input => System.Math.Max(0, input.Count)))
            .ThenBy(recipe => recipe.ResourceId, StringComparer.Ordinal)
            .FirstOrDefault();
    }

    /// <summary>
    /// <para>Whether the given item stacks satisfy every input of a recipe.</para>
    /// <para>给定物品堆叠是否满足配方的全部输入。</para>
    /// </summary>
    public static bool Matches(AppContext appContext, RecipeResource recipe, IEnumerable<BaseItem> items)
    {
        var itemList = items as IReadOnlyList<BaseItem> ?? items.ToArray();
        return TryBuildConsumptionPlan(appContext, recipe, itemList, out _);
    }

    /// <summary>
    /// <para>Build the exact item stacks that a recipe would consume.</para>
    /// <para>构建配方将会消耗的具体物品堆叠。</para>
    /// </summary>
    public static bool TryBuildConsumptionPlan(AppContext appContext, RecipeResource recipe,
        IReadOnlyList<BaseItem> items, out IReadOnlyList<RecipeConsumption> consumption)
    {
        return TryBuildConsumptionPlan(appContext, recipe, items, out consumption, null);
    }

    /// <summary>
    /// <para>
    /// Get the required and matched amount of every recipe input. The matching order is
    /// the same as <see cref="TryBuildConsumptionPlan(AppContext, RecipeResource,
    /// IReadOnlyList{BaseItem}, out IReadOnlyList{RecipeConsumption})"/>, so shared tags do
    /// not count the same item twice.
    /// </para>
    /// <para>
    /// 获取每条配方输入的需求量与已匹配量。匹配顺序与
    /// <see cref="TryBuildConsumptionPlan(AppContext, RecipeResource,
    /// IReadOnlyList{BaseItem}, out IReadOnlyList{RecipeConsumption})"/> 一致，共享标签不会
    /// 把同一物品重复计算。
    /// </para>
    /// </summary>
    public static IReadOnlyList<RecipeInputStatus> GetInputStatuses(AppContext appContext,
        RecipeResource recipe, IReadOnlyList<BaseItem> items)
    {
        var statuses = new List<RecipeInputStatus>(recipe.Inputs.Count);
        TryBuildConsumptionPlan(appContext, recipe, items, out _, statuses);
        return statuses;
    }

    private static bool TryBuildConsumptionPlan(AppContext appContext, RecipeResource recipe,
        IReadOnlyList<BaseItem> items, out IReadOnlyList<RecipeConsumption> consumption,
        List<RecipeInputStatus>? inputStatuses)
    {
        var available = new List<AvailableItem>();
        foreach (var stack in items)
        {
            if (stack.Count <= 0)
            {
                continue;
            }

            available.Add(new AvailableItem(stack, stack.Definition, stack.Count));
        }

        var allInputsSatisfied = recipe.Inputs.Count > 0;
        inputStatuses?.Clear();
        foreach (var input in recipe.Inputs)
        {
            var required = System.Math.Max(0, input.Count);
            var remaining = required;
            for (var index = 0; index < available.Count && remaining > 0; index++)
            {
                var entry = available[index];
                if (entry.Remaining <= 0 || !input.Matches(entry.Item))
                {
                    continue;
                }

                var used = System.Math.Min(remaining, entry.Remaining);
                entry.Remaining -= used;
                entry.Consumed += used;
                remaining -= used;
            }

            var matched = required - remaining;
            inputStatuses?.Add(new RecipeInputStatus(input.Tag, required, matched));
            if (remaining > 0)
            {
                allInputsSatisfied = false;
            }
        }

        if (!allInputsSatisfied)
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
    public static IReadOnlyList<BaseItem> CreateOutputs(AppContext appContext, RecipeResource recipe)
    {
        var itemFactory = appContext.ItemFactory;
        if (itemFactory == null)
        {
            return Array.Empty<BaseItem>();
        }

        var result = new List<BaseItem>(recipe.Outputs.Count);
        foreach (var output in recipe.Outputs)
        {
            if (string.IsNullOrEmpty(output.Item.ResourceId))
            {
                continue;
            }

            var item = itemFactory.Create(appContext, output.Item, System.Math.Max(1, output.Count));
            if (item != null)
            {
                result.Add(item);
            }
        }

        return result;
    }

    private static bool MatchesGroup(RecipeResource recipe, string recipeGroup)
    {
        return string.Equals(recipe.RecipeGroup, recipeGroup, StringComparison.OrdinalIgnoreCase);
    }

    private sealed class AvailableItem(BaseItem stack, ItemResource item, int remaining)
    {
        public BaseItem Stack { get; } = stack;

        public ItemResource Item { get; } = item;

        public int Remaining { get; set; } = remaining;

        public int Consumed { get; set; }
    }
}

/// <summary>
/// <para>How many items a recipe consumes from one specific stack.</para>
/// <para>配方从某一个具体物品堆叠中消耗的数量。</para>
/// </summary>
public readonly record struct RecipeConsumption(BaseItem Stack, int Count);

/// <summary>
/// <para>Required and matched amount for one recipe input line.</para>
/// <para>一条配方输入的需求量与已匹配量。</para>
/// </summary>
public readonly record struct RecipeInputStatus(string Tag, int Required, int Available)
{
    /// <summary>
    /// <para>The number of items still missing for this input.</para>
    /// <para>该输入仍然缺少的数量。</para>
    /// </summary>
    public int Missing => System.Math.Max(0, Required - Available);

    /// <summary>
    /// <para>Whether this input has enough matching items.</para>
    /// <para>该输入是否有足够的匹配物品。</para>
    /// </summary>
    public bool IsSatisfied => Missing == 0;
}

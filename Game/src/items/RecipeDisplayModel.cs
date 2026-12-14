using GlimmerWorks.Engine.Items;
using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Engine.Mods.Resources;

namespace GlimmerWorks.Game.Items;

/// <summary>
/// <para>
/// Shared display model for one recipe. Both the hand-crafting page and the station
/// crafting page use it so recipe labels, input names and missing-material states stay
/// consistent.
/// </para>
/// <para>
/// 单个配方的共享展示模型。手工合成页与加工站合成页共用它，保证配方名称、材料名称和
/// 缺少材料状态保持一致。
/// </para>
/// </summary>
public sealed class RecipeDisplayModel
{
    private RecipeDisplayModel(RecipeResource recipe, string outputLabel,
        IReadOnlyList<RecipeInputDisplayModel> inputs, bool canCraft)
    {
        Recipe = recipe;
        OutputLabel = outputLabel;
        Inputs = inputs;
        CanCraft = canCraft;
    }

    /// <summary>
    /// <para>The underlying recipe resource.</para>
    /// <para>底层配方资源。</para>
    /// </summary>
    public RecipeResource Recipe { get; }

    /// <summary>
    /// <para>Localized output names and counts, for example <c>Workbench x1</c>.</para>
    /// <para>本地化后的产物名称与数量，例如 <c>工作台 x1</c>。</para>
    /// </summary>
    public string OutputLabel { get; }

    /// <summary>
    /// <para>One entry for every input line of the recipe.</para>
    /// <para>配方每条输入对应的一个条目。</para>
    /// </summary>
    public IReadOnlyList<RecipeInputDisplayModel> Inputs { get; }

    /// <summary>
    /// <para>Whether the inspected items satisfy every input.</para>
    /// <para>参与检查的物品是否满足全部输入。</para>
    /// </summary>
    public bool CanCraft { get; }

    /// <summary>
    /// <para>
    /// Whether at least one required input item is present. Recipes without any matching
    /// material are hidden from the crafting list.
    /// </para>
    /// <para>
    /// 是否至少拥有一种所需材料。完全没有任何匹配材料的配方会从合成列表中隐藏。
    /// </para>
    /// </summary>
    public bool HasAnyInput => Inputs.Any(static input => input.Available > 0);

    /// <summary>
    /// <para>Whether this recipe needs craft time to finish.</para>
    /// <para>该配方是否需要制作时间。</para>
    /// </summary>
    public bool IsDelayed => Recipe.IsDelayed;

    /// <summary>
    /// <para>Craft time in ticks.</para>
    /// <para>制作时间（Tick）。</para>
    /// </summary>
    public int CraftTimeTicks => Recipe.CraftTimeTicks;

    /// <summary>
    /// <para>Build a display model for the given recipe and input items.</para>
    /// <para>为指定配方和输入物品构建展示模型。</para>
    /// </summary>
    public static RecipeDisplayModel Create(GameAppContext appContext, RecipeResource recipe,
        IReadOnlyList<BaseItem> items)
    {
        var statuses = RecipeService.GetInputStatuses(appContext, recipe, items);
        var inputs = new List<RecipeInputDisplayModel>(statuses.Count);
        var canCraft = statuses.Count > 0;
        foreach (var status in statuses)
        {
            inputs.Add(new RecipeInputDisplayModel(
                status.Tag,
                status.Required,
                status.Available));
            canCraft &= status.IsSatisfied;
        }

        return new RecipeDisplayModel(recipe, FormatOutputs(appContext, recipe), inputs, canCraft);
    }

    private static string FormatOutputs(GameAppContext appContext, RecipeResource recipe)
    {
        var outputs = recipe.Outputs
            .Select(output => $"{GetItemName(appContext, output.Item)} x{Math.Max(1, output.Count)}")
            .ToArray();
        return outputs.Length > 0 ? string.Join(", ", outputs) : recipe.ResourceId;
    }

    private static string GetItemName(GameAppContext appContext, ResourceRef itemReference)
    {
        var item = appContext.DataRepository.Get<ItemResource>(itemReference);
        return item?.GetDisplayName(appContext) ?? itemReference.ResourceId;
    }
}

/// <summary>
/// <para>Display state for one input line of a recipe.</para>
/// <para>配方一条输入的展示状态。</para>
/// </summary>
public sealed class RecipeInputDisplayModel
{
    public RecipeInputDisplayModel(string tag, int required, int available)
    {
        Tag = tag;
        Required = required;
        Available = available;
    }

    /// <summary>
    /// <para>The tag required by the recipe.</para>
    /// <para>配方要求的标签。</para>
    /// </summary>
    public string Tag { get; }

    /// <summary>
    /// <para>Required amount.</para>
    /// <para>需求数量。</para>
    /// </summary>
    public int Required { get; }

    /// <summary>
    /// <para>Matched amount from the inspected items.</para>
    /// <para>参与检查的物品中匹配到的数量。</para>
    /// </summary>
    public int Available { get; }

    /// <summary>
    /// <para>The number of items still missing.</para>
    /// <para>仍然缺少的数量。</para>
    /// </summary>
    public int Missing => Math.Max(0, Required - Available);

    /// <summary>
    /// <para>Whether this input is satisfied.</para>
    /// <para>该输入是否已满足。</para>
    /// </summary>
    public bool IsSatisfied => Missing == 0;

    /// <summary>
    /// <para>Format the localized tag-matching <c>tag current/required</c> line.</para>
    /// <para>格式化按标签匹配的“标签 当前/需求”文本。</para>
    /// </summary>
    public string GetProgressText(GameAppContext appContext)
    {
        var tagName = appContext.GetTagDisplayName(Tag);
        return appContext.Localizer["crafting.input_progress", tagName, Available, Required].Value;
    }
}

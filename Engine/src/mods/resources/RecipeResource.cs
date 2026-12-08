using GlimmerWorks.Engine.Attributes;
using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Engine.Mods.Resources;

/// <summary>
/// <para>A data-pack recipe. Inputs match items by tag, while outputs are fixed item references.</para>
/// <para>数据包配方。输入按标签匹配物品，输出是固定的物品引用。</para>
/// </summary>
[UsedImplicitly]
[DataPackResource("recipe")]
public class RecipeResource : Resource
{
    /// <summary>
    /// <para>Items required by this recipe. Each requirement matches any item carrying the tag.</para>
    /// <para>配方需要的物品。每条需求会匹配任何拥有该标签的物品。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("inputs")]
    public List<RecipeInputResource> Inputs { get; set; } = [];

    /// <summary>
    /// <para>Fixed items produced by this recipe.</para>
    /// <para>配方产出的固定物品。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("outputs")]
    public List<RecipeOutputResource> Outputs { get; set; } = [];

    /// <summary>
    /// <para>Time required to craft, in ticks. Zero or negative means the recipe is instant.</para>
    /// <para>制作所需的 Tick 数。小于等于 0 表示该配方是瞬发配方。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("craft_time_ticks")]
    public int CraftTimeTicks { get; set; }

    /// <summary>
    /// <para>The recipe group this recipe belongs to. Stations only show recipes from their own group.</para>
    /// <para>该配方所属的配方组。加工站只会显示自己配方组中的配方。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("recipe_group")]
    public string RecipeGroup { get; set; } = string.Empty;

    /// <summary>
    /// <para>
    /// Selection priority for automatic stations. Higher values win when several
    /// recipes can be built from the same input items.
    /// </para>
    /// <para>
    /// 自动加工站的选择优先级。多个配方都能使用相同输入时，数值更高的优先。
    /// </para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("priority")]
    public int Priority { get; set; }

    /// <summary>
    /// <para>Whether this recipe needs time to finish, like a furnace or other processing station.</para>
    /// <para>该配方是否需要时间完成，例如熔炉或其他加工站台。</para>
    /// </summary>
    public bool IsDelayed => CraftTimeTicks > 0;

    public override void BeforeRegister(string selfPackId)
    {
        base.BeforeRegister(selfPackId);
        foreach (var output in Outputs)
        {
            if (!string.IsNullOrEmpty(output.Item.ResourceType) || !string.IsNullOrEmpty(output.Item.ResourceId))
            {
                output.Item.RequesterPackId = selfPackId;
            }
        }
    }
}

/// <summary>
/// <para>One recipe input. The tag is matched against <see cref="ItemResource.Tags"/>.</para>
/// <para>一条配方输入。标签会与 <see cref="ItemResource.Tags"/> 匹配。</para>
/// </summary>
[UsedImplicitly]
public class RecipeInputResource
{
    /// <summary>
    /// <para>The tag an input item must have.</para>
    /// <para>输入物品必须拥有的标签。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("tag")]
    public string Tag { get; set; } = string.Empty;

    /// <summary>
    /// <para>The number of matching items required.</para>
    /// <para>需要的匹配物品数量。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("count")]
    public int Count { get; set; } = 1;

    /// <summary>
    /// <para>Whether an item resource satisfies this input.</para>
    /// <para>某个物品资源是否满足该输入。</para>
    /// </summary>
    public bool Matches(ItemResource item)
    {
        return item.HasTag(Tag);
    }
}

/// <summary>
/// <para>One fixed recipe output.</para>
/// <para>一条固定的配方输出。</para>
/// </summary>
[UsedImplicitly]
public class RecipeOutputResource
{
    /// <summary>
    /// <para>The item produced by this output.</para>
    /// <para>该输出产出的物品。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("item")]
    public ResourceRef Item { get; set; } = new();

    /// <summary>
    /// <para>The number of items produced.</para>
    /// <para>产出的物品数量。</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("count")]
    public int Count { get; set; } = 1;
}

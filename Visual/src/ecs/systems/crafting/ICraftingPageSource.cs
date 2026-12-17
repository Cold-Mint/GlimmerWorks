using GlimmerWorks.Core.Mods.Resources;
using GlimmerWorks.Visual.Items;
using GlimmerWorks.Visual.Ui.Tools;

namespace GlimmerWorks.Visual.Ecs.systems.Crafting;

/// <summary>
/// <para>
/// Supplies recipes, item sources and crafting state to a <see cref="CraftingPage"/>.
/// The page itself is recipe-group driven; the source decides how each group is stored
/// and how crafting requests are handled.
/// </para>
/// <para>
/// 为 <see cref="CraftingPage"/> 提供配方、物品来源与制作状态。页面本身由配方组驱动，
/// 来源负责决定每个配方组使用哪个存储，以及如何处理制作请求。
/// </para>
/// </summary>
public interface ICraftingPageSource
{
    /// <summary>
    /// <para>Whether the player-inventory footer is shown on this page.</para>
    /// <para>该页面是否显示玩家物品栏底栏。</para>
    /// </summary>
    bool ShowInventoryFooter { get; }

    /// <summary>
    /// <para>Material layers used to draw the page's tab icon.</para>
    /// <para>用于绘制页面标签图标的材质图层。</para>
    /// </summary>
    IReadOnlyList<MaterialLayer> GetIconMaterialLayers(ToolWindowContext? context);

    /// <summary>
    /// <para>Whether the page is available for the current tool-window context.</para>
    /// <para>该页面在当前工具窗口上下文中是否可用。</para>
    /// </summary>
    bool IsAvailable(ToolWindowContext? context);

    /// <summary>
    /// <para>Build the page title, usually station name + page title.</para>
    /// <para>构建页面标题，通常是加工站名称 + 页面标题。</para>
    /// </summary>
    string GetTitle(ToolWindowContext? context, string title);

    /// <summary>
    /// <para>Whether the recipe grid is shown. Automatic stations hide it.</para>
    /// <para>是否显示配方格子。自动加工站会隐藏它。</para>
    /// </summary>
    bool ShowRecipeList(ToolWindowContext? context);

    /// <summary>
    /// <para>Whether the selected recipe is controlled by the source instead of the player.</para>
    /// <para>选中的配方是否由来源控制，而不是由玩家选择。</para>
    /// </summary>
    bool IsAutomaticSelection(ToolWindowContext? context);

    /// <summary>
    /// <para>A revision that changes whenever the visible recipe state changes.</para>
    /// <para>可见配方状态变化时递增的版本号。</para>
    /// </summary>
    int GetRevision(ToolWindowContext? context);

    /// <summary>
    /// <para>Called before the page rebuilds for a new tool-window context.</para>
    /// <para>页面针对新工具窗口上下文重建前调用。</para>
    /// </summary>
    void OnContextChanged(ToolWindowContext? context);

    /// <summary>
    /// <para>Build recipe display models for every requested recipe group.</para>
    /// <para>为传入的每个配方组构建配方展示模型。</para>
    /// </summary>
    IReadOnlyList<RecipeDisplayModel> BuildRecipes(IReadOnlyList<string> recipeGroups,
        ToolWindowContext? context);

    /// <summary>
    /// <para>Get the recipe that should be selected after rebuilding.</para>
    /// <para>获取重建后应当选中的配方。</para>
    /// </summary>
    RecipeResource? GetPreferredRecipe(RecipeResource? current, ToolWindowContext? context);

    /// <summary>
    /// <para>Get the current status and button state for the selected recipe.</para>
    /// <para>获取当前选中配方的状态与按钮状态。</para>
    /// </summary>
    CraftingPageState GetState(RecipeDisplayModel? selected, ToolWindowContext? context);

    /// <summary>
    /// <para>Handle a craft button click.</para>
    /// <para>处理制作按钮点击。</para>
    /// </summary>
    void RequestCraft(RecipeResource recipe, ToolWindowContext? context);
}

/// <summary>
/// <para>Status values passed from a crafting source to the shared panel.</para>
/// <para>由配方来源传给共享面板的状态值。</para>
/// </summary>
public readonly record struct CraftingPageState(
    string Status,
    string ActionLabel,
    bool CraftButtonVisible,
    bool CraftButtonEnabled,
    float Progress,
    bool ShowProgress);

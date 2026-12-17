using GlimmerWorks.Core.Items;
using GlimmerWorks.Core.Mods.Resources;
using GlimmerWorks.Visual.Items;
using GlimmerWorks.Visual.Ui.Tools;
using GlimmerWorks.Visual.World;

namespace GlimmerWorks.Visual.Ecs.systems.Crafting;

/// <summary>
/// <para>Recipe source for hand crafting. All groups use the player's inventory.</para>
/// <para>手工合成的配方来源。所有配方组都使用玩家物品栏。</para>
/// </summary>
public sealed class HandCraftingPageSource(
    GameWorldContext world,
    Action<RecipeResource> enqueueCraft) : ICraftingPageSource
{
    private readonly GameAppContext _appContext = (GameAppContext)world.AppContext;

    public bool ShowInventoryFooter => false;

    public IReadOnlyList<MaterialLayer> GetIconMaterialLayers(ToolWindowContext? context)
    {
        return RecipeService.GetGroupIconMaterialLayers(_appContext, RecipeGroups.Hand);
    }

    public bool IsAvailable(ToolWindowContext? context)
    {
        return context?.Station is not { IsCrafting: true };
    }

    public string GetTitle(ToolWindowContext? context, string title)
    {
        return title;
    }

    public bool ShowRecipeList(ToolWindowContext? context)
    {
        return true;
    }

    public bool IsAutomaticSelection(ToolWindowContext? context)
    {
        return false;
    }

    public int GetRevision(ToolWindowContext? context)
    {
        return world.Inventory.Revision;
    }

    public void OnContextChanged(ToolWindowContext? context)
    {
    }

    public IReadOnlyList<RecipeDisplayModel> BuildRecipes(IReadOnlyList<string> recipeGroups,
        ToolWindowContext? context)
    {
        var items = CraftingComponent.GetRecipeInputs(world.Inventory);
        var seen = new HashSet<RecipeResource>();
        var result = new List<RecipeDisplayModel>();
        foreach (var group in recipeGroups)
        {
            foreach (var recipe in RecipeService.GetRecipesForGroup(_appContext, group))
            {
                if (recipe.IsDelayed || !seen.Add(recipe))
                {
                    continue;
                }

                var display = RecipeDisplayModel.Create(_appContext, recipe, items);
                if (display.HasAnyInput)
                {
                    result.Add(display);
                }
            }
        }

        return result;
    }

    public RecipeResource? GetPreferredRecipe(RecipeResource? current, ToolWindowContext? context)
    {
        return current;
    }

    public CraftingPageState GetState(RecipeDisplayModel? selected, ToolWindowContext? context)
    {
        var canCraft = selected?.CanCraft ?? false;
        var status = selected == null
            ? string.Empty
            : canCraft
                ? _appContext.Localizer["crafting.ready"].Value
                : _appContext.Localizer["crafting.missing_items"].Value;
        return new CraftingPageState(
            status,
            _appContext.Localizer["crafting.craft"].Value,
            selected != null,
            canCraft,
            0.0F,
            false);
    }

    public void RequestCraft(RecipeResource recipe, ToolWindowContext? context)
    {
        enqueueCraft(recipe);
    }
}

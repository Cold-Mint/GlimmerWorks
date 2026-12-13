using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Game.Items;
using GlimmerWorks.Game.Ui.Tools;
using GlimmerWorks.Game.World;

namespace GlimmerWorks.Game.Ecs.systems.Crafting;

/// <summary>
/// <para>
/// Recipe source for crafting stations. Station groups use the station storage; the
/// hand group inside a manual station page uses the player inventory.
/// </para>
/// <para>
/// 加工站的配方来源。加工站配方组使用加工站存储；手动加工站页面中的手工配方组
/// 使用玩家物品栏。
/// </para>
/// </summary>
public sealed class StationCraftingPageSource(
    GameWorldContext world,
    StationCraftingScheduler scheduler) : ICraftingPageSource
{
    private readonly GameAppContext _appContext = (GameAppContext)world.AppContext;
    private readonly HashSet<RecipeResource> _handRecipes = [];

    private StationResource? _station;
    private StationStorage? _storage;
    private TileVector _tile;
    private string _actionLabel = string.Empty;

    public bool ShowInventoryFooter => true;

    public IReadOnlyList<MaterialLayer> GetIconMaterialLayers(ToolWindowContext? context)
    {
        return _station == null
            ? []
            : RecipeService.GetGroupIconMaterialLayers(_appContext, _station.RecipeGroup);
    }

    public bool IsAvailable(ToolWindowContext? context)
    {
        return context?.Station is { IsCrafting: true } station &&
               !string.IsNullOrWhiteSpace(station.RecipeGroup);
    }

    public string GetTitle(ToolWindowContext? context, string title)
    {
        return context?.Station is { } station
            ? $"{station.GetDisplayName(_appContext)} · {title}"
            : title;
    }

    public bool ShowRecipeList(ToolWindowContext? context)
    {
        return _station is not { IsAutoRecipeSelection: true };
    }

    public bool IsAutomaticSelection(ToolWindowContext? context)
    {
        return _station is { IsAutoRecipeSelection: true };
    }

    public int GetRevision(ToolWindowContext? context)
    {
        if (_station == null)
        {
            return -1;
        }

        return HashCode.Combine(
            world.Inventory.Revision,
            _storage?.Revision ?? -1,
            _storage?.LayoutRevision ?? -1);
    }

    public void OnContextChanged(ToolWindowContext? context)
    {
        var station = context?.Station;
        if (station == null || !station.IsCrafting || string.IsNullOrWhiteSpace(station.RecipeGroup))
        {
            Clear();
            return;
        }

        if (ReferenceEquals(_station, station) &&
            _tile == context!.StationTile &&
            ReferenceEquals(_storage, context.Storage))
        {
            return;
        }

        _station = station;
        _storage = context!.Storage;
        _tile = context.StationTile;
        _actionLabel = GetStationActionLabel(station);
        _handRecipes.Clear();
        scheduler.Synchronize(_tile, _station, _storage);
    }

    public IReadOnlyList<RecipeDisplayModel> BuildRecipes(IReadOnlyList<string> recipeGroups,
        ToolWindowContext? context)
    {
        if (_station == null)
        {
            return [];
        }

        _handRecipes.Clear();
        var seen = new HashSet<RecipeResource>();
        var result = new List<RecipeDisplayModel>();
        var activeRecipe = scheduler.GetCurrentOrPendingRecipe(_tile);
        foreach (var group in recipeGroups)
        {
            // If a station itself uses the hand group, treat it as a station group so its
            // recipes consume station storage instead of the player inventory.
            // 如果加工站本身使用 hand 配方组，则按加工站处理，消耗加工站存储而不是玩家背包。
            var isHandGroup = string.Equals(group, RecipeGroups.Hand, StringComparison.OrdinalIgnoreCase) &&
                              !string.Equals(group, _station.RecipeGroup, StringComparison.OrdinalIgnoreCase);
            var store = isHandGroup ? (IItemStore)world.Inventory : GetStore();
            var items = CraftingComponent.GetRecipeInputs(store);
            foreach (var recipe in RecipeService.GetRecipesForGroup(_appContext, group))
            {
                if (!seen.Add(recipe) || (isHandGroup && recipe.IsDelayed))
                {
                    continue;
                }

                var display = RecipeDisplayModel.Create(_appContext, recipe, items);
                if (isHandGroup)
                {
                    if (!display.HasAnyInput)
                    {
                        continue;
                    }

                    _handRecipes.Add(recipe);
                }
                else if (!display.HasAnyInput && !ReferenceEquals(recipe, activeRecipe))
                {
                    continue;
                }

                result.Add(display);
            }
        }

        return result;
    }

    public RecipeResource? GetPreferredRecipe(RecipeResource? current, ToolWindowContext? context)
    {
        if (_station == null)
        {
            return null;
        }

        if (_station.IsAutoRecipeSelection)
        {
            return scheduler.GetCurrentOrPendingRecipe(_tile) ??
                   world.Crafting.FindBestRecipe(GetStore(), _station.RecipeGroup);
        }

        return current;
    }

    public CraftingPageState GetState(RecipeDisplayModel? selected, ToolWindowContext? context)
    {
        if (_station == null)
        {
            return new CraftingPageState(string.Empty, _actionLabel, false, false, 0.0F, false);
        }

        if (selected == null)
        {
            return new CraftingPageState(string.Empty, _actionLabel, false, false, 0.0F, false);
        }

        var handRecipe = _handRecipes.Contains(selected.Recipe);
        var snapshot = handRecipe ? default : scheduler.GetSnapshot(_tile);
        var tick = scheduler.CurrentTick;

        var inputsOk = selected.CanCraft;
        var fuelOk = handRecipe || (_storage?.HasFuel(_station) ?? true);
        var outputOk = handRecipe || (_storage?.CanFitRecipeOutputs(selected.Recipe) ?? true);
        var queueSize = _station.EffectiveQueueSize;
        var queueFull = !handRecipe && selected.Recipe.IsDelayed &&
                        snapshot.QueuedCount >= queueSize;
        var canCraft = inputsOk && fuelOk && outputOk && !queueFull;
        var progress = handRecipe ? 0.0F : snapshot.ActiveJob?.GetProgress(tick) ?? 0.0F;
        var showProgress = !handRecipe && snapshot.ActiveJob != null;
        var status = handRecipe
            ? inputsOk
                ? _appContext.Localizer["crafting.ready"].Value
                : _appContext.Localizer["crafting.missing_items"].Value
            : BuildStationStatus(selected, snapshot, inputsOk, fuelOk, outputOk, queueFull,
                queueSize, tick);
        var actionLabel = handRecipe
            ? _appContext.Localizer["crafting.craft"].Value
            : _actionLabel;
        var buttonVisible = handRecipe || !_station.AutoStartsAutomatically;

        return new CraftingPageState(status, actionLabel, buttonVisible, canCraft, progress,
            showProgress);
    }

    public void RequestCraft(RecipeResource recipe, ToolWindowContext? context)
    {
        if (_handRecipes.Contains(recipe))
        {
            scheduler.RequestHandCraft(recipe);
            return;
        }

        if (_station != null)
        {
            scheduler.RequestCraft(_tile, recipe, _station, _storage);
        }
    }

    private string BuildStationStatus(RecipeDisplayModel display, StationCraftingSnapshot snapshot,
        bool inputsOk, bool fuelOk, bool outputOk, bool queueFull, int queueSize, long tick)
    {
        if (snapshot.OutputBlocked)
        {
            return _appContext.Localizer["crafting.waiting_output"].Value;
        }

        if (snapshot.ActiveJob != null)
        {
            var text = _appContext.Localizer["crafting.remaining_ticks",
                snapshot.ActiveJob.GetRemainingTicks(tick)].Value;
            if (snapshot.QueuedCount > 1)
            {
                text += " · " + _appContext.Localizer["crafting.queue_status",
                    snapshot.QueuedCount, queueSize].Value;
            }

            return text;
        }

        if (!inputsOk)
        {
            return _appContext.Localizer["crafting.missing_items"].Value;
        }

        if (!fuelOk)
        {
            return _appContext.Localizer["crafting.fuel_missing"].Value;
        }

        if (!outputOk)
        {
            return _appContext.Localizer["crafting.output_full"].Value;
        }

        return queueFull
            ? _appContext.Localizer["crafting.queue_full"].Value
            : _appContext.Localizer["crafting.ready"].Value;
    }

    private IItemStore GetStore()
    {
        return _storage != null ? _storage : world.Inventory;
    }

    private string GetStationActionLabel(StationResource station)
    {
        if (station.ActionName is { IsValid: true })
        {
            var stringResource = _appContext.DataRepository.Get<StringResource>(station.ActionName);
            if (stringResource != null)
            {
                return stringResource.Value;
            }
        }

        return _appContext.Localizer["crafting.craft"].Value;
    }

    private void Clear()
    {
        _station = null;
        _storage = null;
        _handRecipes.Clear();
    }
}

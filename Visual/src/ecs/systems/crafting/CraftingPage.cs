using GlimmerWorks.Core.Mods.Resources;
using GlimmerWorks.Visual.Ui.Crafting;
using GlimmerWorks.Visual.Ui.Tools;
using Myra.Graphics2D.UI;

namespace GlimmerWorks.Visual.Ecs.systems.Crafting;

/// <summary>
/// <para>
/// One generic recipe page. It receives a list of recipe groups and delegates item
/// sources, availability and crafting actions to an <see cref="ICraftingPageSource"/>.
/// Hand crafting and station crafting are two configurations of this page.
/// </para>
/// <para>
/// 通用配方页面。它接收一组配方组，并把物品来源、可用性和制作行为交给
/// <see cref="ICraftingPageSource"/>。手工合成和加工站合成只是该页面的两种配置。
/// </para>
/// </summary>
public sealed class CraftingPage : IToolPage
{
    private readonly Func<ToolWindowContext?, IReadOnlyList<string>> _recipeGroups;
    private readonly ICraftingPageSource _source;
    private readonly CraftingPanel _panel;

    private ToolWindowContext? _context;
    private int _revision = -1;

    public CraftingPage(GameAppContext appContext, string id, string title, int order,
        IReadOnlyList<string> recipeGroups, ICraftingPageSource source)
        : this(appContext, id, title, order, _ => recipeGroups, source)
    {
    }

    public CraftingPage(GameAppContext appContext, string id, string title, int order,
        Func<ToolWindowContext?, IReadOnlyList<string>> recipeGroups, ICraftingPageSource source)
    {
        Id = id;
        Title = title;
        Order = order;
        _recipeGroups = recipeGroups;
        _source = source;
        _panel = new CraftingPanel(appContext, appContext.Localizer["crafting.recipes"].Value);
        _panel.CraftRequested += recipe => _source.RequestCraft(recipe, _context);
        Content = _panel.Content;
    }

    public string Id { get; }

    public string Title { get; }

    public int Order { get; }

    public Widget Content { get; }

    public bool ShowInventoryFooter => _source.ShowInventoryFooter;

    public IReadOnlyList<MaterialLayer> IconMaterialLayers =>
        _source.GetIconMaterialLayers(_context);

    public string GetTitle(ToolWindowContext? context)
    {
        return _source.GetTitle(context, Title);
    }

    public bool IsAvailable(ToolWindowContext? context)
    {
        return _source.IsAvailable(context);
    }

    public void OnContextChanged(ToolWindowContext? context)
    {
        _context = context;
        _source.OnContextChanged(context);
        _revision = -1;
        Update();
    }

    public void OnShown()
    {
        _revision = -1;
        Update();
    }

    public void Update()
    {
        if (!_source.IsAvailable(_context))
        {
            _panel.Clear();
            return;
        }

        var revision = _source.GetRevision(_context);
        if (revision != _revision)
        {
            _revision = revision;
            RebuildRecipes();
        }
        else if (_source.IsAutomaticSelection(_context))
        {
            var preferred = _source.GetPreferredRecipe(_panel.SelectedRecipe, _context);
            if (preferred == null)
            {
                if (_panel.SelectedRecipe != null)
                {
                    _panel.Clear();
                }
            }
            else if (!ReferenceEquals(_panel.SelectedRecipe, preferred))
            {
                if (_panel.SelectedDisplay == null)
                {
                    RebuildRecipes();
                }
                else
                {
                    _panel.SelectRecipe(preferred);
                }
            }
        }

        var state = _source.GetState(_panel.SelectedDisplay, _context);
        _panel.UpdateStatus(state.Status, state.ActionLabel, state.CraftButtonVisible,
            state.CraftButtonEnabled, state.Progress, state.ShowProgress);
    }

    private void RebuildRecipes()
    {
        var groups = _recipeGroups(_context);
        var recipes = _source.BuildRecipes(groups, _context);
        var preferred = _source.GetPreferredRecipe(_panel.SelectedRecipe, _context);
        if (_source.IsAutomaticSelection(_context) && preferred == null)
        {
            _panel.Clear();
            return;
        }

        _panel.SetRecipes(recipes, preferred, _source.ShowRecipeList(_context));
    }
}

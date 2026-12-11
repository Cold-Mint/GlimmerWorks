using System.Collections.Concurrent;
using GlimmerWorks.Engine.Log;
using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Game.Graphics.Rendering;
using GlimmerWorks.Game.Ui.Theme;
using GlimmerWorks.Game.Ui.Tools;
using GlimmerWorks.Game.Widgets;
using JetBrains.Annotations;
using Myra.Graphics2D.UI;
using Label = GlimmerWorks.Game.Widgets.Label;
using SDL3;

namespace GlimmerWorks.Game.Ecs.systems;

/// <summary>
/// <para>BackpackSystem</para>
/// <para>向统一工具窗口注册背包和手工合成两个页面，并按 E 打开/关闭背包。</para>
/// </summary>
[UsedImplicitly]
public class BackpackSystem : GameSystem
{
    private const string HandRecipeGroup = "hand";

    private readonly ConcurrentQueue<RecipeResource> _pendingCrafts = [];

    private VerticalStackPanel? _craftingContent;
    private VerticalStackPanel? _recipeList;
    private VerticalStackPanel? _craftInputsPanel;
    private Label? _craftOutputLabel;
    private Label? _craftStatusLabel;
    private FilledButton? _craftButton;
    private RecipeResource? _selectedRecipe;
    private RecipeResource? _detailsRecipe;
    private bool _recipeListDirty = true;
    private int _craftRevision = -1;

    public override int Order => 960;

    public override void OnAttach(GlimmerWorks.Engine.World.WorldContext worldContext)
    {
        base.OnAttach(worldContext);
        var toolWindow = GameWorld.ToolWindow;
        if (toolWindow == null)
        {
            LogCat.Error("[Backpack] tool window was not initialized.");
            return;
        }

        _craftingContent = new VerticalStackPanel { Spacing = 10 };
        BuildCraftingSection(_craftingContent);

        var backpackPage = new BackpackPage(
            GameWorld,
            AppContext,
            AppContext.Localizer["backpack"].Value,
            AppContext.Localizer["backpack_hint"].Value);
        toolWindow.RegisterPage(backpackPage);
        toolWindow.RegisterFooter(backpackPage.CreateFooter(), backpackPage.UpdateFooter);
        toolWindow.RegisterPage(new HandCraftingPage(
            this, _craftingContent, AppContext.Localizer["crafting.hand"].Value));

        UpdateCraftingPage();
    }

    public override void OnTick(long deltaMs, long globalTick)
    {
        while (_pendingCrafts.TryDequeue(out var recipe))
        {
            if (recipe.IsDelayed || !GameWorld.Crafting.TryCraftInstant(recipe))
            {
                continue;
            }

            LogCat.Info($"[Crafting] hand complete recipe={recipe.ResourceId}");
        }
    }

    public override bool Input(SDL.Event sdlEvent)
    {
        if ((SDL.EventType)sdlEvent.Type != SDL.EventType.KeyDown ||
            sdlEvent.Key.Scancode != SDL.Scancode.E ||
            sdlEvent.Key.Repeat)
        {
            return false;
        }

        var toolWindow = GameWorld.ToolWindow;
        if (toolWindow == null)
        {
            return false;
        }

        toolWindow.Toggle("backpack");
        return true;
    }

    private void BuildCraftingSection(VerticalStackPanel parent)
    {
        parent.Widgets.Add(new Label(AppContext.Theme)
        {
            Text = AppContext.Localizer["crafting.hand"].Value,
            Font = AppContext.Theme.GetFont(ThemeFontKind.Normal),
            TextColor = new FontStashSharp.FSColor(255, 255, 255)
        });

        var body = new HorizontalStackPanel { Spacing = 18 };
        parent.Widgets.Add(body);

        _recipeList = new VerticalStackPanel { Spacing = 6, MinWidth = 240 };
        body.Widgets.Add(_recipeList);

        var details = new VerticalStackPanel { Spacing = 6, MinWidth = 300 };
        body.Widgets.Add(details);

        _craftOutputLabel = CreateDetailLabel();
        details.Widgets.Add(_craftOutputLabel);

        _craftInputsPanel = new VerticalStackPanel { Spacing = 2 };
        details.Widgets.Add(_craftInputsPanel);

        _craftStatusLabel = CreateDetailLabel();
        details.Widgets.Add(_craftStatusLabel);

        _craftButton = new FilledButton(AppContext.Theme, AppContext.Localizer["crafting.craft"].Value)
        {
            HorizontalAlignment = HorizontalAlignment.Left
        };
        _craftButton.Click += (_, _) => RequestCraft();
        details.Widgets.Add(_craftButton);

        RebuildRecipeList();
    }

    private void UpdateCraftingPage()
    {
        var revision = GameWorld.Inventory.Revision;
        if (revision != _craftRevision)
        {
            _craftRevision = revision;
            _recipeListDirty = true;
        }

        if (_recipeListDirty)
        {
            RebuildRecipeList();
            _recipeListDirty = false;
        }

        UpdateCraftState();
    }

    private void RebuildRecipeList()
    {
        if (_recipeList == null)
        {
            return;
        }

        _recipeList.Widgets.Clear();
        var recipes = GameWorld.Crafting.GetAvailableRecipes(HandRecipeGroup, keepRecipe: null,
            allowDelayed: false);
        if (recipes.Count == 0)
        {
            _recipeList.Widgets.Add(new Label(AppContext.Theme)
            {
                Text = AppContext.Localizer["crafting.no_recipes"].Value,
                TextColor = new FontStashSharp.FSColor(180, 180, 180),
                MinHeight = 0
            });
            _selectedRecipe = null;
            _detailsRecipe = null;
            UpdateCraftDetails();
            UpdateCraftState();
            return;
        }

        foreach (var recipe in recipes)
        {
            var button = new OutlinedButton(AppContext.Theme, GetRecipeLabel(recipe))
            {
                HorizontalAlignment = HorizontalAlignment.Stretch
            };
            var capturedRecipe = recipe;
            button.Click += (_, _) => SelectRecipe(capturedRecipe);
            _recipeList.Widgets.Add(button);
        }

        var selectedRecipe = _selectedRecipe != null && recipes.Contains(_selectedRecipe)
            ? _selectedRecipe
            : recipes[0];
        SelectRecipe(selectedRecipe);
        UpdateCraftState();
    }

    private void SelectRecipe(RecipeResource recipe)
    {
        if (ReferenceEquals(_selectedRecipe, recipe))
        {
            return;
        }

        _selectedRecipe = recipe;
        _detailsRecipe = null;
        UpdateCraftDetails();
        UpdateCraftState();
    }

    private void UpdateCraftDetails()
    {
        if (_selectedRecipe == null)
        {
            if (_craftOutputLabel != null)
            {
                _craftOutputLabel.Text = string.Empty;
            }

            if (_craftInputsPanel != null)
            {
                _craftInputsPanel.Widgets.Clear();
            }

            return;
        }

        if (ReferenceEquals(_detailsRecipe, _selectedRecipe))
        {
            return;
        }

        _detailsRecipe = _selectedRecipe;
        if (_craftOutputLabel != null)
        {
            _craftOutputLabel.Text =
                $"{AppContext.Localizer["crafting.output"].Value}: {GetRecipeLabel(_selectedRecipe)}";
        }

        if (_craftInputsPanel != null)
        {
            _craftInputsPanel.Widgets.Clear();
            foreach (var input in _selectedRecipe.Inputs)
            {
                _craftInputsPanel.Widgets.Add(new Label(AppContext.Theme)
                {
                    Text = AppContext.Localizer["crafting.input_line", input.Tag,
                        Math.Max(0, input.Count)].Value,
                    Font = AppContext.Theme.GetFont(ThemeFontKind.Small),
                    TextColor = new FontStashSharp.FSColor(225, 225, 225),
                    MinHeight = 0,
                    HorizontalAlignment = HorizontalAlignment.Left
                });
            }
        }
    }

    private void UpdateCraftState()
    {
        if (_craftButton == null)
        {
            return;
        }

        if (_selectedRecipe == null)
        {
            _craftButton.Enabled = false;
            if (_craftStatusLabel != null)
            {
                _craftStatusLabel.Text = string.Empty;
            }

            return;
        }

        var canCraft = GameWorld.Crafting.CanCraft(_selectedRecipe);
        _craftButton.Enabled = canCraft;
        if (_craftStatusLabel != null)
        {
            _craftStatusLabel.Text = canCraft
                ? AppContext.Localizer["crafting.ready"].Value
                : AppContext.Localizer["crafting.missing_items"].Value;
        }
    }

    private void RequestCraft()
    {
        if (_selectedRecipe != null && !_selectedRecipe.IsDelayed)
        {
            _pendingCrafts.Enqueue(_selectedRecipe);
        }
    }

    private string GetRecipeLabel(RecipeResource recipe)
    {
        var outputs = recipe.Outputs
            .Select(output => $"{GetItemName(output.Item)} x{Math.Max(1, output.Count)}")
            .ToArray();
        return outputs.Length > 0 ? string.Join(", ", outputs) : recipe.ResourceId;
    }

    private string GetItemName(ResourceRef itemReference)
    {
        var item = AppContext.DataRepository.Get<ItemResource>(itemReference);
        return item?.GetDisplayName(AppContext) ?? itemReference.ResourceId;
    }

    private Label CreateDetailLabel()
    {
        return new Label(AppContext.Theme)
        {
            Text = string.Empty,
            Font = AppContext.Theme.GetFont(ThemeFontKind.Small),
            TextColor = new FontStashSharp.FSColor(225, 225, 225),
            MinHeight = 0,
            HorizontalAlignment = HorizontalAlignment.Left
        };
    }

    private sealed class HandCraftingPage(BackpackSystem owner, Widget content, string title) : IToolPage
    {
        public string Id => "hand_crafting";

        public string Title { get; } = title;

        public int Order => 10;

        public Widget Content { get; } = content;

        public void Update()
        {
            owner.UpdateCraftingPage();
        }
    }
}

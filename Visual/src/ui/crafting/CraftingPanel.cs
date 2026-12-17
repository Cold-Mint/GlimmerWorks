using FontStashSharp;
using FontStashSharp.RichText;
using GlimmerWorks.Core.Mods.Resources;
using GlimmerWorks.Visual.Items;
using GlimmerWorks.Visual.Ui;
using GlimmerWorks.Visual.Ui.Theme;
using GlimmerWorks.Visual.Ui.Tooltip;
using GlimmerWorks.Visual.Widgets;
using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;
using Label = GlimmerWorks.Visual.Widgets.Label;

namespace GlimmerWorks.Visual.Ui.Crafting;

/// <summary>
/// <para>
/// Shared recipe panel used by hand crafting and station crafting. It owns the recipe
/// grid, ingredient details, progress bar and craft button, while the hosting page
/// decides which recipes and items are shown.
/// </para>
/// <para>
/// 手工合成与加工站合成共用的配方面板。它负责配方格子、材料详情、进度条和制作按钮，
/// 由宿主页面决定显示哪些配方和物品。
/// </para>
/// </summary>
public sealed class CraftingPanel
{
    private const int ProgressBarWidth = 360;
    private const int RecipeColumns = 5;
    private const int RecipeTileSpacing = 6;

    private readonly GameAppContext _appContext;
    private readonly VerticalStackPanel _recipeColumn;
    private readonly VerticalStackPanel _recipeGrid;
    private readonly List<RecipeTile> _recipeTiles = [];
    private readonly Label _recipeTitleLabel;
    private readonly VerticalStackPanel _inputsPanel;
    private readonly Label _outputLabel;
    private readonly Label _timeLabel;
    private readonly Label _statusLabel;
    private readonly Panel _progressBar;
    private readonly Panel _progressFill;
    private readonly FilledButton _craftButton;

    private IReadOnlyList<RecipeDisplayModel> _recipes = [];
    private RecipeDisplayModel? _selectedDisplay;
    private RecipeResource? _selectedRecipe;

    public CraftingPanel(GameAppContext appContext, string recipesTitle)
    {
        _appContext = appContext;

        var root = new VerticalStackPanel { Spacing = 10 };
        var body = new HorizontalStackPanel { Spacing = 18 };
        root.Widgets.Add(body);

        _recipeColumn = new VerticalStackPanel { Spacing = 8, MinWidth = 320 };
        _recipeColumn.Widgets.Add(CreateSectionLabel(recipesTitle));
        _recipeGrid = new VerticalStackPanel { Spacing = RecipeTileSpacing };
        _recipeColumn.Widgets.Add(new ScrollViewer
        {
            Content = _recipeGrid,
            MaxHeight = 300,
            ShowVerticalScrollBar = true,
            ShowHorizontalScrollBar = false,
            HorizontalAlignment = HorizontalAlignment.Stretch
        });
        body.Widgets.Add(_recipeColumn);

        var details = new VerticalStackPanel { Spacing = 8, MinWidth = 420 };
        _recipeTitleLabel = new Label(_appContext.Theme)
        {
            Text = string.Empty,
            Font = _appContext.Theme.GetFont(ThemeFontKind.Normal),
            TextColor = new FSColor(255, 255, 255),
            TextAlign = TextHorizontalAlignment.Left
        };
        details.Widgets.Add(_recipeTitleLabel);

        _inputsPanel = new VerticalStackPanel { Spacing = 3 };
        details.Widgets.Add(_inputsPanel);

        _outputLabel = CreateDetailLabel();
        details.Widgets.Add(_outputLabel);

        _timeLabel = CreateDetailLabel();
        details.Widgets.Add(_timeLabel);

        _statusLabel = CreateDetailLabel();
        details.Widgets.Add(_statusLabel);

        _progressBar = new Panel
        {
            Width = ProgressBarWidth,
            Height = 14,
            HorizontalAlignment = HorizontalAlignment.Left,
            Background = new SolidBrush(new FSColor(52, 52, 58, 255))
        };
        _progressFill = new Panel
        {
            Width = 0,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Stretch,
            Background = new SolidBrush(_appContext.Theme.Primary)
        };
        _progressBar.Widgets.Add(_progressFill);
        details.Widgets.Add(_progressBar);

        _craftButton = new FilledButton(_appContext.Theme, _appContext.Localizer["crafting.craft"].Value)
        {
            HorizontalAlignment = HorizontalAlignment.Left
        };
        _craftButton.Click += (_, _) =>
        {
            if (_selectedRecipe != null)
            {
                CraftRequested?.Invoke(_selectedRecipe);
            }
        };
        details.Widgets.Add(_craftButton);

        body.Widgets.Add(details);
        Content = root;
    }

    /// <summary>
    /// <para>The panel widget.</para>
    /// <para>面板控件。</para>
    /// </summary>
    public Widget Content { get; }

    /// <summary>
    /// <para>The currently selected recipe, or <c>null</c> when the list is empty.</para>
    /// <para>当前选中的配方；列表为空时为 <c>null</c>。</para>
    /// </summary>
    public RecipeResource? SelectedRecipe => _selectedRecipe;

    /// <summary>
    /// <para>The current display model for the selected recipe.</para>
    /// <para>当前选中配方的展示模型。</para>
    /// </summary>
    public RecipeDisplayModel? SelectedDisplay => _selectedDisplay;

    /// <summary>
    /// <para>Raised when the player clicks the craft button.</para>
    /// <para>玩家点击制作按钮时触发。</para>
    /// </summary>
    public event Action<RecipeResource>? CraftRequested;

    /// <summary>
    /// <para>Rebuild the recipe grid and keep the previous or preferred selection.</para>
    /// <para>重建配方格子，并保留之前或首选的选中项。</para>
    /// </summary>
    public void SetRecipes(IReadOnlyList<RecipeDisplayModel> recipes,
        RecipeResource? preferredSelection, bool showRecipeList)
    {
        _recipes = recipes;
        _recipeColumn.Visible = showRecipeList;
        _recipeGrid.Widgets.Clear();
        _recipeTiles.Clear();

        if (recipes.Count == 0)
        {
            _recipeGrid.Widgets.Add(new Label(_appContext.Theme)
            {
                Text = _appContext.Localizer["crafting.no_recipes"].Value,
                TextColor = new FSColor(180, 180, 180),
                MinHeight = 0
            });
            SelectRecipe(null);
            return;
        }

        HorizontalStackPanel? row = null;
        for (var index = 0; index < recipes.Count; index++)
        {
            if (index % RecipeColumns == 0)
            {
                row = new HorizontalStackPanel { Spacing = RecipeTileSpacing };
                _recipeGrid.Widgets.Add(row);
            }

            var tile = CreateRecipeTile(recipes[index]);
            row!.Widgets.Add(tile.Button);
            _recipeTiles.Add(tile);
        }

        var selected = FindDisplay(preferredSelection) ?? FindDisplay(_selectedRecipe) ?? recipes[0];
        SelectRecipe(selected.Recipe);
    }

    /// <summary>
    /// <para>Select a recipe and refresh the details section.</para>
    /// <para>选中配方并刷新详情区域。</para>
    /// </summary>
    public void SelectRecipe(RecipeResource? recipe)
    {
        _selectedRecipe = recipe;
        _selectedDisplay = FindDisplay(recipe);
        UpdateDetails();
        UpdateTileStyles();
    }

    /// <summary>
    /// <para>Refresh the status text, craft button and progress bar.</para>
    /// <para>刷新状态文本、制作按钮和进度条。</para>
    /// </summary>
    public void UpdateStatus(string status, string actionLabel, bool craftButtonVisible,
        bool craftButtonEnabled, float progress, bool showProgress)
    {
        _statusLabel.Text = status;

        if (_craftButton.Content is Myra.Graphics2D.UI.Label craftLabel &&
            !string.Equals(craftLabel.Text, actionLabel, StringComparison.Ordinal))
        {
            craftLabel.Text = actionLabel;
        }

        _craftButton.Visible = craftButtonVisible;
        _craftButton.Enabled = craftButtonEnabled;
        _progressBar.Visible = showProgress;
        _progressFill.Width = showProgress
            ? Math.Clamp((int)(ProgressBarWidth * Math.Clamp(progress, 0.0F, 1.0F)), 0, ProgressBarWidth)
            : 0;
    }

    /// <summary>
    /// <para>Clear the recipe grid and details.</para>
    /// <para>清空配方格子与详情。</para>
    /// </summary>
    public void Clear()
    {
        _recipes = [];
        _recipeGrid.Widgets.Clear();
        _recipeTiles.Clear();
        SelectRecipe(null);
        UpdateStatus(string.Empty, _appContext.Localizer["crafting.craft"].Value,
            craftButtonVisible: false, craftButtonEnabled: false,
            progress: 0.0F, showProgress: false);
    }

    private RecipeTile CreateRecipeTile(RecipeDisplayModel display)
    {
        var tileSize = _appContext.Theme.SlotSize;
        var iconSize = _appContext.Theme.SlotIconSize + 4;
        var output = display.Recipe.Outputs.FirstOrDefault();
        var outputItem = output == null
            ? null
            : ItemFactory.Create(_appContext, output.Item, Math.Max(1, output.Count));
        var tooltip = BuildRecipeTooltip(display);

        var content = new Panel
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch
        };
        var icon = ItemIconFactory.Create(_appContext, outputItem, iconSize);
        if (icon != null)
        {
            icon.Tooltip = tooltip;
            content.Widgets.Add(icon);
        }

        var countLabel = new Label(_appContext.Theme)
        {
            Text = output is { Count: > 1 } ? $"x{output.Count}" : string.Empty,
            Font = _appContext.Theme.GetFont(ThemeFontKind.Tiny),
            TextColor = new FSColor(255, 255, 255),
            MinHeight = 0,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(0, 0, 3, 1),
            Tooltip = tooltip
        };
        content.Widgets.Add(countLabel);
        content.Tooltip = tooltip;

        var button = new Button
        {
            Width = tileSize,
            Height = tileSize,
            HorizontalAlignment = HorizontalAlignment.Left,
            Padding = new Thickness(0),
            MinWidth = 0,
            MinHeight = 0,
            AcceptsKeyboardFocus = false,
            MouseCursor = MouseCursorType.Hand,
            Content = content,
            Tooltip = tooltip
        };
        button.Click += (_, _) => SelectRecipe(display.Recipe);

        var tile = new RecipeTile(display, button);
        ApplyTileStyle(tile);
        return tile;
    }

    private string BuildRecipeTooltip(RecipeDisplayModel display)
    {
        var tooltipData = new AdvancedTooltipData();
        tooltipData.AdvancedTooltipItemList.Add(new AdvancedTooltipItem
        {
            Text = $"{_appContext.Localizer["crafting.output"].Value}: {display.OutputLabel}",
            Style = TooltipTextStyle.Normal,
            LineBreak = true
        });
        if (!display.CanCraft)
        {
            tooltipData.AdvancedTooltipItemList.Add(new AdvancedTooltipItem
            {
                Text = _appContext.Localizer["crafting.missing_items"].Value,
                Style = TooltipTextStyle.Negative,
                Size = ThemeFontKind.Tiny,
                LineBreak = true
            });
        }

        return tooltipData.ToToolTip();
    }

    private void UpdateTileStyles()
    {
        foreach (var tile in _recipeTiles)
        {
            ApplyTileStyle(tile);
        }
    }

    private void ApplyTileStyle(RecipeTile tile)
    {
        var theme = _appContext.Theme;
        var selected = ReferenceEquals(tile.Display.Recipe, _selectedRecipe);
        var craftable = tile.Display.CanCraft;
        var radius = theme.Radius;

        if (craftable)
        {
            var fill = selected ? theme.Primary : new FSColor(38, 38, 44, 255);
            var over = selected ? theme.PrimaryOver() : new FSColor(48, 48, 56, 255);
            var pressed = selected ? theme.PrimaryPressed() : new FSColor(30, 30, 36, 255);
            tile.Button.Background = selected
                ? new RoundedCornersSolidBrush(fill) { Radius = radius }
                : new RoundedCornersHollowBrush(theme.Primary, fill, theme.BorderWidth) { Radius = radius };
            tile.Button.OverBackground = new RoundedCornersSolidBrush(over) { Radius = radius };
            tile.Button.PressedBackground = new RoundedCornersSolidBrush(pressed) { Radius = radius };
        }
        else
        {
            var border = selected ? new FSColor(255, 96, 96) : new FSColor(210, 72, 72);
            var fill = selected ? new FSColor(118, 42, 46, 255) : new FSColor(54, 28, 32, 255);
            var over = new FSColor(78, 36, 40, 255);
            var pressed = new FSColor(46, 24, 28, 255);
            tile.Button.Background = new RoundedCornersHollowBrush(border, fill, 2) { Radius = radius };
            tile.Button.OverBackground = new RoundedCornersSolidBrush(over) { Radius = radius };
            tile.Button.PressedBackground = new RoundedCornersSolidBrush(pressed) { Radius = radius };
        }
    }

    private RecipeDisplayModel? FindDisplay(RecipeResource? recipe)
    {
        if (recipe == null)
        {
            return null;
        }

        foreach (var display in _recipes)
        {
            if (ReferenceEquals(display.Recipe, recipe))
            {
                return display;
            }
        }

        return null;
    }

    private void UpdateDetails()
    {
        if (_selectedDisplay == null)
        {
            _recipeTitleLabel.Text = string.Empty;
            _inputsPanel.Widgets.Clear();
            _outputLabel.Text = string.Empty;
            _timeLabel.Text = string.Empty;
            return;
        }

        _recipeTitleLabel.Text = _selectedDisplay.OutputLabel;

        _inputsPanel.Widgets.Clear();
        _inputsPanel.Widgets.Add(CreateSectionLabel(_appContext.Localizer["crafting.inputs"].Value));
        foreach (var input in _selectedDisplay.Inputs)
        {
            _inputsPanel.Widgets.Add(new Label(_appContext.Theme)
            {
                Text = input.GetProgressText(_appContext),
                TextColor = input.IsSatisfied
                    ? new FSColor(225, 225, 225)
                    : new FSColor(238, 120, 120),
                TextAlign = TextHorizontalAlignment.Left
            });
        }

        _outputLabel.Text = $"{_appContext.Localizer["crafting.output"].Value}: " +
                            _selectedDisplay.OutputLabel;
        _timeLabel.Text = _selectedDisplay.IsDelayed
            ? _appContext.Localizer["crafting.time_ticks", _selectedDisplay.CraftTimeTicks].Value
            : _appContext.Localizer["crafting.instant"].Value;
    }

    private Label CreateSectionLabel(string text)
    {
        return new Label(_appContext.Theme)
        {
            Text = text,
            Font = _appContext.Theme.GetFont(ThemeFontKind.Small),
            TextColor = new FSColor(190, 190, 190),
            TextAlign = TextHorizontalAlignment.Left
        };
    }

    private Label CreateDetailLabel()
    {
        return new Label(_appContext.Theme)
        {
            Text = string.Empty,
            Font = _appContext.Theme.GetFont(ThemeFontKind.Small),
            TextColor = new FSColor(225, 225, 225),
            TextAlign = TextHorizontalAlignment.Left
        };
    }

    private sealed class RecipeTile(RecipeDisplayModel display, Button button)
    {
        public RecipeDisplayModel Display { get; } = display;

        public Button Button { get; } = button;
    }
}

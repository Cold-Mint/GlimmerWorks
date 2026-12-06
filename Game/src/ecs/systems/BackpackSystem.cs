using System.Collections.Concurrent;
using System.Numerics;
using FontStashSharp;
using GlimmerWorks.Engine.Log;
using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Game.Graphics.Rendering;
using GlimmerWorks.Game.Items;
using GlimmerWorks.Game.Ui;
using GlimmerWorks.Game.Ui.Theme;
using GlimmerWorks.Game.Widgets;
using JetBrains.Annotations;
using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;
using Label = GlimmerWorks.Game.Widgets.Label;

namespace GlimmerWorks.Game.Ecs.systems;

/// <summary>
/// <para>BackpackSystem</para>
/// <para>显示背包并按 E 开关。槽位支持拖拽交换，底部提供手工合成区。</para>
/// </summary>
[UsedImplicitly]
public class BackpackSystem : GameSystem
{
    private const int Columns = 9;
    private const int Rows = 3;
    private const string HandRecipeGroup = "hand";

    private readonly List<Panel> _slotPanels = [];
    private readonly List<Panel> _iconHosts = [];
    private readonly List<Label> _slotCounts = [];
    private readonly ConcurrentQueue<RecipeResource> _pendingCrafts = new();
    private readonly List<RecipeResource> _handRecipes = [];

    private VerticalStackPanel? _recipeList;
    private VerticalStackPanel? _craftInputsPanel;
    private Label? _craftOutputLabel;
    private Label? _craftStatusLabel;
    private FilledButton? _craftButton;
    private RecipeResource? _selectedRecipe;
    private RecipeResource? _detailsRecipe;

    private Panel? _overlay;
    private bool _open;
    private int _revision = -1;

    public override int Order => 960;

    public Widget? Overlay => _overlay;

    public bool IsOpen => _open;

    public override void OnAttach(GlimmerWorks.Engine.World.WorldContext worldContext)
    {
        base.OnAttach(worldContext);
        if (_overlay != null)
        {
            return;
        }

        _overlay = new Panel
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Visible = false
        };

        var card = new VerticalStackPanel
        {
            Spacing = 10,
            Padding = new Thickness(18),
            Background = new SolidBrush(new FSColor(24, 24, 24, 235))
        };
        _overlay.Widgets.Add(card);

        card.Widgets.Add(new Label(AppContext.Theme)
        {
            Text = AppContext.Localizer["backpack"].Value,
            Font = AppContext.Theme.GetFont(ThemeFontKind.Large),
            TextColor = new FSColor(255, 255, 255),
            HorizontalAlignment = HorizontalAlignment.Center
        });
        card.Widgets.Add(new Label(AppContext.Theme)
        {
            Text = AppContext.Localizer["backpack_hint"].Value,
            Font = AppContext.Theme.GetFont(ThemeFontKind.Small),
            TextColor = new FSColor(190, 190, 190),
            HorizontalAlignment = HorizontalAlignment.Center
        });

        for (var row = 0; row < Rows; row++)
        {
            var rowPanel = new HorizontalStackPanel { Spacing = InventorySlotStyle.SlotSpacing };
            for (var column = 0; column < Columns; column++)
            {
                var index = row * Columns + column;
                var iconHost = new Panel
                {
                    Width = InventorySlotStyle.IconSize,
                    Height = InventorySlotStyle.IconSize,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
                var count = new Label(AppContext.Theme)
                {
                    Text = string.Empty,
                    Font = AppContext.Theme.GetFont(ThemeFontKind.Tiny),
                    TextColor = new FSColor(255, 255, 255),
                    MinHeight = 0,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    VerticalAlignment = VerticalAlignment.Bottom,
                    Margin = new Thickness(0, 0, 4, 1)
                };
                var slotPanel = new Panel
                {
                    Width = InventorySlotStyle.SlotSize,
                    Height = InventorySlotStyle.SlotSize,
                    Background = new SolidBrush(InventorySlotStyle.SlotBackground),
                    MouseCursor = MouseCursorType.Hand
                };
                slotPanel.Widgets.Add(iconHost);
                slotPanel.Widgets.Add(count);

                var slotRef = new InventorySlotRef(InventoryArea.Backpack, index);
                GameWorld.DragController.RegisterSlot(slotRef, slotPanel);
                slotPanel.TouchDown += (_, _) => GameWorld.DragController.BeginDrag(slotRef);
                slotPanel.TouchUp += (_, _) => GameWorld.DragController.EndDrag();

                rowPanel.Widgets.Add(slotPanel);
                _slotPanels.Add(slotPanel);
                _iconHosts.Add(iconHost);
                _slotCounts.Add(count);
            }

            card.Widgets.Add(rowPanel);
        }

        BuildCraftingSection(card);
        UpdateSlots();
        UpdateCraftState();
        GameWorld.DragController.SetAreaVisible(InventoryArea.Backpack, false);
    }

    public override void OnTick(long deltaMs, long globalTick)
    {
        while (_pendingCrafts.TryDequeue(out var recipe))
        {
            if (recipe.IsDelayed ||
                !GameWorld.Inventory.TryConsumeRecipeInputs(AppContext, recipe))
            {
                continue;
            }

            GiveOutputs(recipe);
            LogCat.Info($"[Crafting] hand complete recipe={recipe.ResourceId}");
        }
    }

    public override void OnDraw(Renderer2D renderer)
    {
        if (_overlay == null)
        {
            return;
        }

        var inventory = GameWorld.Inventory;
        if (_revision != inventory.Revision)
        {
            UpdateSlots();
            UpdateCraftState();
        }
    }

    public override bool Input(SDL3.SDL.Event sdlEvent)
    {
        if ((SDL3.SDL.EventType)sdlEvent.Type != SDL3.SDL.EventType.KeyDown ||
            sdlEvent.Key.Scancode != SDL3.SDL.Scancode.E ||
            sdlEvent.Key.Repeat)
        {
            return false;
        }

        SetOpen(!_open);
        return true;
    }

    public void Close()
    {
        SetOpen(false);
    }

    private void SetOpen(bool open)
    {
        _open = open;
        if (_overlay != null)
        {
            _overlay.Visible = open;
        }

        GameWorld.DragController.SetAreaVisible(InventoryArea.Backpack, open);
        if (!open)
        {
            GameWorld.DragController.Cancel();
        }
    }

    private void BuildCraftingSection(VerticalStackPanel card)
    {
        _handRecipes.AddRange(RecipeService.GetRecipesForGroup(AppContext, HandRecipeGroup)
            .Where(recipe => !recipe.IsDelayed));

        card.Widgets.Add(new Label(AppContext.Theme)
        {
            Text = AppContext.Localizer["crafting.hand"].Value,
            Font = AppContext.Theme.GetFont(ThemeFontKind.Normal),
            TextColor = new FSColor(255, 255, 255),
            MinHeight = 0,
            Margin = new Thickness(0, 8, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Left
        });

        var body = new HorizontalStackPanel { Spacing = 18 };
        card.Widgets.Add(body);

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

        if (_handRecipes.Count == 0)
        {
            _recipeList.Widgets.Add(new Label(AppContext.Theme)
            {
                Text = AppContext.Localizer["crafting.no_recipes"].Value,
                TextColor = new FSColor(180, 180, 180),
                MinHeight = 0
            });
            _selectedRecipe = null;
            UpdateCraftDetails();
            return;
        }

        foreach (var recipe in _handRecipes)
        {
            var button = new OutlinedButton(AppContext.Theme, GetRecipeLabel(recipe))
            {
                HorizontalAlignment = HorizontalAlignment.Stretch
            };
            var capturedRecipe = recipe;
            button.Click += (_, _) => SelectRecipe(capturedRecipe);
            _recipeList.Widgets.Add(button);
        }

        SelectRecipe(_handRecipes[0]);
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
                    TextColor = new FSColor(225, 225, 225),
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

        var items = CollectInventoryItems();
        var canCraft = RecipeService.Matches(AppContext, _selectedRecipe, items);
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

    private void GiveOutputs(RecipeResource recipe)
    {
        var outputs = RecipeService.CreateOutputs(recipe);
        var snapshot = GameWorld.RenderSnapshot.Current;
        var position = snapshot.HasPlayer ? snapshot.PlayerCurrent : Vector2.Zero;
        foreach (var output in outputs)
        {
            if (!GameWorld.Inventory.TryAddItem(output))
            {
                ItemDropFactory.Spawn(GameWorld, position, output);
            }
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

    private List<ItemStack> CollectInventoryItems()
    {
        var result = new List<ItemStack>();
        AddStacks(result, GameWorld.Inventory.GetHotbarSnapshot());
        AddStacks(result, GameWorld.Inventory.GetBackpackSnapshot());
        return result;
    }

    private static void AddStacks(List<ItemStack> target, ItemStack?[] stacks)
    {
        foreach (var stack in stacks)
        {
            if (stack != null)
            {
                target.Add(stack);
            }
        }
    }

    private Label CreateDetailLabel()
    {
        return new Label(AppContext.Theme)
        {
            Text = string.Empty,
            Font = AppContext.Theme.GetFont(ThemeFontKind.Small),
            TextColor = new FSColor(225, 225, 225),
            MinHeight = 0,
            HorizontalAlignment = HorizontalAlignment.Left
        };
    }

    private void UpdateSlots()
    {
        var inventory = GameWorld.Inventory;
        var snapshot = inventory.GetBackpackSnapshot();
        for (var index = 0; index < _slotPanels.Count; index++)
        {
            var stack = index < snapshot.Length ? snapshot[index] : null;
            var item = stack?.Resolve(AppContext);
            var name = item?.GetDisplayName(AppContext) ?? string.Empty;

            _iconHosts[index].Widgets.Clear();
            var icon = ItemIconFactory.Create(AppContext, stack, InventorySlotStyle.IconSize);
            var tooltip = stack != null && !string.IsNullOrEmpty(name)
                ? stack.Count > 1 ? $"{name} x{stack.Count}" : name
                : null;
            _iconHosts[index].Tooltip = tooltip;
            if (icon != null)
            {
                icon.Tooltip = tooltip;
                _iconHosts[index].Widgets.Add(icon);
            }

            _slotCounts[index].Text = stack is { Count: > 1 } ? $"x{stack.Count}" : string.Empty;
            _slotCounts[index].Tooltip = tooltip;
            _slotPanels[index].Tooltip = tooltip;
        }

        _revision = inventory.Revision;
    }
}

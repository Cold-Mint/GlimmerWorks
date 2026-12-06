using System.Collections.Concurrent;
using FontStashSharp;
using FontStashSharp.RichText;
using GlimmerWorks.Engine;
using GlimmerWorks.Engine.Log;
using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Engine.World;
using GlimmerWorks.Game.Ecs.Components;
using GlimmerWorks.Game.Graphics.Rendering;
using GlimmerWorks.Game.Graphics.Uniform;
using GlimmerWorks.Game.Items;
using GlimmerWorks.Game.Ui.Theme;
using GlimmerWorks.Game.Widgets;
using GlimmerWorks.Game.World;
using JetBrains.Annotations;
using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;
using SDL3;
using Label = GlimmerWorks.Game.Widgets.Label;

namespace GlimmerWorks.Game.Ecs.systems;

/// <summary>
/// <para>CraftingStationSystem</para>
/// <para>右键加工站时打开配方页面，并处理瞬发与延迟配方。</para>
/// </summary>
[UsedImplicitly]
public class CraftingStationSystem : GameSystem
{
    private const int ProgressBarWidth = 360;

    private static readonly TileLayerType[] StationLayerOrder =
    [
        TileLayerType.Ground,
        TileLayerType.BackgroundDecoration,
        TileLayerType.BackGroud
    ];

    private readonly ConcurrentQueue<CraftRequest> _craftRequests = new();
    private readonly object _stateSync = new();
    private readonly Dictionary<TileVector, CraftingJob> _activeJobs = [];

    private Panel? _overlay;
    private VerticalStackPanel? _recipeList;
    private Label? _stationTitleLabel;
    private Label? _recipeTitleLabel;
    private Label? _outputLabel;
    private Label? _timeLabel;
    private Label? _statusLabel;
    private VerticalStackPanel? _inputsPanel;
    private FilledButton? _craftButton;
    private Panel? _progressBar;
    private Panel? _progressFill;

    private string _openGroup = string.Empty;
    private TileVector _openTile;
    private RecipeResource? _selectedRecipe;
    private RecipeResource? _detailsRecipe;
    private long _currentTick;
    private bool _open;
    private bool _recipeListDirty = true;

    public override int Order => 190;

    public override IReadOnlyList<Type> DependentComponents { get; } = [];

    public bool IsOpen => _open;

    public Widget? Overlay => _overlay;

    public override void OnAttach(WorldContext worldContext)
    {
        base.OnAttach(worldContext);
        if (_overlay != null)
        {
            return;
        }

        _overlay = new Panel
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch,
            Visible = false,
            Background = new SolidBrush(new FSColor(0, 0, 0, 140))
        };

        var card = new Panel
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Padding = new Thickness(24, 20),
            MinWidth = 820,
            MaxHeight = 720,
            Background = new RoundedCornersSolidBrush(new FSColor(30, 30, 34, 245)) { Radius = 16 }
        };
        _overlay.Widgets.Add(card);

        var content = new VerticalStackPanel { Spacing = 12 };
        card.Widgets.Add(content);

        _stationTitleLabel = new Label(AppContext.Theme)
        {
            Text = string.Empty,
            Font = AppContext.Theme.GetFont(ThemeFontKind.Large),
            TextColor = new FSColor(255, 255, 255),
            HorizontalAlignment = HorizontalAlignment.Center
        };
        content.Widgets.Add(_stationTitleLabel);

        var body = new HorizontalStackPanel { Spacing = 18 };
        content.Widgets.Add(body);

        var left = new VerticalStackPanel { Spacing = 8, MinWidth = 300 };
        left.Widgets.Add(CreateSectionLabel(AppContext.Localizer["crafting.recipes"].Value));
        _recipeList = new VerticalStackPanel { Spacing = 6 };
        left.Widgets.Add(new ScrollViewer
        {
            Content = _recipeList,
            MaxHeight = 460,
            ShowVerticalScrollBar = true,
            ShowHorizontalScrollBar = false,
            HorizontalAlignment = HorizontalAlignment.Stretch
        });
        body.Widgets.Add(left);

        var right = new VerticalStackPanel { Spacing = 8, MinWidth = 420 };
        _recipeTitleLabel = new Label(AppContext.Theme)
        {
            Text = string.Empty,
            Font = AppContext.Theme.GetFont(ThemeFontKind.Normal),
            TextColor = new FSColor(255, 255, 255),
            TextAlign = TextHorizontalAlignment.Left
        };
        right.Widgets.Add(_recipeTitleLabel);

        right.Widgets.Add(CreateSectionLabel(AppContext.Localizer["crafting.inputs"].Value));
        _inputsPanel = new VerticalStackPanel { Spacing = 3 };
        right.Widgets.Add(_inputsPanel);

        _outputLabel = CreateDetailLabel();
        right.Widgets.Add(_outputLabel);

        _timeLabel = CreateDetailLabel();
        right.Widgets.Add(_timeLabel);

        _statusLabel = CreateDetailLabel();
        right.Widgets.Add(_statusLabel);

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
            Background = new SolidBrush(AppContext.Theme.Primary)
        };
        _progressBar.Widgets.Add(_progressFill);
        right.Widgets.Add(_progressBar);

        _craftButton = new FilledButton(AppContext.Theme, AppContext.Localizer["crafting.craft"].Value)
        {
            HorizontalAlignment = HorizontalAlignment.Left
        };
        _craftButton.Click += (_, _) => RequestCraft();
        right.Widgets.Add(_craftButton);

        body.Widgets.Add(right);

        var closeButton = new OutlinedButton(AppContext.Theme, AppContext.Localizer["crafting.close"].Value)
        {
            HorizontalAlignment = HorizontalAlignment.Right
        };
        closeButton.Click += (_, _) => Close();
        content.Widgets.Add(closeButton);
    }

    public override bool Input(SDL.Event sdlEvent)
    {
        if (_open &&
            (SDL.EventType)sdlEvent.Type == SDL.EventType.KeyDown &&
            sdlEvent.Key.Scancode == SDL.Scancode.E &&
            !sdlEvent.Key.Repeat)
        {
            return true;
        }

        if ((SDL.EventType)sdlEvent.Type != SDL.EventType.MouseButtonDown ||
            sdlEvent.Button.Button != 3)
        {
            return false;
        }

        var snapshot = GameWorld.RenderSnapshot.Current;
        if (!snapshot.HasCamera)
        {
            return false;
        }

        var target = GetTargetTile(sdlEvent.Button.X, sdlEvent.Button.Y,
            snapshot.CameraCurrent, snapshot.CameraZoom);
        if (!TryGetStation(target, out var station))
        {
            return false;
        }

        OpenStation(target, station);
        return true;
    }

    public override void OnTick(long deltaMs, long globalTick)
    {
        Volatile.Write(ref _currentTick, globalTick);

        while (_craftRequests.TryDequeue(out var request))
        {
            var recipe = request.Recipe;
            if (recipe.CraftTimeTicks <= 0)
            {
                if (GameWorld.Inventory.TryConsumeRecipeInputs(AppContext, recipe))
                {
                    GiveOutputs(recipe);
                }

                continue;
            }

            lock (_stateSync)
            {
                if (_activeJobs.ContainsKey(request.Tile))
                {
                    continue;
                }
            }

            if (!GameWorld.Inventory.TryConsumeRecipeInputs(AppContext, recipe))
            {
                continue;
            }

            lock (_stateSync)
            {
                _activeJobs[request.Tile] = new CraftingJob(recipe, globalTick);
            }

            LogCat.Info($"[Crafting] start recipe={recipe.ResourceId} ticks={recipe.CraftTimeTicks}");
        }

        List<CraftingJob>? completed = null;
        List<TileVector>? completedTiles = null;
        lock (_stateSync)
        {
            foreach (var (tile, job) in _activeJobs)
            {
                if (!job.IsComplete(globalTick))
                {
                    continue;
                }

                completed ??= [];
                completed.Add(job);
                completedTiles ??= [];
                completedTiles.Add(tile);
            }

            if (completedTiles != null)
            {
                foreach (var tile in completedTiles)
                {
                    _activeJobs.Remove(tile);
                }
            }
        }

        if (completed == null)
        {
            return;
        }

        foreach (var job in completed)
        {
            GiveOutputs(job.Recipe);
            LogCat.Info($"[Crafting] complete recipe={job.Recipe.ResourceId}");
        }
    }

    public override void OnDraw(Renderer2D renderer)
    {
        if (_overlay == null || !_open)
        {
            return;
        }

        if (_recipeListDirty)
        {
            RebuildRecipeList();
            _recipeListDirty = false;
        }

        UpdateDetails();
        UpdateCraftState();
    }

    public void Close()
    {
        _open = false;
        if (_overlay != null)
        {
            _overlay.Visible = false;
        }

        if (AppContext.Ui != null)
        {
            AppContext.Ui.LetSceneHandleWheel = true;
        }
    }

    private void OpenStation(TileVector tile, StationResource station)
    {
        _open = true;
        _openTile = tile;
        _openGroup = station.RecipeGroup;
        _recipeListDirty = true;
        _selectedRecipe = null;
        _detailsRecipe = null;
        if (_stationTitleLabel != null)
        {
            _stationTitleLabel.Text = station.GetDisplayName(AppContext);
        }

        if (_overlay != null)
        {
            _overlay.Visible = true;
        }

        if (AppContext.Ui != null)
        {
            AppContext.Ui.LetSceneHandleWheel = false;
        }
    }

    private void RebuildRecipeList()
    {
        if (_recipeList == null)
        {
            return;
        }

        _recipeList.Widgets.Clear();
        var recipes = RecipeService.GetRecipesForGroup(AppContext, _openGroup);
        if (recipes.Count == 0)
        {
            _recipeList.Widgets.Add(new Label(AppContext.Theme)
            {
                Text = AppContext.Localizer["crafting.no_recipes"].Value,
                TextColor = new FSColor(180, 180, 180),
                TextAlign = TextHorizontalAlignment.Left
            });
            _selectedRecipe = null;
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

        SelectRecipe(recipes[0]);
    }

    private void SelectRecipe(RecipeResource recipe)
    {
        if (ReferenceEquals(_selectedRecipe, recipe))
        {
            return;
        }

        _selectedRecipe = recipe;
        _detailsRecipe = null;
    }

    private void UpdateDetails()
    {
        if (_selectedRecipe == null)
        {
            if (_recipeTitleLabel != null)
            {
                _recipeTitleLabel.Text = string.Empty;
            }

            if (_inputsPanel != null)
            {
                _inputsPanel.Widgets.Clear();
            }

            if (_outputLabel != null)
            {
                _outputLabel.Text = string.Empty;
            }

            if (_timeLabel != null)
            {
                _timeLabel.Text = string.Empty;
            }

            return;
        }

        if (ReferenceEquals(_detailsRecipe, _selectedRecipe))
        {
            return;
        }

        _detailsRecipe = _selectedRecipe;
        if (_recipeTitleLabel != null)
        {
            _recipeTitleLabel.Text = GetRecipeLabel(_selectedRecipe);
        }

        if (_inputsPanel != null)
        {
            _inputsPanel.Widgets.Clear();
            foreach (var input in _selectedRecipe.Inputs)
            {
                _inputsPanel.Widgets.Add(new Label(AppContext.Theme)
                {
                    Text = AppContext.Localizer["crafting.input_line", input.Tag,
                        Math.Max(0, input.Count)].Value,
                    TextColor = new FSColor(225, 225, 225),
                    TextAlign = TextHorizontalAlignment.Left
                });
            }
        }

        if (_outputLabel != null)
        {
            _outputLabel.Text = $"{AppContext.Localizer["crafting.output"].Value}: " +
                                GetRecipeLabel(_selectedRecipe);
        }

        if (_timeLabel != null)
        {
            _timeLabel.Text = _selectedRecipe.IsDelayed
                ? AppContext.Localizer["crafting.time_ticks", _selectedRecipe.CraftTimeTicks].Value
                : AppContext.Localizer["crafting.instant"].Value;
        }
    }

    private void UpdateCraftState()
    {
        if (_craftButton == null || _selectedRecipe == null)
        {
            if (_craftButton != null)
            {
                _craftButton.Enabled = false;
            }

            return;
        }

        CraftingJob? job;
        lock (_stateSync)
        {
            job = _activeJobs.GetValueOrDefault(_openTile);
        }

        var items = CollectInventoryItems();
        var canCraft = job == null &&
                       RecipeService.Matches(AppContext, _selectedRecipe, items);
        _craftButton.Enabled = canCraft;

        var tick = Volatile.Read(ref _currentTick);
        var progress = job?.GetProgress(tick) ?? 0.0F;
        if (_progressBar != null)
        {
            _progressBar.Visible = job != null;
        }

        if (_progressFill != null)
        {
            _progressFill.Width = job == null
                ? 0
                : Math.Clamp((int)(ProgressBarWidth * progress), 0, ProgressBarWidth);
        }

        if (_statusLabel == null)
        {
            return;
        }

        if (job != null)
        {
            _statusLabel.Text = AppContext.Localizer["crafting.remaining_ticks",
                job.GetRemainingTicks(tick)].Value;
            return;
        }

        _statusLabel.Text = canCraft
            ? AppContext.Localizer["crafting.ready"].Value
            : AppContext.Localizer["crafting.missing_items"].Value;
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

    private void RequestCraft()
    {
        if (_selectedRecipe == null)
        {
            return;
        }

        _craftRequests.Enqueue(new CraftRequest(_openTile, _selectedRecipe));
    }

    private void GiveOutputs(RecipeResource recipe)
    {
        var outputs = RecipeService.CreateOutputs(recipe);
        if (outputs.Count == 0)
        {
            return;
        }

        var inventory = GameWorld.Inventory;
        var snapshot = GameWorld.RenderSnapshot.Current;
        var position = snapshot.HasPlayer ? snapshot.PlayerCurrent : System.Numerics.Vector2.Zero;
        foreach (var output in outputs)
        {
            if (!inventory.TryAddItem(output))
            {
                ItemDropFactory.Spawn(GameWorld, position, output);
            }
        }
    }

    private bool TryGetStation(TileVector tile, out StationResource station)
    {
        foreach (var layer in StationLayerOrder)
        {
            var status = World.GetTileStatus(tile, layer);
            var stationRef = status?.TileResource?.Station;
            if (stationRef is not { IsValid: true })
            {
                continue;
            }

            var resource = AppContext.DataRepository.Get<StationResource>(stationRef);
            if (resource != null)
            {
                station = resource;
                return true;
            }
        }

        station = null!;
        return false;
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

    private Label CreateSectionLabel(string text)
    {
        return new Label(AppContext.Theme)
        {
            Text = text,
            Font = AppContext.Theme.GetFont(ThemeFontKind.Small),
            TextColor = new FSColor(190, 190, 190),
            TextAlign = TextHorizontalAlignment.Left
        };
    }

    private Label CreateDetailLabel()
    {
        return new Label(AppContext.Theme)
        {
            Text = string.Empty,
            Font = AppContext.Theme.GetFont(ThemeFontKind.Small),
            TextColor = new FSColor(225, 225, 225),
            TextAlign = TextHorizontalAlignment.Left
        };
    }

    private static TileVector GetTargetTile(float mouseX, float mouseY,
        System.Numerics.Vector2 cameraPosition, float cameraZoom)
    {
        var viewSize = RuntimeUniformState.ViewSize;
        var viewWidth = viewSize.X > 0.0F ? viewSize.X : 1920.0F;
        var viewHeight = viewSize.Y > 0.0F ? viewSize.Y : 1080.0F;
        var zoom = cameraZoom > 0.0001F ? cameraZoom : 1.0F;
        var worldX = cameraPosition.X + (mouseX - viewWidth * 0.5F) / zoom;
        var worldY = cameraPosition.Y - (mouseY - viewHeight * 0.5F) / zoom;
        return new TileVector(
            FloorToInt(worldX / EngineConstant.TilePixelSize),
            FloorToInt(worldY / EngineConstant.TilePixelSize));
    }

    private static int FloorToInt(float value)
    {
        return (int)MathF.Floor(value);
    }

    private readonly record struct CraftRequest(TileVector Tile, RecipeResource Recipe);
}

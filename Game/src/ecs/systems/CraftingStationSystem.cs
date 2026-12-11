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
using GlimmerWorks.Game.Ui;
using GlimmerWorks.Game.Ui.Theme;
using GlimmerWorks.Game.Ui.Tools;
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

    private static readonly TileLayerTypes[] StationLayerOrder =
    [
        TileLayerTypes.Ground,
        TileLayerTypes.BackgroundDecoration,
        TileLayerTypes.BackGroud
    ];

    private readonly ConcurrentQueue<CraftRequest> _craftRequests = new();
    private readonly object _stateSync = new();
    private readonly Dictionary<TileVector, StationJobQueue> _stationJobs = [];

    private VerticalStackPanel? _recipePageContent;
    private VerticalStackPanel? _recipePanel;
    private VerticalStackPanel? _recipeList;
    private HorizontalStackPanel? _bodyPanel;
    private HorizontalStackPanel? _zonesSection;
    private Label? _recipeTitleLabel;
    private Label? _outputLabel;
    private Label? _timeLabel;
    private Label? _statusLabel;
    private VerticalStackPanel? _inputsPanel;
    private FilledButton? _craftButton;
    private Panel? _progressBar;
    private Panel? _progressFill;

    private readonly List<ZoneView> _zoneViews = [];

    private StationStorage? _openStorage;
    private StationResource? _openStation;
    private int _containerRevision = -1;
    private int _zoneLayoutRevision = -1;

    private string _openGroup = string.Empty;
    private TileVector _openTile;
    private RecipeResource? _selectedRecipe;
    private RecipeResource? _detailsRecipe;
    private long _currentTick;
    private int _inventoryRevision = -1;
    private bool _open;
    private bool _recipeListDirty = true;

    public override int Order => 190;

    public override IReadOnlyList<Type> DependentComponents { get; } = [];

    public bool IsOpen => _open;

    public Widget? Overlay => null;

    public override void OnAttach(WorldContext worldContext)
    {
        base.OnAttach(worldContext);
        if (_recipePageContent != null)
        {
            return;
        }

        _recipePageContent = new VerticalStackPanel { Spacing = 10 };
        _bodyPanel = new HorizontalStackPanel { Spacing = 18 };
        _recipePageContent.Widgets.Add(_bodyPanel);

        var left = new VerticalStackPanel { Spacing = 8, MinWidth = 300 };
        _recipePanel = left;
        left.Widgets.Add(CreateSectionLabel(AppContext.Localizer["crafting.recipes"].Value));
        _recipeList = new VerticalStackPanel { Spacing = 6 };
        left.Widgets.Add(new ScrollViewer
        {
            Content = _recipeList,
            MaxHeight = 230,
            ShowVerticalScrollBar = true,
            ShowHorizontalScrollBar = false,
            HorizontalAlignment = HorizontalAlignment.Stretch
        });
        _bodyPanel.Widgets.Add(left);

        var right = new VerticalStackPanel { Spacing = 8, MinWidth = 420 };
        _recipeTitleLabel = new Label(AppContext.Theme)
        {
            Text = string.Empty,
            Font = AppContext.Theme.GetFont(ThemeFontKind.Normal),
            TextColor = new FSColor(255, 255, 255),
            TextAlign = TextHorizontalAlignment.Left
        };
        right.Widgets.Add(_recipeTitleLabel);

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

        _bodyPanel.Widgets.Add(right);

        _zonesSection = new HorizontalStackPanel
        {
            Spacing = 24,
            Visible = true,
            VerticalAlignment = VerticalAlignment.Top
        };

        var toolWindow = GameWorld.ToolWindow;
        if (toolWindow == null)
        {
            LogCat.Error("[CraftingStation] tool window was not initialized.");
            return;
        }

        var recipesTitle = AppContext.Localizer["crafting.recipes"].Value;
        var storageTitle = AppContext.Localizer["crafting.storage"].Value;

        toolWindow.RegisterPage(new StationPage(
            this,
            "station.recipes",
            recipesTitle,
            20,
            _recipePageContent,
            context => context?.Station is { IsCreatureEditor: false } station &&
                       !string.IsNullOrWhiteSpace(station.RecipeGroup),
            context => context?.Station is { } station
                ? $"{station.GetDisplayName(AppContext)} · {recipesTitle}"
                : recipesTitle));

        toolWindow.RegisterPage(new StationPage(
            this,
            "station.storage",
            storageTitle,
            30,
            _zonesSection,
            context => context?.Station is { IsCreatureEditor: false } station &&
                       station.GetEffectiveZones().Count > 0,
            context => context?.Station is { } station
                ? $"{station.GetDisplayName(AppContext)} · {storageTitle}"
                : storageTitle));
    }

    public override bool Input(SDL.Event sdlEvent)
    {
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
            ProcessCraftRequest(request, globalTick);
        }

        ProcessStationQueues(globalTick);
    }

    private void ProcessCraftRequest(CraftRequest request, long globalTick)
    {
        var recipe = request.Recipe;
        var storage = request.Storage;
        var station = request.Station;

        if (!recipe.IsDelayed)
        {
            if (storage != null)
            {
                storage.TryCraftInstant(recipe, station);
            }
            else
            {
                GameWorld.Crafting.TryCraftInstant(recipe);
            }

            return;
        }

        lock (_stateSync)
        {
            if (!_stationJobs.TryGetValue(request.Tile, out var queue) ||
                !ReferenceEquals(queue.Station, station) ||
                !ReferenceEquals(queue.Storage, storage))
            {
                queue = new StationJobQueue(station, storage);
                _stationJobs[request.Tile] = queue;
            }

            if (queue.TotalCount >= station.EffectiveQueueSize)
            {
                return;
            }
        }

        if (storage != null)
        {
            if (!storage.CanFitRecipeOutputs(recipe) ||
                !storage.TryConsumeOperationInputs(recipe, station))
            {
                RemoveEmptyQueue(request.Tile);
                return;
            }
        }
        else if (!GameWorld.Inventory.TryConsumeRecipeInputs(AppContext, recipe))
        {
            RemoveEmptyQueue(request.Tile);
            return;
        }

        lock (_stateSync)
        {
            if (_stationJobs.TryGetValue(request.Tile, out var queue))
            {
                queue.Pending.Enqueue(recipe);
            }
        }

        LogCat.Info($"[Crafting] queue recipe={recipe.ResourceId} station={station.ResourceId}");
    }

    private void ProcessStationQueues(long globalTick)
    {
        List<TileVector>? removable = null;
        lock (_stateSync)
        {
            foreach (var (tile, queue) in _stationJobs)
            {
                // Deliver a finished job first. A full output area blocks the queue
                // until the player makes room, so no later job may start.
                // 先交付已完成的任务。输出区已满时队列会保持阻塞，后续任务不会开始。
                while (true)
                {
                    if (queue.Active != null && queue.Active.IsComplete(globalTick))
                    {
                        if (!TryDeliverActiveJob(queue))
                        {
                            queue.OutputBlocked = true;
                            break;
                        }

                        queue.Active = null;
                    }

                    if (queue.Active != null)
                    {
                        break;
                    }

                    if (queue.Pending.Count > 0)
                    {
                        var nextRecipe = queue.Pending.Peek();
                        if (queue.Storage != null && !queue.Storage.CanFitRecipeOutputs(nextRecipe))
                        {
                            queue.OutputBlocked = true;
                            break;
                        }

                        queue.Pending.Dequeue();
                        queue.Active = new CraftingJob(nextRecipe, globalTick,
                            queue.Storage ?? (IItemStore)GameWorld.Inventory);
                        queue.OutputBlocked = false;
                        LogCat.Info($"[Crafting] start recipe={nextRecipe.ResourceId}");
                        continue;
                    }

                    if (!queue.Station.AutoStartsAutomatically)
                    {
                        break;
                    }

                    var autoResult = TryStartAutomaticJob(queue, globalTick);
                    if (autoResult == AutoStartResult.Delayed)
                    {
                        continue;
                    }

                    if (autoResult == AutoStartResult.Blocked)
                    {
                        queue.OutputBlocked = true;
                    }

                    break;
                }

                if (queue.Active == null && queue.Pending.Count == 0 &&
                    !queue.Station.AutoStartsAutomatically)
                {
                    removable ??= [];
                    removable.Add(tile);
                }
            }

            if (removable != null)
            {
                foreach (var tile in removable)
                {
                    _stationJobs.Remove(tile);
                }
            }
        }
    }

    private AutoStartResult TryStartAutomaticJob(StationJobQueue queue, long globalTick)
    {
        var store = queue.Storage ?? (IItemStore)GameWorld.Inventory;
        var recipe = GameWorld.Crafting.FindBestRecipe(store, queue.Station.RecipeGroup);
        if (recipe == null)
        {
            queue.OutputBlocked = false;
            return AutoStartResult.None;
        }

        if (queue.Storage != null && !queue.Storage.CanFitRecipeOutputs(recipe))
        {
            return AutoStartResult.Blocked;
        }

        if (!recipe.IsDelayed)
        {
            var crafted = queue.Storage != null
                ? queue.Storage.TryCraftInstant(recipe, queue.Station)
                : GameWorld.Crafting.TryCraftInstant(recipe);
            if (!crafted)
            {
                return AutoStartResult.None;
            }

            LogCat.Info($"[Crafting] auto complete recipe={recipe.ResourceId}");
            return AutoStartResult.Instant;
        }

        if (queue.Storage != null)
        {
            if (!queue.Storage.TryConsumeOperationInputs(recipe, queue.Station))
            {
                return AutoStartResult.None;
            }
        }
        else if (!GameWorld.Inventory.TryConsumeRecipeInputs(AppContext, recipe))
        {
            return AutoStartResult.None;
        }

        queue.Active = new CraftingJob(recipe, globalTick, store);
        queue.OutputBlocked = false;
        LogCat.Info($"[Crafting] auto start recipe={recipe.ResourceId}");
        return AutoStartResult.Delayed;
    }

    private void SynchronizeStationQueue(TileVector tile, StationResource station,
        StationStorage? storage)
    {
        lock (_stateSync)
        {
            if (_stationJobs.TryGetValue(tile, out var existing) &&
                (!ReferenceEquals(existing.Station, station) ||
                 !ReferenceEquals(existing.Storage, storage)))
            {
                _stationJobs.Remove(tile);
            }

            if (station.AutoStartsAutomatically && !_stationJobs.ContainsKey(tile))
            {
                _stationJobs[tile] = new StationJobQueue(station, storage);
            }
        }
    }

    private bool TryDeliverActiveJob(StationJobQueue queue)
    {
        var job = queue.Active;
        if (job == null)
        {
            return true;
        }

        if (queue.Storage != null)
        {
            if (!queue.Storage.TryAddRecipeOutputs(job.Recipe))
            {
                return false;
            }
        }
        else
        {
            GameWorld.Crafting.GiveOutputs(job.Recipe);
        }

        LogCat.Info($"[Crafting] complete recipe={job.Recipe.ResourceId}");
        return true;
    }

    private void RemoveEmptyQueue(TileVector tile)
    {
        lock (_stateSync)
        {
            if (_stationJobs.TryGetValue(tile, out var queue) &&
                queue.Active == null && queue.Pending.Count == 0 &&
                !queue.Station.AutoStartsAutomatically)
            {
                _stationJobs.Remove(tile);
            }
        }
    }

    public override void OnDraw(Renderer2D renderer)
    {
    }

    public void Close()
    {
        GameWorld.ToolWindow?.Close();
        ClearStationContext();
    }

    private void UpdateOpenStation()
    {
        if (!_open || _openStorage == null || _openStation == null)
        {
            return;
        }

        // The recipe list must only contain recipes whose inputs are currently available.
        // Rebuild it whenever the inventory contents change.
        // 配方列表只显示当前材料满足的配方；物品栏变化时重新构建。
        var inventoryRevision = GameWorld.Inventory.Revision;
        if (inventoryRevision != _inventoryRevision)
        {
            _inventoryRevision = inventoryRevision;
            _recipeListDirty = true;
        }

        if (_openStorage.LayoutRevision != _zoneLayoutRevision)
        {
            ConfigureStorage(_openTile, _openStation, _openStorage);
        }

        if (_openStorage.Revision != _containerRevision)
        {
            UpdateStorageSlots();
            _recipeListDirty = true;
        }

        if (_recipeListDirty)
        {
            RebuildRecipeList();
            _recipeListDirty = false;
        }

        UpdateDetails();
        UpdateCraftState();
    }

    private void SetStationContext(ToolWindowContext? context)
    {
        var station = context?.Station;
        if (station == null || station.IsCreatureEditor)
        {
            ClearStationContext();
            return;
        }

        if (ReferenceEquals(_openStation, station) &&
            _openTile == context!.StationTile &&
            ReferenceEquals(_openStorage, context.Storage))
        {
            return;
        }

        _open = true;
        _openTile = context!.StationTile;
        _openStation = station;
        _openGroup = station.RecipeGroup;
        _recipeListDirty = true;
        _selectedRecipe = null;
        _detailsRecipe = null;
        _inventoryRevision = -1;

        if (_craftButton?.Content is Myra.Graphics2D.UI.Label craftLabel)
        {
            craftLabel.Text = GetStationActionLabel(station);
        }

        ConfigureStorage(context.StationTile, station, context.Storage);
        SynchronizeStationQueue(context.StationTile, station, _openStorage);

        var hasRecipes = !string.IsNullOrWhiteSpace(station.RecipeGroup);
        if (_bodyPanel != null)
        {
            _bodyPanel.Visible = hasRecipes;
        }

        if (_recipePanel != null)
        {
            _recipePanel.Visible = hasRecipes && !station.IsAutoRecipeSelection;
        }

        UpdateOpenStation();
    }

    private void ClearStationContext()
    {
        if (_openStorage != null)
        {
            UnregisterStorageSlots();
        }

        if (_openStorage != null &&
            ReferenceEquals(GameWorld.DragController.Container, _openStorage))
        {
            GameWorld.DragController.UnregisterArea(InventoryArea.Container);
            GameWorld.DragController.SetAreaVisible(InventoryArea.Container, false);
            GameWorld.DragController.Container = null;
        }

        _open = false;
        _openStorage = null;
        _openStation = null;
        _containerRevision = -1;
        _zoneLayoutRevision = -1;
        _selectedRecipe = null;
        _detailsRecipe = null;
        _zoneViews.Clear();
        _zonesSection?.Widgets.Clear();
    }

    private void OpenStation(TileVector tile, StationResource station)
    {
        var pageId = !string.IsNullOrWhiteSpace(station.RecipeGroup)
            ? "station.recipes"
            : "station.storage";
        var storage = GameWorld.Containers.GetOrCreate(tile, station);
        var context = new ToolWindowContext
        {
            Station = station,
            StationTile = tile,
            Storage = storage
        };
        var toolWindow = GameWorld.ToolWindow;
        if (toolWindow == null)
        {
            LogCat.Error("[CraftingStation] tool window was not initialized.");
            return;
        }

        toolWindow.Open(pageId, context);
    }

    private void ConfigureStorage(TileVector tile, StationResource station,
        StationStorage? storage = null)
    {
        UnregisterStorageSlots();
        if (_openStorage == null ||
            ReferenceEquals(GameWorld.DragController.Container, _openStorage))
        {
            GameWorld.DragController.UnregisterArea(InventoryArea.Container);
            GameWorld.DragController.SetAreaVisible(InventoryArea.Container, false);
            GameWorld.DragController.Container = null;
        }

        _openStorage = null;
        _containerRevision = -1;
        _zoneLayoutRevision = -1;
        _zonesSection?.Widgets.Clear();
        _zoneViews.Clear();

        var zones = station.GetEffectiveZones();
        if (zones.Count == 0 || _zonesSection == null)
        {
            return;
        }

        storage ??= GameWorld.Containers.GetOrCreate(tile, station);
        _openStorage = storage;
        _zoneLayoutRevision = storage.LayoutRevision;
        GameWorld.DragController.Container = storage;
        GameWorld.DragController.SetAreaVisible(InventoryArea.Container, true);

        foreach (var zone in storage.Zones)
        {
            var view = new ZoneView(zone);
            var section = new VerticalStackPanel
            {
                Spacing = 6,
                VerticalAlignment = VerticalAlignment.Top
            };
            section.Widgets.Add(CreateSectionLabel(GetZoneLabel(zone)));
            var grid = new VerticalStackPanel { Spacing = AppContext.Theme.SlotSpacing };

            var columns = zone.Columns;
            var rows = (zone.SlotCount + columns - 1) / columns;
            for (var row = 0; row < rows; row++)
            {
                var rowPanel = new HorizontalStackPanel { Spacing = AppContext.Theme.SlotSpacing };
                for (var column = 0; column < columns; column++)
                {
                    var localIndex = row * columns + column;
                    if (localIndex >= zone.SlotCount)
                    {
                        break;
                    }

                    var slotRef = new InventorySlotRef(InventoryArea.Container, zone.Offset + localIndex);
                    var slot = new ItemSlot(AppContext.Theme);
                    slot.Bind(GameWorld.DragController, slotRef);

                    rowPanel.Widgets.Add(slot);
                    view.Slots.Add(slot);
                }

                grid.Widgets.Add(rowPanel);
            }

            section.Widgets.Add(grid);
            _zonesSection.Widgets.Add(section);
            _zoneViews.Add(view);
        }

        UpdateStorageSlots();
        _recipeListDirty = true;
    }

    private void UnregisterStorageSlots()
    {
        foreach (var view in _zoneViews)
        {
            for (var localIndex = 0; localIndex < view.Slots.Count; localIndex++)
            {
                var slotRef = new InventorySlotRef(InventoryArea.Container, view.Zone.Offset + localIndex);
                view.Slots[localIndex].Unbind(GameWorld.DragController, slotRef);
            }
        }
    }

    private void UpdateStorageSlots()
    {
        if (_openStorage == null)
        {
            _containerRevision = -1;
            return;
        }

        foreach (var view in _zoneViews)
        {
            for (var localIndex = 0; localIndex < view.Slots.Count; localIndex++)
            {
                var stack = _openStorage.GetSlot(view.Zone.Offset + localIndex);
                view.Slots[localIndex].SetStack(AppContext, stack);
            }
        }

        _containerRevision = _openStorage.Revision;
    }

    private string GetStationActionLabel(StationResource station)
    {
        if (station.ActionName is { IsValid: true })
        {
            var stringResource = AppContext.DataRepository.Get<StringResource>(station.ActionName);
            if (stringResource != null)
            {
                return stringResource.Value;
            }
        }

        return AppContext.Localizer["crafting.craft"].Value;
    }

    private string GetZoneLabel(StationStorageZone zone)
    {
        var displayName = zone.Definition.DisplayName;
        if (displayName is { IsValid: true })
        {
            var stringResource = AppContext.DataRepository.Get<StringResource>(displayName);
            if (stringResource != null)
            {
                return stringResource.Value;
            }
        }

        var roleKey = zone.Role switch
        {
            StationZoneRole.Input => "crafting.zone.input",
            StationZoneRole.Fuel => "crafting.zone.fuel",
            StationZoneRole.Output => "crafting.zone.output",
            _ => "crafting.zone.storage"
        };
        var label = AppContext.Localizer[roleKey].Value;
        if (zone.Definition.CanExpand)
        {
            label += $" ({zone.ActiveSlotCount}/{zone.Capacity})";
        }

        return label;
    }

    private void RebuildRecipeList()
    {
        if (_recipeList == null)
        {
            return;
        }

        _recipeList.Widgets.Clear();
        if (string.IsNullOrWhiteSpace(_openGroup))
        {
            _selectedRecipe = null;
            _detailsRecipe = null;
            return;
        }

        if (_openStation is { IsAutoRecipeSelection: true })
        {
            RecipeResource? currentRecipe = null;
            lock (_stateSync)
            {
                if (_stationJobs.TryGetValue(_openTile, out var queue))
                {
                    currentRecipe = queue.Active?.Recipe;
                    if (currentRecipe == null && queue.Pending.Count > 0)
                    {
                        currentRecipe = queue.Pending.Peek();
                    }
                }
            }

            _selectedRecipe = currentRecipe ??
                              GameWorld.Crafting.FindBestRecipe(GetOpenStore(), _openGroup);
            _detailsRecipe = null;
            return;
        }

        // Keep the recipes that are currently running or waiting so their progress stays visible
        // even after their inputs were consumed. Everything else must still have satisfiable inputs.
        // 保留正在执行或排队中的配方，避免材料被消耗后进度界面失去这些配方；其他配方仍要求材料满足。
        var queuedRecipes = new List<RecipeResource>();
        lock (_stateSync)
        {
            if (_stationJobs.TryGetValue(_openTile, out var queue))
            {
                if (queue.Active != null)
                {
                    queuedRecipes.Add(queue.Active.Recipe);
                }

                queuedRecipes.AddRange(queue.Pending);
            }
        }

        var store = GetOpenStore();
        var recipes = GameWorld.Crafting
            .GetAvailableRecipes(store, _openGroup, queuedRecipes.FirstOrDefault())
            .ToList();
        foreach (var queuedRecipe in queuedRecipes)
        {
            if (!recipes.Contains(queuedRecipe))
            {
                recipes.Add(queuedRecipe);
            }
        }
        if (recipes.Count == 0)
        {
            _recipeList.Widgets.Add(new Label(AppContext.Theme)
            {
                Text = AppContext.Localizer["crafting.no_recipes"].Value,
                TextColor = new FSColor(180, 180, 180),
                TextAlign = TextHorizontalAlignment.Left
            });
            _selectedRecipe = null;
            _detailsRecipe = null;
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
            _inputsPanel.Widgets.Add(CreateSectionLabel(AppContext.Localizer["crafting.inputs"].Value));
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
        if (_craftButton == null || _selectedRecipe == null || _openStation == null)
        {
            if (_craftButton != null)
            {
                _craftButton.Enabled = false;
                _craftButton.Visible = false;
            }

            if (_progressBar != null)
            {
                _progressBar.Visible = false;
            }

            if (_progressFill != null)
            {
                _progressFill.Width = 0;
            }

            if (_statusLabel != null)
            {
                _statusLabel.Text = string.Empty;
            }

            return;
        }

        CraftingJob? job = null;
        var pending = 0;
        var outputBlocked = false;
        lock (_stateSync)
        {
            if (_stationJobs.TryGetValue(_openTile, out var queue))
            {
                job = queue.Active;
                pending = queue.Pending.Count;
                outputBlocked = queue.OutputBlocked;
            }
        }

        var store = GetOpenStore();
        var inputsOk = GameWorld.Crafting.CanCraft(store, _selectedRecipe);
        var fuelOk = _openStorage?.HasFuel(_openStation) ?? true;
        var outputOk = _openStorage?.CanFitRecipeOutputs(_selectedRecipe) ?? true;
        var queued = pending + (job != null ? 1 : 0);
        var queueSize = _openStation.EffectiveQueueSize;
        var queueFull = _selectedRecipe.IsDelayed && queued >= queueSize;
        var canCraft = inputsOk && fuelOk && outputOk && !queueFull;
        _craftButton.Visible = !_openStation.AutoStartsAutomatically;
        _craftButton.Enabled = canCraft;

        var tick = Volatile.Read(ref _currentTick);
        var progress = job?.GetProgress(tick) ?? (outputBlocked ? 1.0F : 0.0F);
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

        if (outputBlocked)
        {
            _statusLabel.Text = AppContext.Localizer["crafting.waiting_output"].Value;
            return;
        }

        if (job != null)
        {
            var text = AppContext.Localizer["crafting.remaining_ticks",
                job.GetRemainingTicks(tick)].Value;
            if (queued > 1)
            {
                text += " · " + AppContext.Localizer["crafting.queue_status",
                    queued, queueSize].Value;
            }

            _statusLabel.Text = text;
            return;
        }

        _statusLabel.Text = !inputsOk
            ? AppContext.Localizer["crafting.missing_items"].Value
            : !fuelOk
                ? AppContext.Localizer["crafting.fuel_missing"].Value
                : !outputOk
                    ? AppContext.Localizer["crafting.output_full"].Value
                    : queueFull
                        ? AppContext.Localizer["crafting.queue_full"].Value
                        : AppContext.Localizer["crafting.ready"].Value;
    }

    private void RequestCraft()
    {
        if (_selectedRecipe == null || _openStation == null)
        {
            return;
        }

        _craftRequests.Enqueue(new CraftRequest(_openTile, _selectedRecipe, _openStation, _openStorage));
    }

    private IItemStore GetOpenStore()
    {
        return _openStorage != null ? _openStorage : GameWorld.Inventory;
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
            if (resource is { IsCreatureEditor: false })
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

    private enum AutoStartResult
    {
        None,
        Delayed,
        Instant,
        Blocked
    }

    private sealed class ZoneView(StationStorageZone zone)
    {
        public StationStorageZone Zone { get; } = zone;

        public List<ItemSlot> Slots { get; } = [];
    }

    private sealed class StationJobQueue(StationResource station, StationStorage? storage)
    {
        public StationResource Station { get; } = station;

        public StationStorage? Storage { get; } = storage;

        public Queue<RecipeResource> Pending { get; } = new();

        public CraftingJob? Active { get; set; }

        public bool OutputBlocked { get; set; }

        public int TotalCount => Pending.Count + (Active != null ? 1 : 0);
    }

    private sealed class StationPage(
        CraftingStationSystem owner,
        string id,
        string title,
        int order,
        Widget content,
        Func<ToolWindowContext?, bool> isAvailable,
        Func<ToolWindowContext?, string> titleProvider) : IToolPage
    {
        public string Id { get; } = id;

        public string Title { get; } = title;

        public int Order { get; } = order;

        public Widget Content { get; } = content;

        public string GetTitle(ToolWindowContext? context) => titleProvider(context);

        public bool IsAvailable(ToolWindowContext? context) => isAvailable(context);

        public void OnContextChanged(ToolWindowContext? context)
        {
            owner.SetStationContext(context);
        }

        public void Update()
        {
            owner.UpdateOpenStation();
        }
    }

    private readonly record struct CraftRequest(TileVector Tile, RecipeResource Recipe,
        StationResource Station, StationStorage? Storage);
}

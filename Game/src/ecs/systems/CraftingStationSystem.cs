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
    private readonly Dictionary<TileVector, StationJobQueue> _stationJobs = [];

    private Panel? _overlay;
    private VerticalStackPanel? _recipePanel;
    private VerticalStackPanel? _recipeList;
    private HorizontalStackPanel? _bodyPanel;
    private HorizontalStackPanel? _zonesSection;
    private VerticalStackPanel? _playerInventorySection;
    private VerticalStackPanel? _playerInventoryGrid;
    private Label? _stationTitleLabel;
    private Label? _recipeTitleLabel;
    private Label? _outputLabel;
    private Label? _timeLabel;
    private Label? _statusLabel;
    private VerticalStackPanel? _inputsPanel;
    private FilledButton? _craftButton;
    private Panel? _progressBar;
    private Panel? _progressFill;

    private readonly List<ZoneView> _zoneViews = [];
    private readonly List<Panel> _playerSlotPanels = [];
    private readonly List<Panel> _playerIconHosts = [];
    private readonly List<Label> _playerSlotCounts = [];
    private readonly List<(InventorySlotRef Slot, Widget Widget)> _playerSlotRegistrations = [];

    private StationStorage? _openStorage;
    private StationResource? _openStation;
    private int _containerRevision = -1;
    private int _zoneLayoutRevision = -1;
    private bool _playerSlotsRegistered;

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
            MaxHeight = 960,
            Background = new RoundedCornersSolidBrush(new FSColor(30, 30, 34, 245)) { Radius = 16 }
        };
        _overlay.Widgets.Add(card);

        var scroll = new ScrollViewer
        {
            MaxHeight = 900,
            ShowVerticalScrollBar = true,
            ShowHorizontalScrollBar = false,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch
        };
        card.Widgets.Add(scroll);

        var content = new VerticalStackPanel
        {
            Spacing = 12,
            HorizontalAlignment = HorizontalAlignment.Stretch
        };
        scroll.Content = content;

        _stationTitleLabel = new Label(AppContext.Theme)
        {
            Text = string.Empty,
            Font = AppContext.Theme.GetFont(ThemeFontKind.Large),
            TextColor = new FSColor(255, 255, 255),
            HorizontalAlignment = HorizontalAlignment.Center
        };
        content.Widgets.Add(_stationTitleLabel);

        var body = new HorizontalStackPanel { Spacing = 18 };
        _bodyPanel = body;
        content.Widgets.Add(body);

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

        _zonesSection = new HorizontalStackPanel
        {
            Spacing = 24,
            Visible = false,
            VerticalAlignment = VerticalAlignment.Top
        };
        content.Widgets.Add(_zonesSection);

        _playerInventorySection = new VerticalStackPanel { Spacing = 6, Visible = false };
        _playerInventorySection.Widgets.Add(
            CreateSectionLabel(AppContext.Localizer["backpack"].Value));
        _playerInventoryGrid = new VerticalStackPanel { Spacing = InventorySlotStyle.SlotSpacing };
        _playerInventorySection.Widgets.Add(_playerInventoryGrid);
        content.Widgets.Add(_playerInventorySection);
        BuildPlayerInventoryGrid();
        UpdatePlayerSlots();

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
        if (_overlay == null || !_open)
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
            if (_playerSlotsRegistered)
            {
                UpdatePlayerSlots();
            }
        }

        if (_openStorage != null && _openStation != null &&
            _openStorage.LayoutRevision != _zoneLayoutRevision)
        {
            ConfigureStorage(_openTile, _openStation);
        }

        var containerRevision = _openStorage?.Revision ?? -1;
        if (containerRevision != _containerRevision)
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

    public void Close()
    {
        _open = false;
        if (_overlay != null)
        {
            _overlay.Visible = false;
        }

        GameWorld.DragController.UnregisterArea(InventoryArea.Container);
        GameWorld.DragController.SetAreaVisible(InventoryArea.Container, false);
        GameWorld.DragController.Container = null;
        _openStorage = null;
        _openStation = null;
        _containerRevision = -1;
        _zoneLayoutRevision = -1;
        _zonesSection?.Widgets.Clear();
        _zoneViews.Clear();
        UnregisterPlayerSlots();
        if (_playerInventorySection != null)
        {
            _playerInventorySection.Visible = false;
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
        _openStation = station;
        _openGroup = station.RecipeGroup;
        _recipeListDirty = true;
        _selectedRecipe = null;
        _detailsRecipe = null;
        if (_stationTitleLabel != null)
        {
            _stationTitleLabel.Text = station.GetDisplayName(AppContext);
        }

        if (_craftButton?.Content is Myra.Graphics2D.UI.Label craftLabel)
        {
            craftLabel.Text = GetStationActionLabel(station);
        }

        ConfigureStorage(tile, station);
        SynchronizeStationQueue(tile, station, _openStorage);

        var hasRecipes = !string.IsNullOrWhiteSpace(station.RecipeGroup);
        if (_bodyPanel != null)
        {
            _bodyPanel.Visible = hasRecipes;
        }

        if (_recipePanel != null)
        {
            _recipePanel.Visible = hasRecipes && !station.IsAutoRecipeSelection;
        }

        var hasZones = _zoneViews.Count > 0;
        if (_zonesSection != null)
        {
            _zonesSection.Visible = hasZones;
        }

        var showsPlayerInventory = hasZones || station.UsesPlayerInventory;
        if (_playerInventorySection != null)
        {
            _playerInventorySection.Visible = showsPlayerInventory;
        }

        if (showsPlayerInventory)
        {
            RegisterPlayerSlots();
            UpdatePlayerSlots();
        }
        else
        {
            UnregisterPlayerSlots();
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

    private void ConfigureStorage(TileVector tile, StationResource station)
    {
        GameWorld.DragController.UnregisterArea(InventoryArea.Container);
        GameWorld.DragController.SetAreaVisible(InventoryArea.Container, false);
        GameWorld.DragController.Container = null;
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

        var storage = GameWorld.Containers.GetOrCreate(tile, station);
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
            var grid = new VerticalStackPanel { Spacing = InventorySlotStyle.SlotSpacing };

            var columns = zone.Columns;
            var rows = (zone.SlotCount + columns - 1) / columns;
            for (var row = 0; row < rows; row++)
            {
                var rowPanel = new HorizontalStackPanel { Spacing = InventorySlotStyle.SlotSpacing };
                for (var column = 0; column < columns; column++)
                {
                    var localIndex = row * columns + column;
                    if (localIndex >= zone.SlotCount)
                    {
                        break;
                    }

                    var (slotPanel, iconHost, count) = CreateInventorySlotWidget();
                    var slotRef = new InventorySlotRef(InventoryArea.Container, zone.Offset + localIndex);
                    GameWorld.DragController.RegisterSlot(slotRef, slotPanel);
                    slotPanel.TouchDown += (_, _) => GameWorld.DragController.BeginDrag(slotRef);
                    slotPanel.TouchUp += (_, _) => GameWorld.DragController.EndDrag();

                    rowPanel.Widgets.Add(slotPanel);
                    view.SlotPanels.Add(slotPanel);
                    view.IconHosts.Add(iconHost);
                    view.SlotCounts.Add(count);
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

    private void UpdateStorageSlots()
    {
        if (_openStorage == null)
        {
            _containerRevision = -1;
            return;
        }

        foreach (var view in _zoneViews)
        {
            for (var localIndex = 0; localIndex < view.SlotPanels.Count; localIndex++)
            {
                var stack = _openStorage.GetSlot(view.Zone.Offset + localIndex);
                var item = stack?.Resolve(AppContext);
                var name = item?.GetDisplayName(AppContext) ?? string.Empty;
                var tooltip = stack != null && !string.IsNullOrEmpty(name)
                    ? stack.Count > 1 ? $"{name} x{stack.Count}" : name
                    : null;

                var iconHost = view.IconHosts[localIndex];
                iconHost.Widgets.Clear();
                var icon = ItemIconFactory.Create(AppContext, stack, InventorySlotStyle.IconSize);
                if (icon != null)
                {
                    icon.Tooltip = tooltip;
                    iconHost.Widgets.Add(icon);
                }

                iconHost.Tooltip = tooltip;
                view.SlotCounts[localIndex].Text =
                    stack is { Count: > 1 } ? $"x{stack.Count}" : string.Empty;
                view.SlotCounts[localIndex].Tooltip = tooltip;
                view.SlotPanels[localIndex].Tooltip = tooltip;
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

    private void BuildPlayerInventoryGrid()
    {
        if (_playerInventoryGrid == null)
        {
            return;
        }

        AddPlayerInventoryRow(InventoryArea.Hotbar, 0, PlayerInventory.HotbarSize);
        for (var row = 0; row < PlayerInventory.BackpackSize / 9; row++)
        {
            AddPlayerInventoryRow(InventoryArea.Backpack, row * 9, 9);
        }
    }

    private void AddPlayerInventoryRow(InventoryArea area, int start, int count)
    {
        if (_playerInventoryGrid == null)
        {
            return;
        }

        var rowPanel = new HorizontalStackPanel { Spacing = InventorySlotStyle.SlotSpacing };
        for (var offset = 0; offset < count; offset++)
        {
            var slotRef = new InventorySlotRef(area, start + offset);
            var (slotPanel, iconHost, countLabel) = CreateInventorySlotWidget();
            slotPanel.TouchDown += (_, _) => GameWorld.DragController.BeginDrag(slotRef);
            slotPanel.TouchUp += (_, _) => GameWorld.DragController.EndDrag();
            rowPanel.Widgets.Add(slotPanel);
            _playerSlotPanels.Add(slotPanel);
            _playerIconHosts.Add(iconHost);
            _playerSlotCounts.Add(countLabel);
            _playerSlotRegistrations.Add((slotRef, slotPanel));
        }

        _playerInventoryGrid.Widgets.Add(rowPanel);
    }

    private (Panel Slot, Panel IconHost, Label Count) CreateInventorySlotWidget()
    {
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
        return (slotPanel, iconHost, count);
    }

    private void RegisterPlayerSlots()
    {
        if (_playerSlotsRegistered)
        {
            return;
        }

        foreach (var (slot, widget) in _playerSlotRegistrations)
        {
            GameWorld.DragController.RegisterSlot(slot, widget);
        }

        GameWorld.DragController.SetAreaVisible(InventoryArea.Hotbar, true);
        GameWorld.DragController.SetAreaVisible(InventoryArea.Backpack, true);
        _playerSlotsRegistered = true;
    }

    private void UnregisterPlayerSlots()
    {
        if (!_playerSlotsRegistered)
        {
            return;
        }

        foreach (var (slot, widget) in _playerSlotRegistrations)
        {
            GameWorld.DragController.UnregisterSlot(slot, widget);
        }

        _playerSlotsRegistered = false;
    }

    private void UpdatePlayerSlots()
    {
        var inventory = GameWorld.Inventory;
        for (var index = 0; index < _playerSlotRegistrations.Count; index++)
        {
            var stack = inventory.GetSlot(_playerSlotRegistrations[index].Slot);
            var item = stack?.Resolve(AppContext);
            var name = item?.GetDisplayName(AppContext) ?? string.Empty;
            var tooltip = stack != null && !string.IsNullOrEmpty(name)
                ? stack.Count > 1 ? $"{name} x{stack.Count}" : name
                : null;

            var iconHost = _playerIconHosts[index];
            iconHost.Widgets.Clear();
            var icon = ItemIconFactory.Create(AppContext, stack, InventorySlotStyle.IconSize);
            if (icon != null)
            {
                icon.Tooltip = tooltip;
                iconHost.Widgets.Add(icon);
            }

            iconHost.Tooltip = tooltip;
            _playerSlotCounts[index].Text = stack is { Count: > 1 } ? $"x{stack.Count}" : string.Empty;
            _playerSlotCounts[index].Tooltip = tooltip;
            _playerSlotPanels[index].Tooltip = tooltip;
        }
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

        public List<Panel> SlotPanels { get; } = [];

        public List<Panel> IconHosts { get; } = [];

        public List<Label> SlotCounts { get; } = [];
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

    private readonly record struct CraftRequest(TileVector Tile, RecipeResource Recipe,
        StationResource Station, StationStorage? Storage);
}

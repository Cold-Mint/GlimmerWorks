using System.Numerics;
using FontStashSharp;
using FontStashSharp.RichText;
using GlimmerWorks.Engine;
using GlimmerWorks.Engine.Items;
using GlimmerWorks.Engine.Log;
using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Engine.World;
using GlimmerWorks.Game.Graphics.Uniform;
using GlimmerWorks.Game.Items;
using GlimmerWorks.Game.Ui;
using GlimmerWorks.Game.Ui.Theme;
using GlimmerWorks.Game.Ui.Tools;
using GlimmerWorks.Game.Widgets;
using GlimmerWorks.Game.World;
using JetBrains.Annotations;
using Myra.Graphics2D;
using Myra.Graphics2D.UI;
using SDL3;
using Label = GlimmerWorks.Game.Widgets.Label;

namespace GlimmerWorks.Game.Ecs.systems;

/// <summary>
/// <para>
/// Opens the refactor table in the shared tool window. The station holds one composable
/// item and a set of draft module slots. Clicking Save writes the draft modules into the
/// composable item.
/// </para>
/// <para>
/// 在统一工具窗口中打开重构台。站台保存一个可组合物品和一组草稿子模块槽；点击保存
/// 后把草稿子模块写回可组合物品。
/// </para>
/// </summary>
[UsedImplicitly]
public class RefactorStationSystem : GameSystem
{
    private const string PageId = "refactor.modules";

    private static readonly TileLayerTypes[] StationLayerOrder =
    [
        TileLayerTypes.Ground,
        TileLayerTypes.BackgroundDecoration,
        TileLayerTypes.BackGroud
    ];

    private VerticalStackPanel? _dynamicHost;
    private ItemSlot? _composableSlot;
    private Label? _statusLabel;
    private FilledButton? _saveButton;

    private readonly List<ItemSlot> _moduleSlots = [];
    private readonly List<int> _moduleSlotIndices = [];
    private readonly List<(ItemSlot Slot, InventorySlotRef Reference)> _boundSlots = [];
    private readonly Dictionary<BaseItem, AbilityItem> _draftCopies = [];

    private bool _open;
    private TileVector _openTile;
    private StationResource? _openStation;
    private StationStorage? _openStorage;
    private BaseItem? _composable;
    private int _storageRevision = -1;
    private string _statusText = string.Empty;

    public override int Order => 188;

    public override IReadOnlyList<Type> DependentComponents { get; } = [];

    public bool IsOpen => _open;

    public override void OnAttach(WorldContext worldContext)
    {
        base.OnAttach(worldContext);
        if (_dynamicHost != null)
        {
            return;
        }

        _dynamicHost = new VerticalStackPanel { Spacing = 12 };
        var content = new VerticalStackPanel { Spacing = 12 };
        content.Widgets.Add(_dynamicHost);

        var toolWindow = GameWorld.ToolWindow;
        if (toolWindow == null)
        {
            LogCat.Error("[RefactorStation] tool window was not initialized.");
            return;
        }

        var title = AppContext.Localizer["Modules"].Value;
        toolWindow.RegisterPage(new RefactorPage(
            this,
            PageId,
            title,
            60,
            content,
            context => context?.Station is { } station
                ? $"{station.GetDisplayName(AppContext)} · {title}"
                : title));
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

    public override void OnActivateStatusChanged(bool activate)
    {
        if (!activate)
        {
            Close();
        }
    }

    public void Close()
    {
        GameWorld.ToolWindow?.Close();
        ClearContext();
    }

    private void OpenStation(TileVector tile, StationResource station)
    {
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
            LogCat.Error("[RefactorStation] tool window was not initialized.");
            return;
        }

        toolWindow.Open(PageId, context);
    }

    private void SetContext(ToolWindowContext? context)
    {
        if (context?.Station is not { IsRefactor: true } station)
        {
            ClearContext();
            return;
        }

        if (_open &&
            ReferenceEquals(_openStation, station) &&
            _openTile == context.StationTile &&
            ReferenceEquals(_openStorage, context.Storage))
        {
            return;
        }

        DiscardDraft(returnRealItems: true);
        UnbindSlots();

        _open = true;
        _openTile = context.StationTile;
        _openStation = station;
        _openStorage = context.Storage ?? GameWorld.Containers.GetOrCreate(context.StationTile, station);
        ItemDurabilityService.UpdateContainer(GameWorld, _openStorage, GameWorld.CurrentTick);
        _composable = null;
        _draftCopies.Clear();
        _storageRevision = -1;
        _statusText = string.Empty;

        GameWorld.DragController.Container = _openStorage;
        GameWorld.DragController.SetAreaVisible(InventoryArea.Container, true);

        RebuildSlots();
        UpdateOpenStation();
    }

    private void ClearContext()
    {
        if (!_open && _openStorage == null)
        {
            return;
        }

        DiscardDraft(returnRealItems: true);
        UnbindSlots();

        if (_openStorage != null &&
            ReferenceEquals(GameWorld.DragController.Container, _openStorage))
        {
            GameWorld.DragController.UnregisterArea(InventoryArea.Container);
            GameWorld.DragController.SetAreaVisible(InventoryArea.Container, false);
            GameWorld.DragController.Container = null;
        }

        _composableSlot?.SetStack(AppContext, null);
        _dynamicHost?.Widgets.Clear();

        _open = false;
        _openStation = null;
        _openStorage = null;
        _composable = null;
        _draftCopies.Clear();
        _moduleSlots.Clear();
        _moduleSlotIndices.Clear();
        _composableSlot = null;
        _statusLabel = null;
        _saveButton = null;
        _storageRevision = -1;
        _statusText = string.Empty;
    }

    private void UpdateOpenStation()
    {
        if (!_open || _openStorage == null)
        {
            return;
        }

        var composableZone = FindZone(RefactorStationStorage.ComposableZoneId);
        if (composableZone == null)
        {
            return;
        }

        var current = _openStorage.GetSlot(composableZone.Offset);
        if (!ReferenceEquals(_composable, current))
        {
            if (current is ComposableItem composable)
            {
                DiscardDraft(returnRealItems: true);
                _composable = composable;
                _statusText = string.Empty;
                RebuildSlots();
                LoadDraft(composable);
            }
            else
            {
                DiscardDraft(returnRealItems: true);
                _composable = null;
                _statusText = string.Empty;
                RebuildSlots();
            }
        }

        if (_openStorage.Revision != _storageRevision)
        {
            _storageRevision = _openStorage.Revision;
            UpdateSlotWidgets();
        }
    }

    private void RebuildSlots()
    {
        UnbindSlots();
        _moduleSlots.Clear();
        _moduleSlotIndices.Clear();
        _composableSlot = null;
        _statusLabel = null;
        _saveButton = null;

        if (_dynamicHost == null || _openStorage == null)
        {
            return;
        }

        _dynamicHost.Widgets.Clear();

        var composableZone = FindZone(RefactorStationStorage.ComposableZoneId);
        var moduleZone = FindZone(RefactorStationStorage.ModulesZoneId);
        if (composableZone == null || moduleZone == null)
        {
            _dynamicHost.Widgets.Add(CreateLabel(
                AppContext.Localizer["This refactor station is missing its composable or module zone."].Value, ThemeFontKind.Normal));
            return;
        }

        var composableSection = new VerticalStackPanel { Spacing = 6 };
        composableSection.Widgets.Add(CreateLabel(
            AppContext.Localizer["Composable Item"].Value, ThemeFontKind.Small));
        _composableSlot = new ItemSlot(AppContext.Theme);
        var composableReference = new InventorySlotRef(InventoryArea.Container, composableZone.Offset);
        _composableSlot.Bind(GameWorld.DragController, composableReference);
        _boundSlots.Add((_composableSlot, composableReference));
        composableSection.Widgets.Add(_composableSlot);
        composableSection.Widgets.Add(CreateLabel(
            AppContext.Localizer["Drag a composable item here."].Value, ThemeFontKind.Small));
        _dynamicHost.Widgets.Add(composableSection);

        var moduleSection = new VerticalStackPanel { Spacing = 6 };
        moduleSection.Widgets.Add(CreateLabel(
            AppContext.Localizer["Modules"].Value, ThemeFontKind.Small));

        var visibleSlots = GetVisibleModuleSlotCount(moduleZone);
        var columns = Math.Max(1, Math.Min(moduleZone.Columns, visibleSlots));
        var rows = (visibleSlots + columns - 1) / columns;
        var grid = new VerticalStackPanel { Spacing = AppContext.Theme.SlotSpacing };
        for (var row = 0; row < rows; row++)
        {
            var rowPanel = new HorizontalStackPanel { Spacing = AppContext.Theme.SlotSpacing };
            for (var column = 0; column < columns; column++)
            {
                var localIndex = row * columns + column;
                if (localIndex >= visibleSlots)
                {
                    break;
                }

                var slotIndex = moduleZone.Offset + localIndex;
                var slotReference = new InventorySlotRef(InventoryArea.Container, slotIndex);
                var slot = new ItemSlot(AppContext.Theme);
                slot.Bind(GameWorld.DragController, slotReference);
                _boundSlots.Add((slot, slotReference));
                _moduleSlots.Add(slot);
                _moduleSlotIndices.Add(slotIndex);
                rowPanel.Widgets.Add(slot);
            }

            grid.Widgets.Add(rowPanel);
        }

        moduleSection.Widgets.Add(grid);
        moduleSection.Widgets.Add(CreateLabel(
            AppContext.Localizer["Drag ability items here to add or remove modules."].Value, ThemeFontKind.Small));
        _dynamicHost.Widgets.Add(moduleSection);

        _saveButton = new FilledButton(AppContext.Theme,
            AppContext.Localizer["Save"].Value)
        {
            HorizontalAlignment = HorizontalAlignment.Left
        };
        _saveButton.Click += (_, _) => SaveDraft();
        _dynamicHost.Widgets.Add(_saveButton);

        _statusLabel = CreateLabel(_statusText, ThemeFontKind.Small);
        _dynamicHost.Widgets.Add(_statusLabel);

        UpdateSlotWidgets();
    }

    private void LoadDraft(ComposableItem item)
    {
        var moduleZone = FindZone(RefactorStationStorage.ModulesZoneId);
        if (moduleZone == null || _openStorage == null)
        {
            return;
        }

        var visibleSlots = GetVisibleModuleSlotCount(moduleZone);
        if (item.Abilities.Count > visibleSlots)
        {
            SetStatus(AppContext.Localizer["Too many modules for this composable item."].Value);
        }

        for (var index = 0; index < item.Abilities.Count && index < visibleSlots; index++)
        {
            var original = item.Abilities[index];
            if (ItemFactory.Create(AppContext, original.Definition, 1) is not AbilityItem copy)
            {
                continue;
            }

            _draftCopies[copy] = original;
            _openStorage.SetSlot(moduleZone.Offset + index, copy);
        }

        _storageRevision = _openStorage.Revision;
        UpdateSlotWidgets();
    }

    private void SaveDraft()
    {
        if (_composable is not ComposableItem composable || _openStorage == null)
        {
            SetStatus(AppContext.Localizer["Place a composable item in the slot first."].Value);
            return;
        }

        var moduleZone = FindZone(RefactorStationStorage.ModulesZoneId);
        if (moduleZone == null)
        {
            return;
        }

        var maxSlots = Math.Max(1, composable.Resource.MaxAbilitySlots);
        var gathered = new List<AbilityItem>();
        var seen = new HashSet<(string PackId, string Type, string Id)>();
        for (var index = 0; index < moduleZone.SlotCount; index++)
        {
            var slotItem = _openStorage.GetSlot(moduleZone.Offset + index);
            if (slotItem == null)
            {
                continue;
            }

            AbilityItem? ability = null;
            if (_draftCopies.TryGetValue(slotItem, out var original))
            {
                ability = original;
            }
            else if (slotItem is AbilityItem added)
            {
                ability = added;
            }

            if (ability == null)
            {
                continue;
            }

            var key = (ability.DefinitionRef.TargetPackId,
                ability.DefinitionRef.ResourceType,
                ability.DefinitionRef.ResourceId);
            if (!seen.Add(key))
            {
                SetStatus(AppContext.Localizer["This module is already installed."].Value);
                return;
            }

            gathered.Add(ability);
        }

        if (gathered.Count > maxSlots)
        {
            SetStatus(AppContext.Localizer["Too many modules for this composable item."].Value);
            return;
        }

        var removed = composable.Abilities.Where(ability => !gathered.Contains(ability)).ToList();
        composable.Abilities.Clear();
        composable.Abilities.AddRange(gathered);

        ClearDraftSlots(returnRealItems: false);
        RemoveDraftCopiesFromInventory();
        _draftCopies.Clear();

        foreach (var ability in removed)
        {
            ReturnItem(ability);
        }

        LoadDraft(composable);
        SetStatus(AppContext.Localizer["Saved."].Value);
    }

    private void DiscardDraft(bool returnRealItems)
    {
        ClearDraftSlots(returnRealItems);
        RemoveDraftCopiesFromInventory();
        _draftCopies.Clear();
    }

    private void ClearDraftSlots(bool returnRealItems)
    {
        var moduleZone = FindZone(RefactorStationStorage.ModulesZoneId);
        if (moduleZone == null || _openStorage == null)
        {
            return;
        }

        for (var index = 0; index < moduleZone.SlotCount; index++)
        {
            var slotIndex = moduleZone.Offset + index;
            var slotItem = _openStorage.GetSlot(slotIndex);
            if (slotItem == null)
            {
                continue;
            }

            if (returnRealItems && !_draftCopies.ContainsKey(slotItem))
            {
                ReturnItem(slotItem);
            }

            _openStorage.SetSlot(slotIndex, null);
        }
    }

    private void RemoveDraftCopiesFromInventory()
    {
        if (_draftCopies.Count == 0)
        {
            return;
        }

        var hotbar = GameWorld.Inventory.GetHotbarSnapshot();
        for (var index = 0; index < hotbar.Length; index++)
        {
            if (hotbar[index] is { } item && _draftCopies.ContainsKey(item))
            {
                GameWorld.Inventory.SetHotbarSlot(index, null);
            }
        }

        var backpack = GameWorld.Inventory.GetBackpackSnapshot();
        for (var index = 0; index < backpack.Length; index++)
        {
            if (backpack[index] is { } item && _draftCopies.ContainsKey(item))
            {
                GameWorld.Inventory.SetBackpackSlot(index, null);
            }
        }
    }

    private void ReturnItem(BaseItem item)
    {
        if (item.Count <= 0)
        {
            return;
        }

        if (GameWorld.Inventory.TryAddItem(item))
        {
            return;
        }

        var snapshot = GameWorld.RenderSnapshot.Current;
        var position = snapshot.HasPlayer ? snapshot.PlayerCurrent : Vector2.Zero;
        ItemDropFactory.Spawn(GameWorld, position, item);
    }

    private void UpdateSlotWidgets()
    {
        if (_openStorage == null)
        {
            return;
        }

        var composableZone = FindZone(RefactorStationStorage.ComposableZoneId);
        if (composableZone != null)
        {
            var composableItem = _openStorage.GetSlot(composableZone.Offset);
            if (composableItem is ComposableItem composable)
            {
                _composableSlot?.SetStack(AppContext, composable,
                    composable.GetMaterialLayers(GetDraftAbilities()));
            }
            else
            {
                _composableSlot?.SetStack(AppContext, composableItem);
            }
        }

        for (var index = 0; index < _moduleSlots.Count; index++)
        {
            _moduleSlots[index].SetStack(AppContext,
                _openStorage.GetSlot(_moduleSlotIndices[index]));
        }
    }

    private List<AbilityItem> GetDraftAbilities()
    {
        var result = new List<AbilityItem>();
        var moduleZone = FindZone(RefactorStationStorage.ModulesZoneId);
        if (moduleZone == null || _openStorage == null)
        {
            return result;
        }

        for (var index = 0; index < moduleZone.SlotCount; index++)
        {
            var slotItem = _openStorage.GetSlot(moduleZone.Offset + index);
            if (slotItem == null)
            {
                continue;
            }

            if (_draftCopies.TryGetValue(slotItem, out var original))
            {
                result.Add(original);
            }
            else if (slotItem is AbilityItem added)
            {
                result.Add(added);
            }
        }

        return result;
    }

    private void UnbindSlots()
    {
        foreach (var (slot, reference) in _boundSlots)
        {
            slot.Unbind(GameWorld.DragController, reference);
        }

        _boundSlots.Clear();
    }

    private int GetVisibleModuleSlotCount(StationStorageZone moduleZone)
    {
        var count = _composable is ComposableItem composable
            ? Math.Max(1, composable.Resource.MaxAbilitySlots)
            : moduleZone.SlotCount;

        if (_composable is ComposableItem current)
        {
            count = Math.Max(count, current.Abilities.Count);
        }

        return Math.Clamp(count, 1, moduleZone.SlotCount);
    }

    private StationStorageZone? FindZone(string id)
    {
        return _openStorage?.Zones.FirstOrDefault(zone => zone.Id == id);
    }

    private void SetStatus(string text)
    {
        _statusText = text;
        if (_statusLabel != null)
        {
            _statusLabel.Text = text;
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
            if (resource is { IsRefactor: true })
            {
                station = resource;
                return true;
            }
        }

        station = null!;
        return false;
    }

    private Label CreateLabel(string text, ThemeFontKind font)
    {
        return new Label(AppContext.Theme)
        {
            Text = text,
            Font = AppContext.Theme.GetFont(font),
            TextColor = new FSColor(255, 255, 255),
            MinHeight = 0,
            TextAlign = TextHorizontalAlignment.Left
        };
    }

    private static TileVector GetTargetTile(float mouseX, float mouseY,
        Vector2 cameraPosition, float cameraZoom)
    {
        var viewSize = RuntimeUniformState.ViewSize;
        var viewWidth = viewSize.X > 0.0F ? viewSize.X : 1920.0F;
        var viewHeight = viewSize.Y > 0.0F ? viewSize.Y : 1080.0F;
        var zoom = cameraZoom > 0.0001F ? cameraZoom : 1.0F;
        var worldX = cameraPosition.X + (mouseX - viewWidth * 0.5F) / zoom;
        var worldY = cameraPosition.Y - (mouseY - viewHeight * 0.5F) / zoom;
        return new TileVector(
            (int)MathF.Floor(worldX / EngineConstant.TilePixelSize),
            (int)MathF.Floor(worldY / EngineConstant.TilePixelSize));
    }

    private sealed class RefactorPage(
        RefactorStationSystem owner,
        string id,
        string title,
        int order,
        Widget content,
        Func<ToolWindowContext?, string> titleProvider) : IToolPage
    {
        public string Id { get; } = id;

        public string Title { get; } = title;

        public int Order { get; } = order;

        public Widget Content { get; } = content;

        public IReadOnlyList<MaterialLayer> IconMaterialLayers => PageIcons.Refactor;

        public string GetTitle(ToolWindowContext? context) => titleProvider(context);

        public bool IsAvailable(ToolWindowContext? context) =>
            context?.Station is { IsRefactor: true };

        public void OnContextChanged(ToolWindowContext? context)
        {
            owner.SetContext(context);
        }

        public void Update()
        {
            owner.UpdateOpenStation();
        }
    }
}

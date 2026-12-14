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
/// Opens a naming station in the shared tool window. Any item can be placed in the slot
/// and given a player-defined custom name.
/// </para>
/// <para>
/// 在统一工具窗口中打开物品命名台。任意物品都可以放入槽位并设置玩家自定义名称。
/// </para>
/// </summary>
[UsedImplicitly]
public class ItemNameStationSystem : GameSystem
{
    private const string PageId = "name_editor.item";
    private const string ItemZoneId = "item";

    private static readonly TileLayerTypes[] StationLayerOrder =
    [
        TileLayerTypes.Ground,
        TileLayerTypes.BackgroundDecoration,
        TileLayerTypes.BackGroud
    ];

    private VerticalStackPanel? _dynamicHost;
    private ItemSlot? _slot;
    private InputText? _nameInput;
    private Label? _statusLabel;
    private FilledButton? _saveButton;

    private readonly List<(ItemSlot Slot, InventorySlotRef Reference)> _boundSlots = [];

    private bool _open;
    private TileVector _openTile;
    private StationResource? _openStation;
    private StationStorage? _openStorage;
    private StationStorageZone? _itemZone;
    private BaseItem? _currentItem;
    private int _storageRevision = -1;
    private string _statusText = string.Empty;

    public override int Order => 189;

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
            LogCat.Error("[ItemNameStation] tool window was not initialized.");
            return;
        }

        var title = AppContext.Localizer["Item Name"].Value;
        toolWindow.RegisterPage(new NameStationPage(
            this,
            PageId,
            title,
            70,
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
            LogCat.Error("[ItemNameStation] tool window was not initialized.");
            return;
        }

        toolWindow.Open(PageId, context);
    }

    private void SetContext(ToolWindowContext? context)
    {
        if (context?.Station is not { IsNameEditor: true } station)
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

        UnbindSlots();

        _open = true;
        _openTile = context.StationTile;
        _openStation = station;
        _openStorage = context.Storage ?? GameWorld.Containers.GetOrCreate(context.StationTile, station);
        ItemDurabilityService.UpdateContainer(GameWorld, _openStorage, GameWorld.CurrentTick);
        _itemZone = _openStorage.Zones.FirstOrDefault(zone => zone.Id == ItemZoneId);
        _currentItem = null;
        _storageRevision = -1;
        _statusText = string.Empty;

        GameWorld.DragController.Container = _openStorage;
        GameWorld.DragController.SetAreaVisible(InventoryArea.Container, true);

        RebuildPage();
        UpdateOpenStation();
    }

    private void ClearContext()
    {
        if (!_open && _openStorage == null)
        {
            return;
        }

        UnbindSlots();

        if (_openStorage != null &&
            ReferenceEquals(GameWorld.DragController.Container, _openStorage))
        {
            GameWorld.DragController.UnregisterArea(InventoryArea.Container);
            GameWorld.DragController.SetAreaVisible(InventoryArea.Container, false);
            GameWorld.DragController.Container = null;
        }

        _slot?.SetStack(AppContext, null);
        _dynamicHost?.Widgets.Clear();

        _open = false;
        _openStation = null;
        _openStorage = null;
        _itemZone = null;
        _currentItem = null;
        _slot = null;
        _nameInput = null;
        _statusLabel = null;
        _saveButton = null;
        _storageRevision = -1;
        _statusText = string.Empty;
    }

    private void RebuildPage()
    {
        UnbindSlots();
        _slot = null;
        _nameInput = null;
        _statusLabel = null;
        _saveButton = null;

        if (_dynamicHost == null)
        {
            return;
        }

        _dynamicHost.Widgets.Clear();

        if (_openStorage == null || _itemZone == null)
        {
            _dynamicHost.Widgets.Add(CreateLabel(
                AppContext.Localizer["This station has no item slot."].Value, ThemeFontKind.Normal));
            return;
        }

        _dynamicHost.Widgets.Add(CreateLabel(
            AppContext.Localizer["Item Name"].Value, ThemeFontKind.Small));

        _slot = new ItemSlot(AppContext.Theme);
        var slotReference = new InventorySlotRef(InventoryArea.Container, _itemZone.Offset);
        _slot.Bind(GameWorld.DragController, slotReference);
        _boundSlots.Add((_slot, slotReference));
        _dynamicHost.Widgets.Add(_slot);
        _dynamicHost.Widgets.Add(CreateLabel(
            AppContext.Localizer["Drag any item here."].Value, ThemeFontKind.Small));

        _nameInput = new InputText(AppContext.Theme)
        {
            Text = _currentItem?.GetDisplayName(AppContext) ?? string.Empty,
            Width = 360,
            HorizontalAlignment = HorizontalAlignment.Left
        };
        _dynamicHost.Widgets.Add(_nameInput);

        _saveButton = new FilledButton(AppContext.Theme,
            AppContext.Localizer["Save"].Value)
        {
            HorizontalAlignment = HorizontalAlignment.Left
        };
        _saveButton.Click += (_, _) => SaveName();
        _dynamicHost.Widgets.Add(_saveButton);

        _statusLabel = CreateLabel(_statusText, ThemeFontKind.Small);
        _dynamicHost.Widgets.Add(_statusLabel);
    }

    private void UpdateOpenStation()
    {
        if (!_open || _openStorage == null || _itemZone == null)
        {
            return;
        }

        var current = _openStorage.GetSlot(_itemZone.Offset);
        if (!ReferenceEquals(_currentItem, current))
        {
            _currentItem = current;
            if (_nameInput != null)
            {
                _nameInput.Text = current?.GetDisplayName(AppContext) ?? string.Empty;
            }

            _storageRevision = _openStorage.Revision;
            _slot?.SetStack(AppContext, current);
            return;
        }

        if (_openStorage.Revision != _storageRevision)
        {
            _storageRevision = _openStorage.Revision;
            _slot?.SetStack(AppContext, _currentItem);
        }
    }

    private void SaveName()
    {
        if (_currentItem == null)
        {
            SetStatus(AppContext.Localizer["Place any item in the slot first."].Value);
            return;
        }

        var name = (_nameInput?.Text ?? string.Empty).Trim();
        var defaultName = _currentItem.Definition.GetDisplayName(AppContext);
        _currentItem.CustomName = string.Equals(name, defaultName, StringComparison.Ordinal)
            ? string.Empty
            : name;
        _slot?.SetStack(AppContext, _currentItem);
        SetStatus(AppContext.Localizer["Saved."].Value);
    }

    private void UnbindSlots()
    {
        foreach (var (slot, reference) in _boundSlots)
        {
            slot.Unbind(GameWorld.DragController, reference);
        }

        _boundSlots.Clear();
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
            if (resource is { IsNameEditor: true })
            {
                station = resource;
                return true;
            }
        }

        station = null!;
        return false;
    }

    private void SetStatus(string text)
    {
        _statusText = text;
        if (_statusLabel != null)
        {
            _statusLabel.Text = text;
        }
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

    private sealed class NameStationPage(
        ItemNameStationSystem owner,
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

        public IReadOnlyList<MaterialLayer> IconMaterialLayers => PageIcons.NameEditor;

        public string GetTitle(ToolWindowContext? context) => titleProvider(context);

        public bool IsAvailable(ToolWindowContext? context) =>
            context?.Station is { IsNameEditor: true };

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

using FontStashSharp.RichText;
using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Game.Items;
using GlimmerWorks.Game.Ui.Theme;
using GlimmerWorks.Game.Ui.Tools;
using GlimmerWorks.Game.Widgets;
using GlimmerWorks.Game.World;
using Myra.Graphics2D.UI;
using Label = GlimmerWorks.Game.Widgets.Label;

namespace GlimmerWorks.Game.Ecs.systems.Crafting;

/// <summary>
/// <para>
/// The station storage tab. It owns input/fuel/output zone widgets and keeps the shared
/// drag-and-drop controller bound to the currently opened station storage.
/// </para>
/// <para>
/// 加工站存储页。负责输入/燃料/输出区的控件，并让共享拖拽控制器绑定到当前打开的
/// 加工站存储。
/// </para>
/// </summary>
public sealed class StationStoragePage : IToolPage
{
    private readonly GameWorldContext _world;
    private readonly GameAppContext _appContext;
    private readonly HorizontalStackPanel _zonesSection;
    private readonly List<ZoneView> _zoneViews = [];

    private StationStorage? _storage;
    private StationResource? _station;
    private TileVector _tile;
    private int _containerRevision = -1;
    private int _layoutRevision = -1;

    public StationStoragePage(GameWorldContext world, string title)
    {
        _world = world;
        _appContext = (GameAppContext)world.AppContext;
        Title = title;
        _zonesSection = new HorizontalStackPanel
        {
            Spacing = 24,
            Visible = true,
            VerticalAlignment = VerticalAlignment.Top
        };
        Content = _zonesSection;
    }

    public string Id => "station.storage";

    public string Title { get; }

    public int Order => 30;

    public Widget Content { get; }

    public IReadOnlyList<MaterialLayer> IconMaterialLayers => PageIcons.Storage;

    public string GetTitle(ToolWindowContext? context)
    {
        return context?.Station is { } station
            ? $"{station.GetDisplayName(_appContext)} · {Title}"
            : Title;
    }

    public bool IsAvailable(ToolWindowContext? context)
    {
        return context?.Station is { IsCrafting: true } station &&
               station.Zones.Count > 0;
    }

    public void OnContextChanged(ToolWindowContext? context)
    {
        var station = context?.Station;
        if (station == null || !station.IsCrafting || station.Zones.Count == 0)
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

        ClearStorageBinding();
        _station = station;
        _tile = context!.StationTile;
        var storage = context.Storage ?? _world.Containers.GetOrCreate(_tile, station);
        Configure(storage);
    }

    public void OnShown()
    {
        if (_storage != null)
        {
            ItemDurabilityService.UpdateContainer(_world, _storage, _world.CurrentTick);
            UpdateSlots();
            return;
        }

        Update();
    }

    public void Update()
    {
        if (_storage == null)
        {
            return;
        }

        if (_storage.LayoutRevision != _layoutRevision)
        {
            Configure(_storage);
            return;
        }

        if (_storage.Revision != _containerRevision)
        {
            UpdateSlots();
        }
    }

    private void Configure(StationStorage storage)
    {
        ClearStorageBinding();
        _storage = storage;
        ItemDurabilityService.UpdateContainer(_world, storage, _world.CurrentTick);
        _layoutRevision = storage.LayoutRevision;
        _world.DragController.Container = storage;
        _world.DragController.SetAreaVisible(InventoryArea.Container, true);

        _zoneViews.Clear();
        _zonesSection.Widgets.Clear();
        foreach (var zone in storage.Zones)
        {
            var view = new ZoneView(zone);
            var section = new VerticalStackPanel
            {
                Spacing = 6,
                VerticalAlignment = VerticalAlignment.Top
            };
            section.Widgets.Add(CreateSectionLabel(GetZoneLabel(zone)));
            var grid = new VerticalStackPanel { Spacing = _appContext.Theme.SlotSpacing };

            var columns = zone.Columns;
            var rows = (zone.SlotCount + columns - 1) / columns;
            for (var row = 0; row < rows; row++)
            {
                var rowPanel = new HorizontalStackPanel { Spacing = _appContext.Theme.SlotSpacing };
                for (var column = 0; column < columns; column++)
                {
                    var localIndex = row * columns + column;
                    if (localIndex >= zone.SlotCount)
                    {
                        break;
                    }

                    var slotRef = new InventorySlotRef(InventoryArea.Container, zone.Offset + localIndex);
                    var slot = new ItemSlot(_appContext.Theme);
                    slot.Bind(_world.DragController, slotRef);

                    rowPanel.Widgets.Add(slot);
                    view.Slots.Add(slot);
                }

                grid.Widgets.Add(rowPanel);
            }

            section.Widgets.Add(grid);
            _zonesSection.Widgets.Add(section);
            _zoneViews.Add(view);
        }

        UpdateSlots();
    }

    private void Clear()
    {
        ClearStorageBinding();
        _station = null;
        _containerRevision = -1;
        _layoutRevision = -1;
    }

    private void ClearStorageBinding()
    {
        UnregisterSlots();

        if (_storage != null &&
            ReferenceEquals(_world.DragController.Container, _storage))
        {
            _world.DragController.UnregisterArea(InventoryArea.Container);
            _world.DragController.SetAreaVisible(InventoryArea.Container, false);
            _world.DragController.Container = null;
        }

        _storage = null;
        _zoneViews.Clear();
        _zonesSection.Widgets.Clear();
    }

    private void UnregisterSlots()
    {
        foreach (var view in _zoneViews)
        {
            for (var localIndex = 0; localIndex < view.Slots.Count; localIndex++)
            {
                var slotRef = new InventorySlotRef(InventoryArea.Container, view.Zone.Offset + localIndex);
                view.Slots[localIndex].Unbind(_world.DragController, slotRef);
            }
        }
    }

    private void UpdateSlots()
    {
        if (_storage == null)
        {
            _containerRevision = -1;
            return;
        }

        foreach (var view in _zoneViews)
        {
            for (var localIndex = 0; localIndex < view.Slots.Count; localIndex++)
            {
                var stack = _storage.GetSlot(view.Zone.Offset + localIndex);
                view.Slots[localIndex].SetStack(_appContext, stack);
            }
        }

        _containerRevision = _storage.Revision;
    }

    private string GetZoneLabel(StationStorageZone zone)
    {
        var displayName = zone.Definition.DisplayName;
        if (displayName is { IsValid: true })
        {
            var stringResource = _appContext.DataRepository.Get<StringResource>(displayName);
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
        var label = _appContext.Localizer[roleKey].Value;
        if (zone.Definition.CanExpand)
        {
            label += $" ({zone.ActiveSlotCount}/{zone.Capacity})";
        }

        return label;
    }

    private Label CreateSectionLabel(string text)
    {
        return new Label(_appContext.Theme)
        {
            Text = text,
            Font = _appContext.Theme.GetFont(ThemeFontKind.Small),
            TextColor = new FontStashSharp.FSColor(190, 190, 190),
            TextAlign = TextHorizontalAlignment.Left
        };
    }

    private sealed class ZoneView(StationStorageZone zone)
    {
        public StationStorageZone Zone { get; } = zone;

        public List<ItemSlot> Slots { get; } = [];
    }
}

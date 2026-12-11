using System.Numerics;
using FontStashSharp;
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
/// <para>
/// Opens the creature part editor when the player right-clicks a
/// <c>ui = "creature_editor"</c> station. The station holds one creature capsule and
/// lets the player remove or install body parts before releasing the creature.
/// </para>
/// <para>
/// 玩家右键 <c>ui = "creature_editor"</c> 站台时打开生物部件编辑器。站台持有一个
/// 生物胶囊，玩家可以拆下或安装身体部件，然后释放生物。
/// </para>
/// </summary>
[UsedImplicitly]
public class CreatureStationSystem : GameSystem
{
    private static readonly TileLayerType[] StationLayerOrder =
    [
        TileLayerType.Ground,
        TileLayerType.BackgroundDecoration,
        TileLayerType.BackGroud
    ];

    private Panel? _overlay;
    private VerticalStackPanel? _bodyPanel;
    private VerticalStackPanel? _playerInventoryGrid;
    private Label? _titleLabel;
    private Label? _statusLabel;
    private Panel? _capsuleSlotPanel;
    private Panel? _capsuleIconHost;
    private Label? _capsuleCountLabel;

    private readonly List<Panel> _playerSlotPanels = [];
    private readonly List<Panel> _playerIconHosts = [];
    private readonly List<Label> _playerSlotCounts = [];
    private readonly List<(InventorySlotRef Slot, Widget Widget)> _playerSlotRegistrations = [];

    private bool _open;
    private TileVector _openTile;
    private StationResource? _openStation;
    private StationStorage? _openStorage;
    private ItemStack? _openCapsule;
    private CreatureComponent? _editingCreature;
    private int _capsuleSlotIndex = -1;
    private InventorySlotRef _capsuleSlotRef;
    private bool _capsuleSlotRegistered;
    private bool _playerSlotsRegistered;
    private int _storageRevision = -1;
    private int _inventoryRevision = -1;
    private int _releaseRequested;
    private int _ejectRequested;
    private int _closeRequested;
    private string _pendingStatus = string.Empty;
    private bool _uiDirty;

    public override int Order => 185;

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
            MinWidth = 780,
            MaxHeight = 920,
            Background = new RoundedCornersSolidBrush(new FSColor(30, 30, 34, 245)) { Radius = 16 }
        };
        _overlay.Widgets.Add(card);

        var scroll = new ScrollViewer
        {
            MaxHeight = 860,
            ShowVerticalScrollBar = true,
            ShowHorizontalScrollBar = false,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch
        };
        card.Widgets.Add(scroll);

        var content = new VerticalStackPanel
        {
            Spacing = 10,
            HorizontalAlignment = HorizontalAlignment.Stretch
        };
        scroll.Content = content;

        _titleLabel = CreateLabel(string.Empty, ThemeFontKind.Large);
        _titleLabel.HorizontalAlignment = HorizontalAlignment.Center;
        content.Widgets.Add(_titleLabel);

        _statusLabel = CreateLabel(string.Empty, ThemeFontKind.Small);
        content.Widgets.Add(_statusLabel);

        var capsuleSection = new VerticalStackPanel { Spacing = 6 };
        capsuleSection.Widgets.Add(CreateLabel(
            AppContext.Localizer["Capsule Slot"].Value, ThemeFontKind.Small));
        var capsuleRow = new HorizontalStackPanel { Spacing = 8 };
        (_capsuleSlotPanel, _capsuleIconHost, _capsuleCountLabel) = CreateInventorySlotWidget();
        _capsuleSlotPanel.TouchDown += (_, _) =>
        {
            if (_capsuleSlotRegistered)
            {
                GameWorld.DragController.BeginDrag(_capsuleSlotRef);
            }
        };
        _capsuleSlotPanel.TouchUp += (_, _) =>
        {
            if (_capsuleSlotRegistered)
            {
                GameWorld.DragController.EndDrag();
            }
        };
        capsuleRow.Widgets.Add(_capsuleSlotPanel);
        capsuleRow.Widgets.Add(CreateLabel(
            AppContext.Localizer["Drag a creature capsule here."].Value, ThemeFontKind.Small));
        capsuleSection.Widgets.Add(capsuleRow);
        content.Widgets.Add(capsuleSection);

        _bodyPanel = new VerticalStackPanel { Spacing = 6 };
        content.Widgets.Add(_bodyPanel);

        var playerSection = new VerticalStackPanel { Spacing = 6 };
        playerSection.Widgets.Add(CreateLabel(AppContext.Localizer["backpack"].Value, ThemeFontKind.Small));
        _playerInventoryGrid = new VerticalStackPanel { Spacing = InventorySlotStyle.SlotSpacing };
        playerSection.Widgets.Add(_playerInventoryGrid);
        content.Widgets.Add(playerSection);
        BuildPlayerInventoryGrid();

        var closeButton = new OutlinedButton(AppContext.Theme, AppContext.Localizer["Close"].Value)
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
            Close();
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
        if (Interlocked.Exchange(ref _releaseRequested, 0) != 0)
        {
            if (ReleaseCreature())
            {
                Interlocked.Exchange(ref _closeRequested, 1);
            }
        }

        if (Interlocked.Exchange(ref _ejectRequested, 0) != 0)
        {
            if (EjectCapsule())
            {
                Interlocked.Exchange(ref _closeRequested, 1);
            }
        }
    }

    public override void OnDraw(Renderer2D renderer)
    {
        if (_overlay == null || !_open)
        {
            return;
        }

        if (Interlocked.Exchange(ref _closeRequested, 0) != 0)
        {
            Close();
            return;
        }

        if (_pendingStatus.Length > 0 && _statusLabel != null)
        {
            _statusLabel.Text = _pendingStatus;
            _pendingStatus = string.Empty;
        }

        if (GameWorld.Inventory.Revision != _inventoryRevision)
        {
            UpdatePlayerSlots();
        }

        if (_openStorage != null && _openStorage.Revision != _storageRevision)
        {
            _storageRevision = _openStorage.Revision;
            UpdateCapsuleSlot();
            LoadCapsule();
            RebuildUi();
        }

        if (_uiDirty)
        {
            _uiDirty = false;
            RebuildUi();
        }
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
        _open = false;
        if (_overlay != null)
        {
            _overlay.Visible = false;
        }

        if (_capsuleSlotRegistered && _capsuleSlotPanel != null)
        {
            GameWorld.DragController.UnregisterSlot(_capsuleSlotRef, _capsuleSlotPanel);
            _capsuleSlotRegistered = false;
        }

        GameWorld.DragController.UnregisterArea(InventoryArea.Container);
        GameWorld.DragController.SetAreaVisible(InventoryArea.Container, false);
        GameWorld.DragController.Container = null;
        UnregisterPlayerSlots();
        _capsuleIconHost?.Widgets.Clear();
        if (_capsuleCountLabel != null)
        {
            _capsuleCountLabel.Text = string.Empty;
        }

        _openStorage = null;
        _openStation = null;
        _openCapsule = null;
        _editingCreature = null;
        _capsuleSlotIndex = -1;
        _storageRevision = -1;
        _inventoryRevision = -1;
        _pendingStatus = string.Empty;
        _uiDirty = false;
        Interlocked.Exchange(ref _releaseRequested, 0);
        Interlocked.Exchange(ref _ejectRequested, 0);
        Interlocked.Exchange(ref _closeRequested, 0);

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
        _openStorage = GameWorld.Containers.GetOrCreate(tile, station);
        _openCapsule = null;
        _editingCreature = null;
        _uiDirty = false;
        _storageRevision = -1;
        _inventoryRevision = -1;
        _capsuleSlotIndex = _openStorage.GetSlotIndices(StationZoneRole.Capsule).FirstOrDefault(-1);
        _pendingStatus = string.Empty;
        if (_statusLabel != null)
        {
            _statusLabel.Text = string.Empty;
        }

        if (_titleLabel != null)
        {
            _titleLabel.Text = station.GetDisplayName(AppContext);
        }

        if (_capsuleSlotIndex >= 0)
        {
            _capsuleSlotRef = new InventorySlotRef(InventoryArea.Container, _capsuleSlotIndex);
            GameWorld.DragController.Container = _openStorage;
            GameWorld.DragController.SetAreaVisible(InventoryArea.Container, true);
            if (!_capsuleSlotRegistered && _capsuleSlotPanel != null)
            {
                GameWorld.DragController.RegisterSlot(_capsuleSlotRef, _capsuleSlotPanel);
                _capsuleSlotRegistered = true;
            }

            if (_openStorage.GetSlot(_capsuleSlotIndex) == null)
            {
                TryInsertSelectedCapsule();
            }

            LoadCapsule();
            UpdateCapsuleSlot();
            _storageRevision = _openStorage.Revision;
        }
        else
        {
            _pendingStatus = "This station has no capsule slot.";
        }

        RegisterPlayerSlots();
        UpdatePlayerSlots();
        RebuildUi();

        if (_overlay != null)
        {
            _overlay.Visible = true;
        }

        if (AppContext.Ui != null)
        {
            AppContext.Ui.LetSceneHandleWheel = false;
        }
    }

    private void TryInsertSelectedCapsule()
    {
        if (_openStorage == null || _capsuleSlotIndex < 0)
        {
            return;
        }

        var selected = GameWorld.Inventory.SelectedItem;
        var capsule = CreatureCapsuleItem.From(AppContext, selected);
        if (capsule == null)
        {
            return;
        }

        _openStorage.SetSlot(_capsuleSlotIndex, capsule.Stack);
        GameWorld.Inventory.SetHotbarSlot(GameWorld.Inventory.SelectedIndex, null);
    }

    private void LoadCapsule()
    {
        _openCapsule = _openStorage?.GetSlot(_capsuleSlotIndex);
        var capsule = CreatureCapsuleItem.From(AppContext, _openCapsule);
        _editingCreature = capsule?.Restore(AppContext.DataRepository);
        if (capsule != null && !capsule.IsEmpty && _editingCreature == null)
        {
            _pendingStatus = "Could not restore the captured creature definition.";
        }
    }

    private void RebuildUi()
    {
        if (_bodyPanel == null)
        {
            return;
        }

        _bodyPanel.Widgets.Clear();

        if (_openCapsule == null)
        {
            _bodyPanel.Widgets.Add(CreateLabel(
                AppContext.Localizer["Hold a captured creature capsule and right-click the station."].Value,
                ThemeFontKind.Normal));
            return;
        }

        if (_openCapsule.CapturedCreature == null)
        {
            _bodyPanel.Widgets.Add(CreateLabel(
                AppContext.Localizer["This capsule is empty. Capture a creature first."].Value,
                ThemeFontKind.Normal));
            AddCapsuleButtons();
            return;
        }

        if (_editingCreature == null)
        {
            _bodyPanel.Widgets.Add(CreateLabel(
                "Could not restore the captured creature definition.",
                ThemeFontKind.Normal));
            AddCapsuleButtons();
            return;
        }

        var creature = _editingCreature.Value;
        var definition = AppContext.DataRepository.Get<EntityResource>(creature.Definition);
        var creatureName = definition?.GetDisplayName(AppContext) ?? creature.Definition.ResourceId;
        _bodyPanel.Widgets.Add(CreateLabel(
            string.Format(AppContext.Localizer["Capsule contains: {0}"].Value, creatureName),
            ThemeFontKind.Normal));

        foreach (var slot in creature.Slots)
        {
            var row = new HorizontalStackPanel { Spacing = 6 };
            row.Widgets.Add(CreateLabel(
                $"{slot.GetPath()}: {slot.Installed?.Id ?? AppContext.Localizer["(Empty)"].Value}",
                ThemeFontKind.Normal));
            _bodyPanel.Widgets.Add(row);

            var slotPath = slot.GetPath();
            if (slot.Installed != null)
            {
                var removeButton = new OutlinedButton(AppContext.Theme,
                    AppContext.Localizer["Remove"].Value);
                removeButton.Click += (_, _) => RemovePart(slotPath);
                row.Widgets.Add(removeButton);
                continue;
            }

            var matchingParts = AppContext.DataRepository.GetResourceList<PartResource>()
                .Where(slot.AcceptsPart)
                .OrderBy(part => part.ResourceId, StringComparer.Ordinal)
                .ToList();
            if (matchingParts.Count == 0)
            {
                row.Widgets.Add(CreateLabel(AppContext.Localizer["No matching parts."].Value,
                    ThemeFontKind.Small));
                continue;
            }

            foreach (var part in matchingParts)
            {
                var partResource = part;
                var equipButton = new OutlinedButton(AppContext.Theme,
                    $"{AppContext.Localizer["Equip"].Value} {partResource.GetDisplayName(AppContext)}");
                equipButton.Click += (_, _) => EquipPart(slotPath, partResource);
                row.Widgets.Add(equipButton);
            }
        }

        AddCapsuleButtons();
    }

    private void AddCapsuleButtons()
    {
        if (_bodyPanel == null)
        {
            return;
        }

        var buttons = new HorizontalStackPanel { Spacing = 8 };
        if (_editingCreature != null)
        {
            var releaseButton = new FilledButton(AppContext.Theme,
                AppContext.Localizer["Release"].Value);
            releaseButton.Click += (_, _) =>
            {
                Interlocked.Exchange(ref _releaseRequested, 1);
                SetStatus(AppContext.Localizer["Releasing..."].Value);
            };
            buttons.Widgets.Add(releaseButton);
        }

        var ejectButton = new OutlinedButton(AppContext.Theme,
            AppContext.Localizer["Eject Capsule"].Value);
        ejectButton.Click += (_, _) =>
        {
            Interlocked.Exchange(ref _ejectRequested, 1);
            SetStatus(AppContext.Localizer["Ejecting..."].Value);
        };
        buttons.Widgets.Add(ejectButton);

        _bodyPanel.Widgets.Add(buttons);
    }

    private void RemovePart(string slotPath)
    {
        if (_editingCreature is not { } creature)
        {
            return;
        }

        if (!creature.TryUnequip(slotPath, out var removed) || removed == null)
        {
            SetStatus($"Could not remove part from '{slotPath}'.");
            return;
        }

        RefreshCapsule(creature);
        SetStatus($"Removed {removed.Id}.");
    }

    private void EquipPart(string slotPath, PartResource part)
    {
        if (_editingCreature is not { } creature)
        {
            return;
        }

        if (!creature.TryEquip(slotPath, part, AppContext.DataRepository, out var error))
        {
            SetStatus(error);
            return;
        }

        RefreshCapsule(creature);
        SetStatus($"Installed {part.ResourceId} into '{slotPath}'.");
    }

    private void RefreshCapsule(CreatureComponent creature)
    {
        if (_openCapsule?.CapturedCreature != null)
        {
            CreatureCapture.Refresh(_openCapsule.CapturedCreature, creature);
        }

        _uiDirty = true;
    }

    private void SetStatus(string status)
    {
        _pendingStatus = status;
        if (_statusLabel != null)
        {
            _statusLabel.Text = status;
        }
    }

    private bool ReleaseCreature()
    {
        if (_editingCreature is not { } creature || _openStorage == null || _capsuleSlotIndex < 0)
        {
            _pendingStatus = "Nothing to release.";
            return false;
        }

        var tileCenterX = (_openTile.X + 0.5F) * EngineConstant.TilePixelSize;
        var tileTopY = (_openTile.Y + 1) * EngineConstant.TilePixelSize;
        var position = new Vector2(
            tileCenterX,
            tileTopY + creature.BodySize.Y * 0.5F + 4.0F);

        var entity = Entities.CreateEntity(new Transform2D
        {
            Position = position,
            PreviousPosition = position
        });
        Entities.AddComponent(entity, new VelocityComponent());
        Entities.AddComponent(entity, creature);
        Entities.AddComponent(entity, new SpriteComponent
        {
            Size = creature.SpriteSize,
            Tint = creature.SpriteColor,
            ZOrder = creature.SpriteZOrder
        });

        _openStorage.SetSlot(_capsuleSlotIndex, null);
        LogCat.Info(
            $"[CreatureStation] released={creature.Definition.ResourceId} " +
            $"at=({position.X:F1},{position.Y:F1})");
        return true;
    }

    private bool EjectCapsule()
    {
        if (_openStorage == null || _capsuleSlotIndex < 0)
        {
            return false;
        }

        var stack = _openStorage.GetSlot(_capsuleSlotIndex);
        if (stack == null)
        {
            return false;
        }

        if (!GameWorld.Inventory.TryAddItem(stack))
        {
            _pendingStatus = "Inventory is full.";
            return false;
        }

        _openStorage.SetSlot(_capsuleSlotIndex, null);
        return true;
    }

    private Label CreateLabel(string text, ThemeFontKind font)
    {
        return new Label(AppContext.Theme)
        {
            Text = text,
            Font = AppContext.Theme.GetFont(font),
            TextColor = new FSColor(255, 255, 255)
        };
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
        for (var index = 0; index < _playerSlotRegistrations.Count; index++)
        {
            var (slot, _) = _playerSlotRegistrations[index];
            var stack = GameWorld.Inventory.GetSlot(slot);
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
            _playerSlotCounts[index].Text =
                stack is { Count: > 1 } ? $"x{stack.Count}" : string.Empty;
            _playerSlotCounts[index].Tooltip = tooltip;
            _playerSlotPanels[index].Tooltip = tooltip;
        }

        _inventoryRevision = GameWorld.Inventory.Revision;
    }

    private void UpdateCapsuleSlot()
    {
        if (_capsuleIconHost == null || _capsuleCountLabel == null)
        {
            return;
        }

        ItemStack? stack = null;
        if (_openStorage != null && _capsuleSlotIndex >= 0)
        {
            stack = _openStorage.GetSlot(_capsuleSlotIndex);
        }

        var item = stack?.Resolve(AppContext);
        var name = item?.GetDisplayName(AppContext) ?? string.Empty;
        var tooltip = stack != null && !string.IsNullOrEmpty(name)
            ? stack.Count > 1 ? $"{name} x{stack.Count}" : name
            : null;

        _capsuleIconHost.Widgets.Clear();
        var icon = ItemIconFactory.Create(AppContext, stack, InventorySlotStyle.IconSize);
        if (icon != null)
        {
            icon.Tooltip = tooltip;
            _capsuleIconHost.Widgets.Add(icon);
        }

        _capsuleIconHost.Tooltip = tooltip;
        _capsuleCountLabel.Text = stack is { Count: > 1 } ? $"x{stack.Count}" : string.Empty;
        _capsuleCountLabel.Tooltip = tooltip;
        if (_capsuleSlotPanel != null)
        {
            _capsuleSlotPanel.Tooltip = tooltip;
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
            if (resource is { IsCreatureEditor: true })
            {
                station = resource;
                return true;
            }
        }

        station = null!;
        return false;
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
}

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
using GlimmerWorks.Game.Ui.Tools;
using GlimmerWorks.Game.Widgets;
using JetBrains.Annotations;
using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;
using SDL3;
using Label = GlimmerWorks.Game.Widgets.Label;
using GlimmerWorks.Engine.Items;

namespace GlimmerWorks.Game.Ecs.systems;

/// <summary>
/// <para>
/// Opens the creature part editor in the shared tool window when the player right-clicks
/// a <c>ui = "creature_editor"</c> station.
/// </para>
/// <para>
/// 玩家右键 <c>ui = "creature_editor"</c> 站台时，在统一工具窗口中打开生物部件编辑器。
/// </para>
/// </summary>
[UsedImplicitly]
public class CreatureStationSystem : GameSystem
{
    private static readonly TileLayerTypes[] StationLayerOrder =
    [
        TileLayerTypes.Ground,
        TileLayerTypes.BackgroundDecoration,
        TileLayerTypes.BackGroud
    ];

    private VerticalStackPanel? _capsulePageContent;
    private VerticalStackPanel? _capsuleActionsPanel;
    private VerticalStackPanel? _bodyPanel;
    private Label? _statusLabel;
    private ItemSlot? _capsuleSlot;

    private bool _open;
    private TileVector _openTile;
    private StationResource? _openStation;
    private StationStorage? _openStorage;
    private ItemStack? _openCapsule;
    private CreatureComponent? _editingCreature;
    private int _capsuleSlotIndex = -1;
    private InventorySlotRef _capsuleSlotRef;
    private bool _capsuleSlotRegistered;
    private int _storageRevision = -1;
    private int _releaseRequested;
    private int _ejectRequested;
    private string _pendingStatus = string.Empty;
    private bool _uiDirty;

    public override int Order => 185;

    public override IReadOnlyList<Type> DependentComponents { get; } = [];

    public bool IsOpen => _open;

    public override void OnAttach(WorldContext worldContext)
    {
        base.OnAttach(worldContext);
        if (_capsulePageContent != null)
        {
            return;
        }

        _capsulePageContent = new VerticalStackPanel { Spacing = 10 };
        _capsulePageContent.Widgets.Add(CreateLabel(
            AppContext.Localizer["Capsule Slot"].Value, ThemeFontKind.Small));

        var capsuleRow = new HorizontalStackPanel { Spacing = 8 };
        _capsuleSlot = new ItemSlot(AppContext.Theme);
        _capsuleSlot.TouchDown += (_, _) =>
        {
            if (_capsuleSlotRegistered)
            {
                GameWorld.DragController.BeginDrag(_capsuleSlotRef);
            }
        };
        _capsuleSlot.TouchUp += (_, _) =>
        {
            if (_capsuleSlotRegistered)
            {
                GameWorld.DragController.EndDrag();
            }
        };
        capsuleRow.Widgets.Add(_capsuleSlot);
        capsuleRow.Widgets.Add(CreateLabel(
            AppContext.Localizer["Drag a creature capsule here."].Value, ThemeFontKind.Small));
        _capsulePageContent.Widgets.Add(capsuleRow);

        _statusLabel = CreateLabel(string.Empty, ThemeFontKind.Small);
        _capsulePageContent.Widgets.Add(_statusLabel);

        _capsuleActionsPanel = new VerticalStackPanel { Spacing = 6 };
        _capsulePageContent.Widgets.Add(_capsuleActionsPanel);

        _bodyPanel = new VerticalStackPanel { Spacing = 6 };

        var toolWindow = GameWorld.ToolWindow;
        if (toolWindow == null)
        {
            LogCat.Error("[CreatureStation] tool window was not initialized.");
            return;
        }

        var capsuleTitle = AppContext.Localizer["Capsule"].Value;
        var partsTitle = AppContext.Localizer["Body Parts"].Value;

        toolWindow.RegisterPage(new CreaturePage(
            this,
            "creature.capsule",
            capsuleTitle,
            40,
            _capsulePageContent,
            context => context?.Station is { } station
                ? $"{station.GetDisplayName(AppContext)} · {capsuleTitle}"
                : capsuleTitle));

        toolWindow.RegisterPage(new CreaturePage(
            this,
            "creature.parts",
            partsTitle,
            50,
            _bodyPanel,
            context => context?.Station is { } station
                ? $"{station.GetDisplayName(AppContext)} · {partsTitle}"
                : partsTitle));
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
        if (Interlocked.Exchange(ref _releaseRequested, 0) != 0)
        {
            if (ReleaseCreature())
            {
                GameWorld.ToolWindow?.RequestClose();
            }
        }

        if (Interlocked.Exchange(ref _ejectRequested, 0) != 0)
        {
            if (EjectCapsule())
            {
                GameWorld.ToolWindow?.RequestClose();
            }
        }
    }

    public override void OnDraw(Renderer2D renderer)
    {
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
            LogCat.Error("[CreatureStation] tool window was not initialized.");
            return;
        }

        toolWindow.Open("creature.capsule", context);
    }

    private void SetContext(ToolWindowContext? context)
    {
        if (context?.Station is not { IsCreatureEditor: true } station)
        {
            ClearContext();
            return;
        }

        if (ReferenceEquals(_openStation, station) &&
            _openTile == context.StationTile &&
            ReferenceEquals(_openStorage, context.Storage))
        {
            return;
        }

        _open = true;
        _openTile = context.StationTile;
        _openStation = station;
        _openStorage = context.Storage ?? GameWorld.Containers.GetOrCreate(
            context.StationTile, station);
        _openCapsule = null;
        _editingCreature = null;
        _uiDirty = true;
        _storageRevision = -1;
        _pendingStatus = string.Empty;
        if (_statusLabel != null)
        {
            _statusLabel.Text = string.Empty;
        }

        _capsuleSlotIndex = _openStorage.GetSlotIndices(StationZoneRole.Capsule).FirstOrDefault(-1);
        if (_capsuleSlotIndex >= 0)
        {
            _capsuleSlotRef = new InventorySlotRef(InventoryArea.Container, _capsuleSlotIndex);
            GameWorld.DragController.Container = _openStorage;
            GameWorld.DragController.SetAreaVisible(InventoryArea.Container, true);
            if (!_capsuleSlotRegistered && _capsuleSlot != null)
            {
                GameWorld.DragController.RegisterSlot(_capsuleSlotRef, _capsuleSlot);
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

        RebuildCapsulePage();
        RebuildPartsPage();
    }

    private void ClearContext()
    {
        if (_capsuleSlotRegistered && _capsuleSlot != null)
        {
            _capsuleSlot.Unbind(GameWorld.DragController, _capsuleSlotRef);
            _capsuleSlotRegistered = false;
        }

        if (_openStorage != null &&
            ReferenceEquals(GameWorld.DragController.Container, _openStorage))
        {
            GameWorld.DragController.UnregisterArea(InventoryArea.Container);
            GameWorld.DragController.SetAreaVisible(InventoryArea.Container, false);
            GameWorld.DragController.Container = null;
        }

        _capsuleSlot?.SetStack(AppContext, null);

        _open = false;
        _openStation = null;
        _openStorage = null;
        _openCapsule = null;
        _editingCreature = null;
        _capsuleSlotIndex = -1;
        _storageRevision = -1;
        _pendingStatus = string.Empty;
        _uiDirty = false;
        _capsuleActionsPanel?.Widgets.Clear();
        _bodyPanel?.Widgets.Clear();
        Interlocked.Exchange(ref _releaseRequested, 0);
        Interlocked.Exchange(ref _ejectRequested, 0);
    }

    private void UpdateOpenStation()
    {
        if (!_open)
        {
            return;
        }

        if (_pendingStatus.Length > 0 && _statusLabel != null)
        {
            _statusLabel.Text = _pendingStatus;
            _pendingStatus = string.Empty;
        }

        if (_openStorage != null && _openStorage.Revision != _storageRevision)
        {
            _storageRevision = _openStorage.Revision;
            UpdateCapsuleSlot();
            LoadCapsule();
            _uiDirty = true;
        }

        if (_uiDirty)
        {
            _uiDirty = false;
            RebuildCapsulePage();
            RebuildPartsPage();
        }
    }

    private void RebuildCapsulePage()
    {
        if (_capsuleActionsPanel == null)
        {
            return;
        }

        _capsuleActionsPanel.Widgets.Clear();

        if (_openCapsule == null)
        {
            _capsuleActionsPanel.Widgets.Add(CreateLabel(
                AppContext.Localizer["Drag a creature capsule here."].Value,
                ThemeFontKind.Normal));
            return;
        }

        if (_openCapsule.CapturedCreature == null)
        {
            _capsuleActionsPanel.Widgets.Add(CreateLabel(
                AppContext.Localizer["This capsule is empty. Capture a creature first."].Value,
                ThemeFontKind.Normal));
            AddCapsuleButtons();
            return;
        }

        if (_editingCreature == null)
        {
            _capsuleActionsPanel.Widgets.Add(CreateLabel(
                "Could not restore the captured creature definition.",
                ThemeFontKind.Normal));
            AddCapsuleButtons();
            return;
        }

        var creature = _editingCreature.Value;
        var definition = AppContext.DataRepository.Get<EntityResource>(creature.Definition);
        var creatureName = definition?.GetDisplayName(AppContext) ?? creature.Definition.ResourceId;
        _capsuleActionsPanel.Widgets.Add(CreateLabel(
            string.Format(AppContext.Localizer["Capsule contains: {0}"].Value, creatureName),
            ThemeFontKind.Normal));
        AddCapsuleButtons();
    }

    private void RebuildPartsPage()
    {
        if (_bodyPanel == null)
        {
            return;
        }

        _bodyPanel.Widgets.Clear();
        if (_editingCreature == null)
        {
            _bodyPanel.Widgets.Add(CreateLabel(
                AppContext.Localizer["Drag a creature capsule here."].Value,
                ThemeFontKind.Normal));
            return;
        }

        var creature = _editingCreature.Value;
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
    }

    private void AddCapsuleButtons()
    {
        if (_capsuleActionsPanel == null)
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

        _capsuleActionsPanel.Widgets.Add(buttons);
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

    private void UpdateCapsuleSlot()
    {
        ItemStack? stack = null;
        if (_openStorage != null && _capsuleSlotIndex >= 0)
        {
            stack = _openStorage.GetSlot(_capsuleSlotIndex);
        }

        _capsuleSlot?.SetStack(AppContext, stack);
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

    private sealed class CreaturePage(
        CreatureStationSystem owner,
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

        public string GetTitle(ToolWindowContext? context) => titleProvider(context);

        public bool IsAvailable(ToolWindowContext? context) => context?.IsCreatureEditor == true;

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

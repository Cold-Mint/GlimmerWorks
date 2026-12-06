using FontStashSharp;
using GlimmerWorks.Engine.Log;
using GlimmerWorks.Game.Items;
using GlimmerWorks.Game.Ui.Theme;
using GlimmerWorks.Game.Widgets;
using GlimmerWorks.Game.World;
using Myra;
using Myra.Events;
using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;
using Label = GlimmerWorks.Game.Widgets.Label;

namespace GlimmerWorks.Game.Ui;

/// <summary>
/// <para>Handles dragging item stacks between registered hotbar/backpack slots.</para>
/// <para>处理快捷栏与背包槽位之间的物品拖拽交换。</para>
/// </summary>
public sealed class InventoryDragController : IDisposable
{
    private readonly GameWorldContext _world;
    private readonly GameAppContext _appContext;
    private readonly Dictionary<InventorySlotRef, Widget> _slots = [];
    private readonly Dictionary<InventoryArea, bool> _areaVisible = new()
    {
        [InventoryArea.Hotbar] = true,
        [InventoryArea.Backpack] = false
    };

    private readonly Panel _ghost;
    private readonly Panel _ghostIconHost;
    private readonly Label _ghostCount;

    private InventorySlotRef? _source;
    private bool _dragging;
    private bool _disposed;

    public InventoryDragController(GameWorldContext world, GameAppContext appContext)
    {
        _world = world;
        _appContext = appContext;

        var layer = new PassthroughPanel
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch
        };

        _ghost = new Panel
        {
            Width = InventorySlotStyle.SlotSize,
            Height = InventorySlotStyle.SlotSize,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            Visible = false,
            Background = new SolidBrush(new FSColor(0, 0, 0, 200))
        };
        _ghostIconHost = new Panel
        {
            Width = InventorySlotStyle.IconSize,
            Height = InventorySlotStyle.IconSize,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        _ghostCount = new Label(appContext.Theme)
        {
            Text = string.Empty,
            Font = appContext.Theme.GetFont(ThemeFontKind.Tiny),
            TextColor = new FSColor(255, 255, 255),
            MinHeight = 0,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(0, 0, 4, 1)
        };
        _ghost.Widgets.Add(_ghostIconHost);
        _ghost.Widgets.Add(_ghostCount);
        layer.Widgets.Add(_ghost);
        layer.Visible = false;
        Layer = layer;

        var desktop = appContext.Ui?.Desktop;
        if (desktop != null)
        {
            desktop.MouseMoved += OnPointerMoved;
            desktop.TouchMoved += OnPointerMoved;
            desktop.TouchUp += OnPointerUp;
        }
    }

    /// <summary>
    /// <para>The full-screen UI layer that renders the drag ghost.</para>
    /// <para>用于绘制拖拽残影的全屏 UI 层。</para>
    /// </summary>
    public Widget Layer { get; }

    public void RegisterSlot(InventorySlotRef slot, Widget widget)
    {
        _slots[slot] = widget;
    }

    public void UnregisterArea(InventoryArea area)
    {
        foreach (var slot in _slots.Keys.Where(slot => slot.Area == area).ToArray())
        {
            _slots.Remove(slot);
        }
    }

    public void SetAreaVisible(InventoryArea area, bool visible)
    {
        _areaVisible[area] = visible;
        if (!visible && _dragging && _source is { } source && source.Area == area)
        {
            Cancel();
        }
    }

    public void BeginDrag(InventorySlotRef source)
    {
        if (_dragging || _disposed)
        {
            return;
        }

        var stack = _world.Inventory.GetSlot(source);
        if (stack == null)
        {
            return;
        }

        _source = source;
        _dragging = true;
        _appContext.Ui?.Desktop.HideTooltip();
        _ghostIconHost.Widgets.Clear();
        var icon = ItemIconFactory.Create(_appContext, stack, InventorySlotStyle.IconSize);
        if (icon != null)
        {
            _ghostIconHost.Widgets.Add(icon);
        }

        _ghostCount.Text = stack.Count > 1 ? $"x{stack.Count}" : string.Empty;
        Layer.Visible = true;
        _ghost.Visible = true;
        UpdateGhostPosition();
    }

    public void Cancel()
    {
        _dragging = false;
        _source = null;
        _ghost.Visible = false;
        Layer.Visible = false;
        _ghostIconHost.Widgets.Clear();
        _ghostCount.Text = string.Empty;
    }

    public void EndDrag()
    {
        if (!_dragging)
        {
            return;
        }

        var position = MyraEnvironment.MouseInfoGetter().Position;
        var target = FindTarget(position);
        if (target is { } targetSlot && _source is { } source && targetSlot != source)
        {
            _world.Inventory.SwapSlots(source, targetSlot);
            LogCat.Info(
                $"[Inventory] drag {source.Area}:{source.Index} -> {targetSlot.Area}:{targetSlot.Index}");
        }

        Cancel();
    }

    private void OnPointerMoved(object? sender, MyraEventArgs e)
    {
        if (_dragging)
        {
            UpdateGhostPosition();
        }
    }

    private void OnPointerUp(object? sender, MyraEventArgs e)
    {
        EndDrag();
    }

    private InventorySlotRef? FindTarget(System.Drawing.Point position)
    {
        foreach (var (slot, widget) in _slots)
        {
            if (!_areaVisible.GetValueOrDefault(slot.Area))
            {
                continue;
            }

            if (widget.ContainsGlobalPoint(position))
            {
                return slot;
            }
        }

        return null;
    }

    private void UpdateGhostPosition()
    {
        var position = MyraEnvironment.MouseInfoGetter().Position;
        _ghost.Left = position.X - InventorySlotStyle.SlotSize / 2;
        _ghost.Top = position.Y - InventorySlotStyle.SlotSize / 2;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        Layer.Visible = false;
        var desktop = _appContext.Ui?.Desktop;
        if (desktop != null)
        {
            desktop.MouseMoved -= OnPointerMoved;
            desktop.TouchMoved -= OnPointerMoved;
            desktop.TouchUp -= OnPointerUp;
        }
    }
}

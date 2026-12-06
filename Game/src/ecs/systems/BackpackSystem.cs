using System.Collections.Concurrent;
using FontStashSharp;
using GlimmerWorks.Engine.Log;
using GlimmerWorks.Game.Graphics;
using GlimmerWorks.Game.Graphics.Rendering;
using GlimmerWorks.Game.Items;
using GlimmerWorks.Game.Ui.Theme;
using JetBrains.Annotations;
using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;
using Label = GlimmerWorks.Game.Widgets.Label;

namespace GlimmerWorks.Game.Ecs.systems;

/// <summary>
/// <para>BackpackSystem</para>
/// <para>显示背包并按 E 开关。点击背包槽位会与当前快捷栏槽位交换。</para>
/// </summary>
[UsedImplicitly]
public class BackpackSystem : GameSystem
{
    private const int Columns = 9;
    private const int Rows = 3;

    private readonly List<Panel> _slotIcons = [];
    private readonly List<Label> _slotNames = [];
    private readonly List<Label> _slotCounts = [];
    private readonly ConcurrentQueue<int> _pendingMoves = new();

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
            var rowPanel = new HorizontalStackPanel { Spacing = 6 };
            for (var column = 0; column < Columns; column++)
            {
                var index = row * Columns + column;
                var icon = new Panel
                {
                    Width = 20,
                    Height = 20,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Background = new SolidBrush(new FSColor(60, 60, 60, 255))
                };
                var name = new Label(AppContext.Theme)
                {
                    Text = string.Empty,
                    Font = AppContext.Theme.GetFont(ThemeFontKind.Small),
                    TextColor = new FSColor(255, 255, 255),
                    HorizontalAlignment = HorizontalAlignment.Center
                };
                var count = new Label(AppContext.Theme)
                {
                    Text = string.Empty,
                    Font = AppContext.Theme.GetFont(ThemeFontKind.Small),
                    TextColor = new FSColor(255, 255, 255),
                    HorizontalAlignment = HorizontalAlignment.Center
                };
                var content = new VerticalStackPanel { Spacing = 1 };
                content.Widgets.Add(icon);
                content.Widgets.Add(name);
                content.Widgets.Add(count);

                var button = new Button
                {
                    Content = content,
                    MinWidth = 76,
                    MinHeight = 64,
                    Padding = new Thickness(4),
                    Background = new SolidBrush(new FSColor(45, 45, 45, 220)),
                    AcceptsKeyboardFocus = false
                };
                var slotIndex = index;
                button.Click += (_, _) => _pendingMoves.Enqueue(slotIndex);

                rowPanel.Widgets.Add(button);
                _slotIcons.Add(icon);
                _slotNames.Add(name);
                _slotCounts.Add(count);
            }

            card.Widgets.Add(rowPanel);
        }

        UpdateSlots();
    }

    public override void OnTick(long deltaMs, long globalTick)
    {
        while (_pendingMoves.TryDequeue(out var index))
        {
            var inventory = GameWorld.Inventory;
            var hotbarSlot = inventory.SelectedIndex + 1;
            inventory.SwapBackpackWithSelectedHotbar(index);
            LogCat.Info($"[Inventory] swap backpack slot={index} with hotbar slot={hotbarSlot}");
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

        _open = !_open;
        if (_overlay != null)
        {
            _overlay.Visible = _open;
        }

        return true;
    }

    public void Close()
    {
        _open = false;
        if (_overlay != null)
        {
            _overlay.Visible = false;
        }
    }

    private void UpdateSlots()
    {
        var inventory = GameWorld.Inventory;
        var snapshot = inventory.GetBackpackSnapshot();
        for (var index = 0; index < _slotIcons.Count; index++)
        {
            var stack = index < snapshot.Length ? snapshot[index] : null;
            var item = stack?.Resolve(AppContext);
            _slotIcons[index].Background = new SolidBrush(GetItemColor(stack));
            _slotNames[index].Text = item?.GetDisplayName(AppContext) ?? string.Empty;
            _slotCounts[index].Text = stack is { Count: > 1 } ? $"x{stack.Count}" : string.Empty;
        }

        _revision = inventory.Revision;
    }

    private FSColor GetItemColor(ItemStack? stack)
    {
        if (stack == null)
        {
            return new FSColor(60, 60, 60, 255);
        }

        var materials = ItemAssembly.GetMaterialList(AppContext, stack);
        if (materials.Count > 0)
        {
            var material = AppContext.AssetsPackManager.FindAsset<Material>(AppContext, materials[0]);
            var pixels = material.Result?.Texture?.Pixels;
            if (pixels is { Length: >= 4 })
            {
                return new FSColor(pixels[0], pixels[1], pixels[2], pixels[3]);
            }
        }

        return new FSColor(128, 128, 128, 255);
    }
}

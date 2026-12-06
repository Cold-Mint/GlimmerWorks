using FontStashSharp;
using GlimmerWorks.Game.Graphics;
using GlimmerWorks.Game.Graphics.Rendering;
using GlimmerWorks.Game.Items;
using GlimmerWorks.Game.Ui.Theme;
using GlimmerWorks.Game.Widgets;
using GlimmerWorks.Game.World;
using JetBrains.Annotations;
using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;
using Label = GlimmerWorks.Game.Widgets.Label;

namespace GlimmerWorks.Game.Ecs.systems;

/// <summary>
/// <para>HotbarSystem</para>
/// <para>显示 9 格快捷栏与当前选中槽位。</para>
/// </summary>
[UsedImplicitly]
public class HotbarSystem : GameSystem
{
    private readonly List<Panel> _slotPanels = [];
    private readonly List<Label> _slotLabels = [];
    private readonly List<Label> _countLabels = [];

    private Panel? _overlay;
    private HorizontalStackPanel? _slotStack;
    private int _revision = -1;
    private int _selectedIndex = -1;

    public override int Order => 950;

    public Widget? Overlay => _overlay;

    public override void OnAttach(GlimmerWorks.Engine.World.WorldContext worldContext)
    {
        base.OnAttach(worldContext);
        if (_overlay != null)
        {
            return;
        }

        _overlay = new PassthroughPanel
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(0, 0, 0, 24)
        };
        _slotStack = new HorizontalStackPanel
        {
            Spacing = 6,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        _overlay.Widgets.Add(_slotStack);
    }

    public override void OnDraw(Renderer2D renderer)
    {
        if (_slotStack == null)
        {
            return;
        }

        var inventory = GameWorld.Inventory;
        if (_revision != inventory.Revision)
        {
            Rebuild(inventory);
        }

        if (_selectedIndex != inventory.SelectedIndex)
        {
            UpdateSelection(inventory.SelectedIndex);
        }
    }

    private void Rebuild(PlayerInventory inventory)
    {
        if (_slotStack == null)
        {
            return;
        }

        _slotStack.Widgets.Clear();
        _slotPanels.Clear();
        _slotLabels.Clear();
        _countLabels.Clear();

        var snapshot = inventory.GetHotbarSnapshot();
        for (var index = 0; index < PlayerInventory.HotbarSize; index++)
        {
            var stack = snapshot[index];
            var item = stack?.Resolve(AppContext);
            var name = item?.GetDisplayName(AppContext) ?? string.Empty;
            var key = (index + 1).ToString();
            var label = new Label(AppContext.Theme)
            {
                Text = string.IsNullOrEmpty(name) ? key : $"{key}  {name}",
                Font = AppContext.Theme.GetFont(ThemeFontKind.Small),
                TextColor = new FSColor(255, 255, 255),
                VerticalAlignment = VerticalAlignment.Center
            };
            var count = new Label(AppContext.Theme)
            {
                Text = stack is { Count: > 1 } ? $"x{stack.Count}" : string.Empty,
                Font = AppContext.Theme.GetFont(ThemeFontKind.Small),
                TextColor = new FSColor(255, 255, 255),
                VerticalAlignment = VerticalAlignment.Center
            };
            var icon = new Panel
            {
                Width = 18,
                Height = 18,
                Background = new SolidBrush(GetItemColor(stack))
            };
            var content = new HorizontalStackPanel
            {
                Spacing = 4,
                VerticalAlignment = VerticalAlignment.Center
            };
            content.Widgets.Add(icon);
            content.Widgets.Add(label);
            content.Widgets.Add(count);

            var panel = new Panel
            {
                MinWidth = 86,
                MinHeight = 40,
                Padding = new Thickness(6, 4),
                Background = new SolidBrush(new FSColor(0, 0, 0, 160))
            };
            panel.Widgets.Add(content);
            _slotStack.Widgets.Add(panel);
            _slotPanels.Add(panel);
            _slotLabels.Add(label);
            _countLabels.Add(count);
        }

        _revision = inventory.Revision;
        _selectedIndex = -1;
        UpdateSelection(inventory.SelectedIndex);
    }

    private void UpdateSelection(int selectedIndex)
    {
        for (var index = 0; index < _slotPanels.Count; index++)
        {
            var selected = index == selectedIndex;
            _slotPanels[index].Background = new SolidBrush(selected
                ? AppContext.Theme.Primary
                : new FSColor(0, 0, 0, 160));
            _slotLabels[index].TextColor = selected
                ? AppContext.Theme.OnPrimary
                : new FSColor(255, 255, 255);
            _countLabels[index].TextColor = selected
                ? AppContext.Theme.OnPrimary
                : new FSColor(255, 255, 255);
        }

        _selectedIndex = selectedIndex;
    }

    private FSColor GetItemColor(ItemStack? stack)
    {
        if (stack == null)
        {
            return new FSColor(70, 70, 70, 255);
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

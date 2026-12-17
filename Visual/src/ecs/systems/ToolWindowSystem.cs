using FontStashSharp;
using FontStashSharp.RichText;
using GlimmerWorks.Core.Mods.Resources;
using GlimmerWorks.Core.World;
using GlimmerWorks.Visual.Graphics.Rendering;
using GlimmerWorks.Core.Input;
using GlimmerWorks.Visual.Items;
using GlimmerWorks.Visual.Ui;
using GlimmerWorks.Visual.Ui.Tools;
using GlimmerWorks.Visual.Ui.Theme;
using GlimmerWorks.Visual.Widgets;
using JetBrains.Annotations;
using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;
using SDL3;
using Label = GlimmerWorks.Visual.Widgets.Label;

namespace GlimmerWorks.Visual.Ecs.systems;

/// <summary>
/// <para>
/// Owns the single tool window: left tab strip, right page content, and the fixed
/// player-inventory footer. Backpack, crafting stations and the creature editor
/// register <see cref="IToolPage"/> instances instead of creating their own overlays.
/// </para>
/// <para>
/// 统一工具窗口：左侧标签栏、右侧页面内容、固定玩家物品栏底栏。背包、加工站和
/// 生物编辑台注册 <see cref="IToolPage"/>，不再各自创建全屏 Overlay。
/// </para>
/// </summary>
[UsedImplicitly]
public class ToolWindowSystem : GameSystem
{
    private readonly Dictionary<string, IToolPage> _pages = new(StringComparer.Ordinal);
    private readonly List<IToolPage> _visiblePages = [];

    private Panel? _overlay;
    private VerticalStackPanel? _tabStrip;
    private Panel? _contentHost;
    private Label? _titleLabel;

    private ToolWindowContext? _context;
    private string? _activePageId;
    private string? _shownPageId;
    private bool _open;
    private bool _uiDirty = true;
    private int _closeRequested;

    public override int Order => -10000;

    public override IReadOnlyList<Type> DependentComponents { get; } = [];

    public bool IsOpen => _open;
    public Widget? Overlay => _overlay;

    public override void OnAttach(WorldContext worldContext)
    {
        base.OnAttach(worldContext);
        GameWorld.ToolWindow = this;
        if (_overlay != null)
        {
            return;
        }

        _overlay = new Panel
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch,
            Visible = false,
            Background = new SolidBrush(new FSColor(0, 0, 0, 150))
        };

        var card = new Panel
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            MinWidth = 1100,
            MinHeight = 720,
            MaxHeight = 920,
            Padding = new Thickness(20),
            Background = new RoundedCornersSolidBrush(new FSColor(30, 30, 34, 248)) { Radius = 18 }
        };
        _overlay.Widgets.Add(card);

        var root = new HorizontalStackPanel { Spacing = 18 };
        card.Widgets.Add(root);

        var left = new Panel
        {
            Width = 72,
            Padding = new Thickness(8),
            Background = new RoundedCornersSolidBrush(new FSColor(20, 20, 24, 255)) { Radius = 12 }
        };
        root.Widgets.Add(left);

        _tabStrip = new VerticalStackPanel
        {
            Spacing = 6,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Top
        };
        left.Widgets.Add(_tabStrip);

        var right = new VerticalStackPanel
        {
            Spacing = 10,
            HorizontalAlignment = HorizontalAlignment.Stretch
        };
        root.Widgets.Add(right);

        var header = new HorizontalStackPanel { Spacing = 12 };
        right.Widgets.Add(header);

        _titleLabel = new Label(AppContext.Theme)
        {
            Text = string.Empty,
            Font = AppContext.Theme.GetFont(ThemeFontKind.Large),
            TextColor = new FSColor(255, 255, 255),
            MinHeight = 0,
            HorizontalAlignment = HorizontalAlignment.Left
        };
        header.Widgets.Add(_titleLabel);

        var closeButton = new OutlinedButton(AppContext.Theme, AppContext.Localizer["Close"].Value)
        {
            HorizontalAlignment = HorizontalAlignment.Right
        };
        closeButton.Click += (_, _) => Close();
        header.Widgets.Add(closeButton);

        _contentHost = new Panel
        {
            MinHeight = 480,
            HorizontalAlignment = HorizontalAlignment.Stretch
        };
        right.Widgets.Add(new ScrollViewer
        {
            Content = _contentHost,
            MaxHeight = 520,
            ShowVerticalScrollBar = true,
            ShowHorizontalScrollBar = true,
            HorizontalAlignment = HorizontalAlignment.Stretch
        });
    }

    public void RegisterPage(IToolPage page)
    {
        page.Content.Visible = false;
        _pages[page.Id] = page;
        page.OnContextChanged(_context);
        _uiDirty = true;
    }

    public void Open(string pageId, ToolWindowContext? context = null, bool preserveContext = true)
    {
        Interlocked.Exchange(ref _closeRequested, 0);
        if (context != null)
        {
            _context = context;
            foreach (var page in _pages.Values)
            {
                page.OnContextChanged(_context);
            }
        }
        else if (!_open && !preserveContext)
        {
            _context = null;
            foreach (var page in _pages.Values)
            {
                page.OnContextChanged(_context);
            }
        }

        _open = true;
        _activePageId = pageId;
        _uiDirty = true;

        if (_overlay != null)
        {
            _overlay.Visible = true;
        }

        SetInventoryAreasVisible(true);

        if (AppContext.Ui != null)
        {
            AppContext.Ui.LetSceneHandleWheel = false;
        }

        Rebuild();
    }

    public void Toggle(string pageId)
    {
        if (_open)
        {
            Close();
        }
        else
        {
            Open(pageId);
        }
    }

    public void RequestClose()
    {
        Interlocked.Exchange(ref _closeRequested, 1);
    }

    public void Close()
    {
        Interlocked.Exchange(ref _closeRequested, 0);
        if (!_open)
        {
            return;
        }

        _open = false;
        if (_shownPageId != null && _pages.TryGetValue(_shownPageId, out var shownPage))
        {
            shownPage.Content.Visible = false;
            shownPage.OnHidden();
        }

        _shownPageId = null;
        _activePageId = null;
        _context = null;
        _uiDirty = true;

        foreach (var page in _pages.Values)
        {
            page.OnContextChanged(null);
        }

        if (_overlay != null)
        {
            _overlay.Visible = false;
        }


        GameWorld.DragController.Cancel();
        GameWorld.DragController.UnregisterArea(InventoryArea.Container);
        GameWorld.DragController.SetAreaVisible(InventoryArea.Container, false);
        GameWorld.DragController.Container = null;
        GameWorld.DragController.SetAreaVisible(InventoryArea.Backpack, false);
        GameWorld.DragController.SetAreaVisible(InventoryArea.Hotbar, true);

        if (AppContext.Ui != null)
        {
            AppContext.Ui.LetSceneHandleWheel = true;
        }
    }

    public override bool Input(SDL.Event sdlEvent)
    {
        if (!_open ||
            (SDL.EventType)sdlEvent.Type != SDL.EventType.KeyDown ||
            sdlEvent.Key.Repeat)
        {
            return false;
        }

        if (AppContext.InputMapping.Matches(InputAction.Cancel, sdlEvent.Key.Scancode) ||
            AppContext.InputMapping.Matches(InputAction.Backpack, sdlEvent.Key.Scancode))
        {
            Close();
            return true;
        }

        return false;
    }

    public override void OnDraw(Renderer2D renderer)
    {
        if (!_open)
        {
            return;
        }

        if (Interlocked.Exchange(ref _closeRequested, 0) != 0)
        {
            Close();
            return;
        }

        if (_uiDirty)
        {
            Rebuild();
        }

        if (_shownPageId != null && _pages.TryGetValue(_shownPageId, out var page))
        {
            page.Update();
        }
    }

    private void Rebuild()
    {
        _visiblePages.Clear();
        foreach (var page in _pages.Values)
        {
            if (page.IsAvailable(_context))
            {
                _visiblePages.Add(page);
            }
        }

        _visiblePages.Sort(static (left, right) =>
        {
            var order = left.Order.CompareTo(right.Order);
            return order != 0 ? order : string.Compare(left.Title, right.Title, StringComparison.Ordinal);
        });

        if (_visiblePages.Count == 0)
        {
            Close();
            return;
        }

        var active = _visiblePages.FirstOrDefault(page => page.Id == _activePageId);
        if (_activePageId == "backpack" && !_visiblePages.Any(page => page.Id == "backpack"))
        {
            active = null;
        }

        active ??= _visiblePages.FirstOrDefault(page => page.Id == "backpack") ?? _visiblePages[0];
        _activePageId = active.Id;

        RebuildTabs(active);

        if (_titleLabel != null)
        {
            _titleLabel.Text = active.GetTitle(_context);
        }

        if (_shownPageId != active.Id)
        {
            if (_shownPageId != null && _pages.TryGetValue(_shownPageId, out var oldPage))
            {
                oldPage.Content.Visible = false;
                oldPage.OnHidden();
            }

            active.Content.Visible = true;
            _shownPageId = active.Id;
            if (_contentHost != null)
            {
                _contentHost.Widgets.Clear();
                _contentHost.Widgets.Add(active.Content);
            }

            active.OnShown();
        }
        else
        {
            active.Content.Visible = true;
        }

        _uiDirty = false;
    }

    private void RebuildTabs(IToolPage active)
    {
        if (_tabStrip == null)
        {
            return;
        }

        _tabStrip.Widgets.Clear();
        foreach (var page in _visiblePages)
        {
            var pageId = page.Id;
            var button = CreateTabButton(page.Title, page.IconMaterialLayers, page.Id == active.Id);
            button.Click += (_, _) =>
            {
                _activePageId = pageId;
                _uiDirty = true;
            };
            _tabStrip.Widgets.Add(button);
        }
    }

    private Button CreateTabButton(string text, IReadOnlyList<MaterialLayer> iconLayers, bool active)
    {
        var theme = AppContext.Theme;
        var icon = iconLayers.Count > 0
            ? ItemIconFactory.Create(AppContext, iconLayers, 32)
            : null;
        var content = new Panel
        {
            Width = 40,
            Height = 40,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        if (icon != null)
        {
            content.Widgets.Add(icon);
        }

        return new Button
        {
            Width = 56,
            Height = 56,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            MouseCursor = MouseCursorType.Hand,
            Padding = new Thickness(4),
            MinWidth = 0,
            MinHeight = 0,
            Tooltip = text,
            Background = active
                ? new RoundedCornersSolidBrush(theme.Primary) { Radius = theme.Radius }
                : new RoundedCornersHollowBrush(theme.Primary, GameTheme.Transparent, theme.BorderWidth)
                    { Radius = theme.Radius },
            OverBackground = active
                ? new RoundedCornersSolidBrush(theme.PrimaryOver()) { Radius = theme.Radius }
                : new RoundedCornersHollowBrush(theme.PrimaryOver(), GameTheme.Transparent, theme.BorderWidth)
                    { Radius = theme.Radius },
            PressedBackground = active
                ? new RoundedCornersSolidBrush(theme.PrimaryPressed()) { Radius = theme.Radius }
                : new RoundedCornersHollowBrush(theme.PrimaryPressed(), GameTheme.Transparent, theme.BorderWidth)
                    { Radius = theme.Radius },
            Content = content
        };
    }

    private void SetInventoryAreasVisible(bool visible)
    {
        GameWorld.DragController.SetAreaVisible(InventoryArea.Hotbar, true);
        GameWorld.DragController.SetAreaVisible(InventoryArea.Backpack, visible);
    }
}